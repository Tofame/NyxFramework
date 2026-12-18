using System.Numerics;
using NyxGui;
using NyxGuiRender.Gl;

namespace NyxGuiRender;

/// <summary>
/// Implements NyxClient-style 9-slice / bordered-image drawing.
///
/// The source image is divided into 9 regions by border insets (top, bottom, left, right):
/// 4 corners drawn 1:1, 4 edges repeated along one axis, and a center repeated in both axes.
/// This allows scalable UI borders with fixed-size corners.
/// </summary>
internal static class NineSlice
{
    /// <summary>
    /// NyxClient <c>UIWidget::drawImage</c> bordered path — per-edge source insets, 1:1 on screen, tiles repeated.
    /// </summary>
    public static void Draw(
        GuiSpriteBatch batch,
        GuiTexture tex,
        NyxRect dest,
        NyxRect clip,
        NyxImageBorders borders,
        GuiColor tint)
    {
        if (dest.Width <= 0 || dest.Height <= 0 || clip.Width <= 0 || clip.Height <= 0 || !borders.HasAny)
            return;

        var top = borders.Top;
        var bottom = borders.Bottom;
        var left = borders.Left;
        var right = borders.Right;

        var sx = clip.X;
        var sy = clip.Y;
        var sw = clip.Width;
        var sh = clip.Height;

        var topLeftCorner = new NyxRect(sx, sy, left, top);
        var topRightCorner = new NyxRect(sx + sw - right, sy, right, top);
        var bottomLeftCorner = new NyxRect(sx, sy + sh - bottom, left, bottom);
        var bottomRightCorner = new NyxRect(sx + sw - right, sy + sh - bottom, right, bottom);
        var topBorder = new NyxRect(sx + left, sy, Math.Max(0, sw - left - right), top);
        var bottomBorder = new NyxRect(sx + left, sy + sh - bottom, Math.Max(0, sw - left - right), bottom);
        var leftBorder = new NyxRect(sx, sy + top, left, Math.Max(0, sh - top - bottom));
        var rightBorder = new NyxRect(sx + sw - right, sy + top, right, Math.Max(0, sh - top - bottom));
        var center = new NyxRect(sx + left, sy + top, Math.Max(0, sw - left - right), Math.Max(0, sh - top - bottom));

        var centerW = Math.Max(0, dest.Width - left - right);
        var centerH = Math.Max(0, dest.Height - top - bottom);

        var dx = dest.X;
        var dy = dest.Y;

        if (centerW > 0 && centerH > 0)
            DrawRepeated(batch, tex, new NyxRect(dx + left, dy + top, centerW, centerH), center, tint);

        DrawRepeated(batch, tex, new NyxRect(dx, dy, left, top), topLeftCorner, tint);
        DrawRepeated(batch, tex, new NyxRect(dx + left, dy, centerW, top), topBorder, tint);
        DrawRepeated(batch, tex, new NyxRect(dx + left + centerW, dy, right, top), topRightCorner, tint);
        DrawRepeated(batch, tex, new NyxRect(dx, dy + top, left, centerH), leftBorder, tint);
        DrawRepeated(batch, tex, new NyxRect(dx + left + centerW, dy + top, right, centerH), rightBorder, tint);
        DrawRepeated(batch, tex, new NyxRect(dx, dy + top + centerH, left, bottom), bottomLeftCorner, tint);
        DrawRepeated(batch, tex, new NyxRect(dx + left, dy + top + centerH, centerW, bottom), bottomBorder, tint);
        DrawRepeated(batch, tex, new NyxRect(dx + left + centerW, dy + top + centerH, right, bottom), bottomRightCorner, tint);
    }

    /// <summary>NyxClient <c>CoordsBuffer::addRepeatedRects</c> — tile <paramref name="src"/> across <paramref name="dest"/>.</summary>
    private static void DrawRepeated(
        GuiSpriteBatch batch,
        GuiTexture tex,
        NyxRect dest,
        NyxRect src,
        GuiColor tint)
    {
        if (dest.Width <= 0 || dest.Height <= 0 || src.Width <= 0 || src.Height <= 0)
            return;

        for (var y = dest.Y; y < dest.Bottom; y += src.Height)
        {
            var partialDestH = Math.Min(src.Height, dest.Bottom - y);
            var partialSrcY = src.Y;
            var partialSrcH = src.Height;
            if (partialDestH < src.Height)
                partialSrcH = partialDestH;

            for (var x = dest.X; x < dest.Right; x += src.Width)
            {
                var partialDestW = Math.Min(src.Width, dest.Right - x);
                var partialSrcX = src.X;
                var partialSrcW = src.Width;
                if (partialDestW < src.Width)
                    partialSrcW = partialDestW;

                DrawStretch(
                    batch,
                    tex,
                    new NyxRect(x, y, partialDestW, partialDestH),
                    new NyxRect(partialSrcX, partialSrcY, partialSrcW, partialSrcH),
                    tint);
            }
        }
    }

