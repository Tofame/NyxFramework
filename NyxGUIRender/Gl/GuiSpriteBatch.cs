using System.Numerics;
using System.Runtime.InteropServices;
using Silk.NET.OpenGL;

namespace NyxGuiRender.Gl;

/// <summary>
/// Accumulates textured quads and flushes them in as few GPU draws as possible.
///
/// <b>Invariant:</b> <see cref="Begin"/> must be called before <see cref="Draw"/>,
/// and <see cref="End"/> must be called to flush the final batch.  <c>Draw</c> throws
/// <c>InvalidOperationException</c> if <c>Begin</c> was not called.
///
/// <b>Multi-texture batching:</b> up to <see cref="MaxSlots"/> distinct textures share one draw;
/// each vertex carries the texture-unit slot to sample.  Interleaved solid fills, glyphs and
/// images therefore no longer force a flush per texture change.  Textures are bound to their
/// units at flush time, so external binds between <c>Draw</c> calls cannot corrupt the batch.
///
/// <b>Auto-flush:</b> when a 17th distinct texture is needed or the 4096-quad capacity is reached.
/// </summary>
internal sealed class GuiSpriteBatch : IDisposable
{
	public const int MaxSlots = 16;
	private const int MaxQuads = 4096;
	private const int MaxVertices = MaxQuads * 4;
	private const int MaxIndices = MaxQuads * 6;
	private static readonly int VertexSize = Marshal.SizeOf<GuiVertex>();

	private readonly GL _gl;
	private readonly GuiShader _shader;
	private readonly GuiVertex[] _vertices = new GuiVertex[MaxVertices];
	private readonly GuiTexture?[] _slots = new GuiTexture?[MaxSlots];
	private readonly uint _vao;
	private readonly uint _vbo;
	private readonly uint _ebo;

	private bool _active;
	private int _vertexCount;
	private int _indexCount;
	private int _slotCount;
	private GuiTexture? _lastTexture;
	private uint _lastSlot;

	public GuiSpriteBatch(GL gl, GuiShader shader)
	{
		_gl = gl;
		_shader = shader;
		_vao = _gl.GenVertexArray();
		_vbo = _gl.GenBuffer();
		_ebo = _gl.GenBuffer();
		InitBuffers();
	}

	/// <summary>Number of GPU draw calls issued in the current batch session.</summary>
	public int ActualDrawCount { get; private set; }

	/// <summary>
	/// Begins a new batching session.  Sets the projection matrix once (not repeated per flush).
	/// </summary>
	public void Begin(Matrix4x4 projection)
	{
		_active = true;
		_vertexCount = 0;
		_indexCount = 0;
		ResetSlots();
		ActualDrawCount = 0;

		_shader.Use();
		_shader.SetProjection(projection);
	}

	/// <summary>
	/// Draws a textured quad.  Auto-flushes when texture slots or capacity run out.
	/// </summary>
	public void Draw(
		GuiTexture texture,
		Vector2 position,
		Vector2 size,
		GuiColor color,
		Vector2 uvStart,
		Vector2 uvEnd)
	{
		if (!_active)
			throw new InvalidOperationException("GuiSpriteBatch.Begin was not called.");

		if (_vertexCount > MaxVertices - 4)
			Flush();

		var slot = SlotFor(texture);
		var c = color.Packed;
		var x = position.X;
		var y = position.Y;
		var x2 = x + size.X;
		var y2 = y + size.Y;

		ref var v = ref _vertices[_vertexCount];
		v = new GuiVertex(x, y, uvStart.X, uvStart.Y, c, slot);
		System.Runtime.CompilerServices.Unsafe.Add(ref v, 1) = new GuiVertex(x2, y, uvEnd.X, uvStart.Y, c, slot);
		System.Runtime.CompilerServices.Unsafe.Add(ref v, 2) = new GuiVertex(x2, y2, uvEnd.X, uvEnd.Y, c, slot);
		System.Runtime.CompilerServices.Unsafe.Add(ref v, 3) = new GuiVertex(x, y2, uvStart.X, uvEnd.Y, c, slot);
		_vertexCount += 4;
		_indexCount += 6;
	}

