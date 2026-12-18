using Silk.NET.OpenGL;
using System.Numerics;
using System.Runtime.InteropServices;

namespace NyxRender
{
	/// <summary>
	/// Batches textured quads for sprite rendering.  Uses an orthographic projection
	/// matrix (set via <see cref="Begin(Matrix4x4)"/>) and submits all pending quads
	/// to the GPU on <see cref="End"/> or when the vertex buffer is full.
	///
	/// <see cref="Draw"/> is a general-purpose textured-quad path (any texture, any size, unit 0).
	/// <see cref="DrawSprite(float,float,UVRect,Color,int)"/> is the 32×32 sprite fast path.  Each quad carries a
	/// texture <i>slot</i> (0..<see cref="MaxSlots"/>-1) that selects which texture unit the fragment
	/// shader samples, so quads from up to 16 different atlases can share one draw call.
	/// Textures must be bound to the matching units externally before <see cref="End"/>/flush.
	///
	/// Vertex layout is 24 bytes: vec2 position, vec2 UV, packed RGBA8 colour, uint slot.
	/// Each flush orphans the vertex buffer so the driver never stalls waiting for the GPU
	/// to finish reading the previous batch.
	///
	/// Max batch size is 10,000 sprites (40,000 vertices).
	/// </summary>
	public sealed class SpriteBatch : IDisposable
	{
		/// <summary>Number of texture units the sprite shader can sample in one draw call (GL 3.3 minimum is 16).</summary>
		public const int MaxSlots = 16;

		private GL _gl;
		private uint _vao;
		private uint _vbo;
		private uint _ebo;
		private Shader _shader = null!;
		private int _projectionLoc = -1;
		private bool _disposed = false;
		private bool _beginCalled = false;
		private uint _boundTextureHandle;

		private static readonly int VertexSize = Marshal.SizeOf<SpriteVertex>();
		private const int MaxSprites = 10000;
		private const int MaxVertices = MaxSprites * 4;
		private const int MaxIndices = MaxSprites * 6;

		private readonly SpriteVertex[] _vertices;
		private int _vertexCount;
		private int _indexCount;

		public SpriteBatch(GL gl)
		{
			_gl = gl ?? throw new ArgumentNullException(nameof(gl));
			_vertices = new SpriteVertex[MaxVertices];

			InitializeBuffers();
			InitializeShader();
			GenerateIndices();
		}

		private unsafe void InitializeBuffers()
		{
			_vao = _gl.GenVertexArray();
			_gl.BindVertexArray(_vao);

			_vbo = _gl.GenBuffer();
			_gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);
			_gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(MaxVertices * VertexSize), null, BufferUsageARB.StreamDraw);

