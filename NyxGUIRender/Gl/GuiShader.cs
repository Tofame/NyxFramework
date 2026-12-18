using System.Numerics;
using Silk.NET.OpenGL;

namespace NyxGuiRender.Gl;

/// <summary>
/// Compiles and wraps the NyxGUIRender GLSL shader (textured quad with projection).
/// The fragment stage samples one of <see cref="GuiSpriteBatch.MaxSlots"/> texture units chosen
/// per-vertex (flat <c>Slot</c>), so mixed textures batch into one draw.  Sampler units are fixed
/// at construction; only <c>uProjection</c> changes per frame.
/// </summary>
internal sealed class GuiShader : IDisposable
{
    private readonly GL _gl;
    private readonly uint _handle;
    private int _projectionLoc = -1;

    public GuiShader(GL gl)
    {
        _gl = gl;
        _handle = CreateProgram(
            """
            #version 330 core
            layout (location = 0) in vec2 aPosition;
            layout (location = 1) in vec2 aTexCoord;
            layout (location = 2) in vec4 aColor;
            layout (location = 3) in uint aSlot;
            uniform mat4 uProjection;
            out vec2 TexCoord;
            out vec4 Color;
            flat out uint Slot;
            void main() {
                gl_Position = uProjection * vec4(aPosition, 0.0, 1.0);
                TexCoord = aTexCoord;
                Color = aColor;
                Slot = aSlot;
            }
            """,
            BuildFragment(GuiSpriteBatch.MaxSlots));

        _projectionLoc = _gl.GetUniformLocation(_handle, "uProjection");
        _gl.UseProgram(_handle);
        for (var i = 0; i < GuiSpriteBatch.MaxSlots; i++)
        {
            var loc = _gl.GetUniformLocation(_handle, $"uTextures[{i}]");
            if (loc >= 0)
                _gl.Uniform1(loc, i);
        }
    }

    /// <summary>
    /// Switch with constant indices: indexing a sampler array with a non-uniform value is
    /// undefined in GLSL 3.30.  <c>textureLod</c> avoids implicit derivatives in divergent flow.
    /// </summary>
    private static string BuildFragment(int slots)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("#version 330 core\nin vec2 TexCoord;\nin vec4 Color;\nflat in uint Slot;\nout vec4 FragColor;\n");
        sb.Append("uniform sampler2D uTextures[").Append(slots).Append("];\n");
        sb.Append("void main() {\n    vec4 t;\n    switch (int(Slot)) {\n");
        for (var i = 1; i < slots; i++)
            sb.Append("        case ").Append(i).Append(": t = textureLod(uTextures[").Append(i).Append("], TexCoord, 0.0); break;\n");
        sb.Append("        default: t = textureLod(uTextures[0], TexCoord, 0.0); break;\n    }\n    FragColor = t * Color;\n}\n");
        return sb.ToString();
    }

    public void Use() => _gl.UseProgram(_handle);

    public void SetProjection(Matrix4x4 matrix)
    {
        if (_projectionLoc == -1) return;
        unsafe
        {
            _gl.UniformMatrix4(_projectionLoc, 1, false, (float*)&matrix);
        }
    }

    public void Dispose()
    {
        if (_handle != 0)
            _gl.DeleteProgram(_handle);
    }

    private uint CreateProgram(string vertex, string fragment)
    {
        var program = _gl.CreateProgram();
        var vs = Compile(ShaderType.VertexShader, vertex);
        var fs = Compile(ShaderType.FragmentShader, fragment);
        _gl.AttachShader(program, vs);
        _gl.AttachShader(program, fs);
        _gl.LinkProgram(program);
        _gl.GetProgram(program, ProgramPropertyARB.LinkStatus, out var ok);
        if (ok == 0)
            throw new InvalidOperationException($"GUI shader link failed: {_gl.GetProgramInfoLog(program)}");
        _gl.DetachShader(program, vs);
        _gl.DetachShader(program, fs);
        _gl.DeleteShader(vs);
        _gl.DeleteShader(fs);
        return program;
    }

    private uint Compile(ShaderType type, string source)
    {
        source = AdaptForContext(source);
        var shader = _gl.CreateShader(type);
        _gl.ShaderSource(shader, source);
        _gl.CompileShader(shader);
        _gl.GetShader(shader, ShaderParameterName.CompileStatus, out var ok);
        if (ok == 0)
            throw new InvalidOperationException($"GUI shader compile failed: {_gl.GetShaderInfoLog(shader)}");
        return shader;
    }

    private string AdaptForContext(string source)
    {
        var version = _gl.GetStringS(StringName.Version);
        if (string.IsNullOrEmpty(version) || !version.Contains("OpenGL ES", StringComparison.OrdinalIgnoreCase))
            return source;

        var trimmed = source.TrimStart();
        if (trimmed.StartsWith("#version 300 es", StringComparison.Ordinal))
            return source;

        if (trimmed.StartsWith("#version 330", StringComparison.Ordinal))
        {
            var nl = trimmed.IndexOf('\n');
            var body = nl >= 0 ? trimmed[(nl + 1)..] : string.Empty;
            return "#version 300 es\nprecision highp float;\nprecision highp int;\n" + body;
        }

        return "#version 300 es\nprecision highp float;\nprecision highp int;\n" + source;
    }
}
