namespace NyxGuiRender.Gl;

/// <summary>8-bit RGBA colour with conversion from <see cref="NyxGui.NyxColor"/>.</summary>
public readonly struct GuiColor
{
    public GuiColor(byte r, byte g, byte b, byte a = 255)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }

    public byte R { get; }
    public byte G { get; }
    public byte B { get; }
    public byte A { get; }

    /// <summary>RGBA8 packed little-endian (R in the low byte) for normalized ubyte4 vertex attributes.</summary>
    public uint Packed => (uint)(R | (G << 8) | (B << 16) | (A << 24));

    /// <summary>Converts from the NyxGUI colour type (same layout, different namespace).</summary>
    public static GuiColor FromNyx(NyxGui.NyxColor c) => new(c.R, c.G, c.B, c.A);
}
