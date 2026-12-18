using System;
using System.Collections.Generic;
using Silk.NET.OpenGL;
using SkiaSharp;

namespace NyxGuiRender.Gl;

/// <summary>
/// Caches small anti-aliased white Skia-rasterized 9-slice textures for rounded rectangles,
/// rounded borders, soft drop shadows, and checkmarks.  All shapes batch into the regular
/// <see cref="GuiSpriteBatch"/> with zero extra shaders or vertex attributes.
/// </summary>
internal sealed class GuiShapeCache : IDisposable
{
	private readonly GL _gl;
	private readonly Dictionary<long, (GuiTexture Texture, int BorderPx)> _cache = new();

	public GuiShapeCache(GL gl)
	{
		_gl = gl;
	}

	public (GuiTexture Texture, int BorderPx) GetRoundedFill(int radius)
	{
		var r = Math.Clamp(radius, 1, 64);
		var key = MakeKey(1, r, 0);
		if (_cache.TryGetValue(key, out var entry))
			return entry;

		var border = r + 1;
		var size = border * 2 + 4;
		var tex = Rasterize(size, size, canvas =>
		{
			using var paint = new SKPaint
			{
				Color = SKColors.White,
				IsAntialias = true,
				Style = SKPaintStyle.Fill,
			};
			canvas.DrawRoundRect(new SKRect(0, 0, size, size), r, r, paint);
		});

		entry = (tex, border);
		_cache[key] = entry;
		return entry;
	}

	public (GuiTexture Texture, int BorderPx) GetRoundedBorder(int radius, int thickness)
	{
		var r = Math.Clamp(radius, 1, 64);
		var t = Math.Clamp(thickness, 1, 12);
		var key = MakeKey(2, r, t);
		if (_cache.TryGetValue(key, out var entry))
			return entry;

		var border = Math.Max(r, t) + 2;
		var size = border * 2 + 4;
		var half = t * 0.5f;
		var tex = Rasterize(size, size, canvas =>
		{
			using var paint = new SKPaint
			{
				Color = SKColors.White,
				IsAntialias = true,
				Style = SKPaintStyle.Stroke,
				StrokeWidth = t,
			};
			var insetR = Math.Max(0.5f, r - half);
			canvas.DrawRoundRect(new SKRect(half, half, size - half, size - half), insetR, insetR, paint);
		});

		entry = (tex, border);
		_cache[key] = entry;
		return entry;
	}

	public (GuiTexture Texture, int BorderPx) GetShadow(int radius, int spread)
	{
		var r = Math.Clamp(radius, 0, 48);
		var s = Math.Clamp(spread, 2, 32);
		var key = MakeKey(3, r, s);
		if (_cache.TryGetValue(key, out var entry))
			return entry;

		var border = r + s + 2;
		var size = border * 2 + 4;
		var tex = Rasterize(size, size, canvas =>
		{
			using var filter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, s * 0.45f);
			using var paint = new SKPaint
			{
				Color = SKColors.White,
				IsAntialias = true,
				Style = SKPaintStyle.Fill,
				MaskFilter = filter,
			};
			canvas.DrawRoundRect(new SKRect(s, s, size - s, size - s), r, r, paint);
		});

		entry = (tex, border);
		_cache[key] = entry;
		return entry;
	}

	public GuiTexture GetCheckmark(int size)
	{
		var s = Math.Clamp(size, 10, 48);
		var key = MakeKey(4, s, 0);
		if (_cache.TryGetValue(key, out var entry))
			return entry.Texture;

		var tex = Rasterize(s, s, canvas =>
		{
			using var paint = new SKPaint
			{
				Color = SKColors.White,
				IsAntialias = true,
				Style = SKPaintStyle.Stroke,
				StrokeWidth = Math.Max(1.8f, s * 0.14f),
				StrokeCap = SKStrokeCap.Round,
				StrokeJoin = SKStrokeJoin.Round,
			};
			var x0 = s * 0.22f; var y0 = s * 0.52f;
			var x1 = s * 0.42f; var y1 = s * 0.72f;
			var x2 = s * 0.78f; var y2 = s * 0.30f;
			canvas.DrawLine(x0, y0, x1, y1, paint);
			canvas.DrawLine(x1, y1, x2, y2, paint);
		});

		_cache[key] = (tex, 0);
		return tex;
	}

	private GuiTexture Rasterize(int w, int h, Action<SKCanvas> draw)
	{
		var info = new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Unpremul);
		using var bitmap = new SKBitmap(info);
		using var canvas = new SKCanvas(bitmap);
		canvas.Clear(SKColors.Transparent);
		draw(canvas);
		canvas.Flush();

		var bytes = new byte[w * h * 4];
		var ptr = bitmap.GetPixels();
		System.Runtime.InteropServices.Marshal.Copy(ptr, bytes, 0, bytes.Length);

		// Keep RGB pure white (255) and preserve Skia's anti-aliased alpha so
		// SrcAlpha/OneMinusSrcAlpha blending never produces dark halos on edges.
		for (var i = 0; i < bytes.Length; i += 4)
		{
			if (bytes[i + 3] > 0)
			{
				bytes[i] = 255;
				bytes[i + 1] = 255;
				bytes[i + 2] = 255;
			}
		}

		return new GuiTexture(_gl, w, h, bytes, linearFilter: true);
	}

	private static long MakeKey(int kind, int a, int b) =>
		((long)kind << 32) | ((long)a << 16) | (uint)b;

	public void Dispose()
	{
		foreach (var entry in _cache.Values)
			entry.Texture.Dispose();
		_cache.Clear();
	}
}