			_ebo = _gl.GenBuffer();
			_gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);

			var stride = (uint)VertexSize;
			// location 0: vec2 position
			_gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, (void*)0);
			_gl.EnableVertexAttribArray(0);
			// location 1: vec2 UV
			_gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, (void*)(2 * sizeof(float)));
			_gl.EnableVertexAttribArray(1);
			// location 2: vec4 color (RGBA8 normalized)
			_gl.VertexAttribPointer(2, 4, VertexAttribPointerType.UnsignedByte, true, stride, (void*)(4 * sizeof(float)));
			_gl.EnableVertexAttribArray(2);
			// location 3: uint texture slot
			_gl.VertexAttribIPointer(3, 1, VertexAttribIType.UnsignedInt, stride, (void*)(4 * sizeof(float) + sizeof(uint)));
			_gl.EnableVertexAttribArray(3);

			_gl.BindVertexArray(0);
		}

		private void InitializeShader()
		{
			const string vertexShaderSource = @"
				#version 330 core
				layout (location = 0) in vec2 aPosition;
				layout (location = 1) in vec2 aTexCoord;
				layout (location = 2) in vec4 aColor;
				layout (location = 3) in uint aSlot;

				uniform mat4 uProjection;

				out vec2 TexCoord;
				out vec4 Color;
				flat out uint Slot;

				void main()
				{
					gl_Position = uProjection * vec4(aPosition, 0.0, 1.0);
					TexCoord = aTexCoord;
					Color = aColor;
					Slot = aSlot;
				}";

			_shader = new Shader(_gl, vertexShaderSource, MultiTextureShader.BuildFragment(MaxSlots));
			_projectionLoc = _gl.GetUniformLocation(_shader.Handle, "uProjection");
			MultiTextureShader.BindSamplerUnits(_gl, _shader.Handle, MaxSlots);
		}

		private unsafe void GenerateIndices()
		{
			var indices = new uint[MaxIndices];
			for (int i = 0; i < MaxIndices; i += 6)
			{
				uint baseIdx = (uint)(i / 6 * 4);
				indices[i]     = baseIdx;
				indices[i + 1] = baseIdx + 1;
				indices[i + 2] = baseIdx + 2;
				indices[i + 3] = baseIdx;
				indices[i + 4] = baseIdx + 2;
				indices[i + 5] = baseIdx + 3;
			}

			_gl.BindVertexArray(_vao);
			_gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);
			fixed (uint* indicesPtr = indices)
			{
				_gl.BufferData(BufferTargetARB.ElementArrayBuffer, (nuint)(MaxIndices * sizeof(uint)), indicesPtr, BufferUsageARB.StaticDraw);
			}
			_gl.BindVertexArray(0);
		}

		/// <summary>Begins batching with an identity projection (raw NDC coordinates).</summary>
		public void Begin()
		{
			Begin(Matrix4x4.Identity);
		}

		/// <summary>
		/// Begins batching with the given orthographic projection matrix.
		/// Sampler units are fixed at construction (slot N samples texture unit N).
		/// </summary>
		public void Begin(Matrix4x4 projectionMatrix)
		{
			if (_beginCalled)
				throw new InvalidOperationException("End must be called before Begin can be called again.");

			_beginCalled = true;
			_vertexCount = 0;
			_indexCount = 0;
			_boundTextureHandle = 0;

			_shader.Use();
			unsafe
			{
				_gl.UniformMatrix4(_projectionLoc, 1, false, (float*)&projectionMatrix);
			}
		}

		/// <summary>
		/// Draws a texture at its native size at the given position (white tint).
		/// </summary>
		public void Draw(Texture texture, Vector2 position, Color color)
		{
			Draw(texture, position, new Vector2(texture.Width, texture.Height), color, new Vector2(0, 0), new Vector2(1, 1));
		}

		/// <summary>
		/// Draws a texture at the given position with the given size (white tint, full UV range).
		/// </summary>
		public void Draw(Texture texture, Vector2 position, Vector2 size, Color color)
		{
			Draw(texture, position, size, color, new Vector2(0, 0), new Vector2(1, 1));
		}

		/// <summary>
		/// Draws a texture region at the given screen position and size on texture unit 0 (slot 0).
		/// If the texture handle changes mid-batch, pending quads are auto-flushed
		/// before the new texture is bound.
		/// </summary>
		public void Draw(Texture texture, Vector2 position, Vector2 size, Color color, Vector2 uvStart, Vector2 uvEnd)
		{
			if (!_beginCalled)
				throw new InvalidOperationException("Begin must be called before Draw can be called.");

			if (_vertexCount > MaxVertices - 4)
				Flush();

			// Flush pending quads before switching texture.
			if (texture.Handle != _boundTextureHandle)
			{
				if (_vertexCount > 0)
					Flush();
				texture.Bind();
				_boundTextureHandle = texture.Handle;
			}

			AddQuad(position.X, position.Y, position.X + size.X, position.Y + size.Y,
				uvStart.X, uvStart.Y, uvEnd.X, uvEnd.Y, color.PackedRgba, 0);
		}

		/// <summary>Simple sprite draw using UV coordinates (slot 0). Atlas must be bound externally.</summary>
		public void DrawSprite(float x, float y, UVRect uvRect)
		{
			DrawSprite(x, y, uvRect, Color.White, 0);
		}

		/// <summary>Simple sprite draw with color tinting (slot 0). Atlas must be bound externally.</summary>
		public void DrawSprite(float x, float y, UVRect uvRect, Color color)
		{
			DrawSprite(x, y, uvRect, color, 0);
		}

		/// <summary>
		/// 32×32 sprite draw sampling texture unit <paramref name="slot"/>.  The texture for
		/// that unit must stay bound until the batch is flushed.
		/// </summary>
		public void DrawSprite(float x, float y, UVRect uvRect, Color color, int slot)
		{
			if (!_beginCalled)
				throw new InvalidOperationException("Begin must be called first");

			if (_vertexCount > MaxVertices - 4)
				Flush();

			AddQuad(x, y, x + Sprite.Size, y + Sprite.Size, uvRect.U1, uvRect.V1, uvRect.U2, uvRect.V2, color.PackedRgba, (uint)slot);
		}

		[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
		private void AddQuad(float x1, float y1, float x2, float y2, float u1, float v1, float u2, float v2, uint color, uint slot)
		{
			ref var v = ref _vertices[_vertexCount];
			v = new SpriteVertex(x1, y1, u1, v1, color, slot);
			System.Runtime.CompilerServices.Unsafe.Add(ref v, 1) = new SpriteVertex(x2, y1, u2, v1, color, slot);
			System.Runtime.CompilerServices.Unsafe.Add(ref v, 2) = new SpriteVertex(x2, y2, u2, v2, color, slot);
			System.Runtime.CompilerServices.Unsafe.Add(ref v, 3) = new SpriteVertex(x1, y2, u1, v2, color, slot);
			_vertexCount += 4;
			_indexCount += 6;
		}

		/// <summary>Flushes all pending quads to the GPU and ends the batch.</summary>
		public void End()
		{
			if (!_beginCalled)
				throw new InvalidOperationException("Begin must be called before End can be called.");

			if (_vertexCount > 0)
				Flush();

			_beginCalled = false;
		}

		/// <summary>Submits pending quads now (e.g. before re-binding a texture unit mid-batch).</summary>
		public void FlushPending()
		{
			if (_beginCalled && _vertexCount > 0)
				Flush();
		}

		private unsafe void Flush()
		{
			if (_vertexCount == 0) return;

			_gl.BindVertexArray(_vao);
			_gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);

			// Re-specify storage each flush (orphaning): the driver hands back fresh memory
			// instead of syncing with draws still reading the previous batch.
			fixed (SpriteVertex* verticesPtr = _vertices)
			{
				_gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(_vertexCount * VertexSize), verticesPtr, BufferUsageARB.StreamDraw);
			}

			_gl.DrawElements(PrimitiveType.Triangles, (uint)_indexCount, DrawElementsType.UnsignedInt, null);

			_vertexCount = 0;
			_indexCount = 0;
		}

		[StructLayout(LayoutKind.Sequential, Pack = 4)]
		private readonly struct SpriteVertex(float x, float y, float u, float v, uint color, uint slot)
		{
			public readonly float X = x;
			public readonly float Y = y;
			public readonly float U = u;
			public readonly float V = v;
			public readonly uint Color = color;
			public readonly uint Slot = slot;
		}

		#region IDisposable Implementation

		public void Dispose()
		{
			if (_disposed)
				return;

			_shader?.Dispose();

			if (_vao != 0)
			{
				_gl.DeleteVertexArray(_vao);
				_vao = 0;
			}

			if (_vbo != 0)
			{
				_gl.DeleteBuffer(_vbo);
				_vbo = 0;
			}

			if (_ebo != 0)
			{
				_gl.DeleteBuffer(_ebo);
				_ebo = 0;
			}

			_disposed = true;
		}

		#endregion
	}

	/// <summary>
	/// Builds a fragment shader that samples one of N texture units chosen per-vertex by a flat
	/// <c>Slot</c> varying.  A switch with constant indices is used because indexing a sampler
	/// array with a non-uniform value is undefined in GLSL 3.30.  <c>textureLod</c> avoids
	/// implicit derivatives inside divergent control flow.
	/// </summary>
	public static class MultiTextureShader
	{
		public static string BuildFragment(int slots)
		{
			var sb = new System.Text.StringBuilder();
			sb.Append("#version 330 core\nin vec2 TexCoord;\nin vec4 Color;\nflat in uint Slot;\nout vec4 FragColor;\n");
			sb.Append("uniform sampler2D uTextures[").Append(slots).Append("];\n");
			sb.Append("void main()\n{\n\tvec4 t;\n\tswitch (int(Slot))\n\t{\n");
			for (var i = 1; i < slots; i++)
				sb.Append("\t\tcase ").Append(i).Append(": t = textureLod(uTextures[").Append(i).Append("], TexCoord, 0.0); break;\n");
			sb.Append("\t\tdefault: t = textureLod(uTextures[0], TexCoord, 0.0); break;\n\t}\n\tFragColor = t * Color;\n}\n");
			return sb.ToString();
		}

		/// <summary>Points sampler <c>uTextures[i]</c> at texture unit i (call once after linking).</summary>
		public static void BindSamplerUnits(GL gl, uint program, int slots)
		{
			gl.UseProgram(program);
			for (var i = 0; i < slots; i++)
			{
				var loc = gl.GetUniformLocation(program, $"uTextures[{i}]");
				if (loc >= 0)
					gl.Uniform1(loc, i);
			}
		}
	}
}
