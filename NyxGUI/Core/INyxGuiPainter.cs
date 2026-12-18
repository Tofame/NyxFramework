namespace NyxGui;

/// <summary>
/// Host-provided drawing backend. Widgets call these from <see cref="NyxElement.Paint"/>.
/// </summary>
public interface INyxGuiPainter
{
    void PushClip(NyxRect rect);

    void PopClip();

    void FillRect(NyxRect rect, NyxColor color);

    void DrawRect(NyxRect rect, NyxColor color, int thickness = 1);

    void DrawText(
        NyxRect bounds,
        ReadOnlySpan<char> text,
        NyxTextAlign align,
        NyxColor color,
        NyxFontStyle? font = null);

    /// <summary>Pixel size of <paramref name="text"/> for <paramref name="font"/> (0×0 if unavailable).</summary>
    void MeasureText(ReadOnlySpan<char> text, NyxFontStyle? font, out int width, out int height);

    /// <summary>Draws a textured quad or 9-slice using <see cref="NyxImagePaintCommand"/>.</summary>
    void DrawImage(in NyxImagePaintCommand command);

    /// <summary>Draws a 32×32 RGBA sprite (<see cref="NyxRender.Sprite.Rgba32Length"/> bytes) into <paramref name="dest"/>.</summary>
    void DrawSprite32(NyxRect dest, ReadOnlySpan<byte> rgba4096, uint cacheKey = 0, bool smooth = false);

    /// <summary>Fills a rectangle with anti-aliased rounded corners.</summary>
    void FillRoundedRect(NyxRect rect, NyxColor color, float radius) => FillRect(rect, color);

    /// <summary>Draws a rounded rectangle outline.</summary>
    void DrawRoundedRect(NyxRect rect, NyxColor color, float radius, int thickness = 1) => DrawRect(rect, color, thickness);

    /// <summary>Fills a rectangle with a vertical two-color gradient and optional rounded corners.</summary>
    void FillRectGradient(NyxRect rect, NyxColor topColor, NyxColor bottomColor, float radius = 0f) =>
        FillRoundedRect(rect, topColor, radius);

    /// <summary>Draws a soft drop shadow behind <paramref name="rect"/>.</summary>
    void DrawShadow(NyxRect rect, float radius, int spread = 8, int offsetY = 3, byte alpha = 90) { }

    /// <summary>Draws a crisp vector checkmark centered inside <paramref name="rect"/>.</summary>
    void DrawCheckmark(NyxRect rect, NyxColor color)
    {
        var inset = rect.Inset(Math.Max(2, rect.Width / 4));
        if (inset.Width > 0 && inset.Height > 0)
            FillRect(inset, color);
    }
}