    private static void DrawStretch(
        GuiSpriteBatch batch,
        GuiTexture tex,
        NyxRect dest,
        NyxRect src,
        GuiColor tint)
    {
        if (dest.Width <= 0 || dest.Height <= 0 || src.Width <= 0 || src.Height <= 0)
            return;

        var tw = tex.Width;
        var th = tex.Height;
        var u0 = src.X / (float)tw;
        var v0 = src.Y / (float)th;
        var u1 = src.Right / (float)tw;
        var v1 = src.Bottom / (float)th;
        batch.Draw(
            tex,
            new Vector2(dest.X, dest.Y),
            new Vector2(dest.Width, dest.Height),
            tint,
            new Vector2(u0, v0),
            new Vector2(u1, v1));
    }

    /// <summary>
    /// Draws a symmetric 9-slice mask stretched (not tiled) to <paramref name="dest"/>,
    /// supporting vertical gradients across all 9 cells in at most 9 quads.
    /// </summary>
    public static void DrawStretched(
        GuiSpriteBatch batch,
        GuiTexture tex,
        NyxRect dest,
        int borderPx,
        GuiColor topTint,
        GuiColor bottomTint,
        bool drawCenter = true)
    {
        if (dest.Width <= 0 || dest.Height <= 0 || tex.Width <= 0 || tex.Height <= 0)
            return;

        var b = Math.Min(borderPx, Math.Min(dest.Width / 2, dest.Height / 2));
        if (b <= 0)
        {
            batch.DrawGradient(tex, new Vector2(dest.X, dest.Y), new Vector2(dest.Width, dest.Height), topTint, bottomTint, Vector2.Zero, Vector2.One);
            return;
        }

        var tw = (float)tex.Width;
        var th = (float)tex.Height;
        var uL = borderPx / tw;
        var uR = (tex.Width - borderPx) / tw;
        var vT = borderPx / th;
        var vB = (tex.Height - borderPx) / th;

        var x0 = dest.X;
        var x1 = dest.X + b;
        var x2 = dest.Right - b;
        var y0 = dest.Y;
        var y1 = dest.Y + b;
        var y2 = dest.Bottom - b;
        var cw = x2 - x1;
        var ch = y2 - y1;

        var invH = 1f / dest.Height;
        var cY1 = LerpColor(topTint, bottomTint, b * invH);
        var cY2 = LerpColor(topTint, bottomTint, (dest.Height - b) * invH);

        // Top row
        EmitCell(batch, tex, x0, y0, b, b, 0f, 0f, uL, vT, topTint, cY1);
        if (cw > 0)
            EmitCell(batch, tex, x1, y0, cw, b, uL, 0f, uR, vT, topTint, cY1);
        EmitCell(batch, tex, x2, y0, b, b, uR, 0f, 1f, vT, topTint, cY1);

        // Middle row
        if (ch > 0)
        {
            EmitCell(batch, tex, x0, y1, b, ch, 0f, vT, uL, vB, cY1, cY2);
            if (drawCenter && cw > 0)
                EmitCell(batch, tex, x1, y1, cw, ch, uL, vT, uR, vB, cY1, cY2);
            EmitCell(batch, tex, x2, y1, b, ch, uR, vT, 1f, vB, cY1, cY2);
        }

        // Bottom row
        EmitCell(batch, tex, x0, y2, b, b, 0f, vB, uL, 1f, cY2, bottomTint);
        if (cw > 0)
            EmitCell(batch, tex, x1, y2, cw, b, uL, vB, uR, 1f, cY2, bottomTint);
        EmitCell(batch, tex, x2, y2, b, b, uR, vB, 1f, 1f, cY2, bottomTint);
    }

    private static void EmitCell(
        GuiSpriteBatch batch,
        GuiTexture tex,
        float x, float y, float w, float h,
        float u0, float v0, float u1, float v1,
        GuiColor top, GuiColor bottom)
    {
        batch.DrawGradient(tex, new Vector2(x, y), new Vector2(w, h), top, bottom, new Vector2(u0, v0), new Vector2(u1, v1));
    }

    private static GuiColor LerpColor(GuiColor a, GuiColor b, float t)
    {
        if (a.Packed == b.Packed)
            return a;
        return new GuiColor(
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t),
            (byte)(a.A + (b.A - a.A) * t));
    }
}