	/// <summary>
	/// Draws a textured quad with a vertical gradient from <paramref name="topColor"/> to <paramref name="bottomColor"/>.
	/// </summary>
	public void DrawGradient(
		GuiTexture texture,
		Vector2 position,
		Vector2 size,
		GuiColor topColor,
		GuiColor bottomColor,
		Vector2 uvStart,
		Vector2 uvEnd)
	{
		if (!_active)
			throw new InvalidOperationException("GuiSpriteBatch.Begin was not called.");

		if (_vertexCount > MaxVertices - 4)
			Flush();

		var slot = SlotFor(texture);
		var top = topColor.Packed;
		var bot = bottomColor.Packed;
		var x = position.X;
		var y = position.Y;
		var x2 = x + size.X;
		var y2 = y + size.Y;

		ref var v = ref _vertices[_vertexCount];
		v = new GuiVertex(x, y, uvStart.X, uvStart.Y, top, slot);
		System.Runtime.CompilerServices.Unsafe.Add(ref v, 1) = new GuiVertex(x2, y, uvEnd.X, uvStart.Y, top, slot);
		System.Runtime.CompilerServices.Unsafe.Add(ref v, 2) = new GuiVertex(x2, y2, uvEnd.X, uvEnd.Y, bot, slot);
		System.Runtime.CompilerServices.Unsafe.Add(ref v, 3) = new GuiVertex(x, y2, uvStart.X, uvEnd.Y, bot, slot);
		_vertexCount += 4;
		_indexCount += 6;
	}

	/// <summary>Flushes the final batch and ends the batching session.</summary>
	public void End()
	{
		if (!_active)
			return;
		Flush();
		_active = false;
	}

	/// <summary>Uploads pending vertices when clip region or scratch content is about to change.</summary>
	public void FlushPending() => Flush();

	public void Dispose()
	{
		_gl.DeleteVertexArray(_vao);
		_gl.DeleteBuffer(_vbo);
		_gl.DeleteBuffer(_ebo);
	}

	private uint SlotFor(GuiTexture texture)
	{
		// Consecutive draws usually share a texture (glyph runs, tiled 9-slices).
		if (ReferenceEquals(texture, _lastTexture))
			return _lastSlot;

		var slot = -1;
		for (var i = 0; i < _slotCount; i++)
		{
			if (ReferenceEquals(_slots[i], texture))
			{
				slot = i;
				break;
			}
		}

		if (slot < 0)
		{
			if (_slotCount == MaxSlots)
				Flush();
			slot = _slotCount++;
			_slots[slot] = texture;
		}

		_lastTexture = texture;
		_lastSlot = (uint)slot;
		return _lastSlot;
	}

	private void ResetSlots()
	{
		Array.Clear(_slots, 0, _slotCount);
		_slotCount = 0;
		_lastTexture = null;
		_lastSlot = 0;
	}

	private unsafe void Flush()
	{
		if (_vertexCount == 0)
		{
			_indexCount = 0;
			ResetSlots();
			return;
		}

		for (var i = 0; i < _slotCount; i++)
		{
			_gl.ActiveTexture(TextureUnit.Texture0 + i);
			_gl.BindTexture(TextureTarget.Texture2D, _slots[i]!.Handle);
		}
		// Leave unit 0 active: other code binds with BindTexture alone.
		_gl.ActiveTexture(TextureUnit.Texture0);

		_gl.BindVertexArray(_vao);
		_gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);
		// Re-specify storage each flush (orphaning) so the upload never waits on in-flight draws.
		fixed (GuiVertex* ptr = _vertices)
		{
			_gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(_vertexCount * VertexSize), ptr, BufferUsageARB.StreamDraw);
		}

		_gl.DrawElements(PrimitiveType.Triangles, (uint)_indexCount, DrawElementsType.UnsignedInt, null);
		_gl.BindVertexArray(0);

		ActualDrawCount++;
		_vertexCount = 0;
		_indexCount = 0;
		ResetSlots();
	}

	private unsafe void InitBuffers()
	{
		var indices = new uint[MaxIndices];
		for (var i = 0; i < MaxQuads; i++)
		{
			var v = (uint)(i * 4);
			var idx = i * 6;
			indices[idx]     = v;
			indices[idx + 1] = v + 1;
			indices[idx + 2] = v + 2;
			indices[idx + 3] = v;
			indices[idx + 4] = v + 2;
			indices[idx + 5] = v + 3;
		}

		_gl.BindVertexArray(_vao);
		_gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);
		_gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(MaxVertices * VertexSize), null, BufferUsageARB.StreamDraw);
		_gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);
		_gl.BufferData(BufferTargetARB.ElementArrayBuffer, (nuint)(indices.Length * sizeof(uint)), (ReadOnlySpan<uint>)indices, BufferUsageARB.StaticDraw);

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

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	private readonly struct GuiVertex(float x, float y, float u, float v, uint color, uint slot)
	{
		public readonly float X = x;
		public readonly float Y = y;
		public readonly float U = u;
		public readonly float V = v;
		public readonly uint Color = color;
		public readonly uint Slot = slot;
	}
}
