namespace NyxGui;

public sealed class NyxSliderValueChangedEventArgs : EventArgs
{
    public NyxSliderValueChangedEventArgs(float value) => Value = value;
    public float Value { get; }
}

/// <summary>Horizontal value slider (0–1 by default).</summary>
public sealed class NyxSlider : NyxWidget, ICapturesPointer
{
    public NyxSlider(string? id = null) : base(0) { Id = id; }

    public float Minimum { get; set; }
    public float Maximum { get; set; } = 1f;

    private float _value;
    public float Value
    {
        get => _value;
        set
        {
            var clamped = Math.Clamp(value, Minimum, Maximum);
            if (Math.Abs(clamped - _value) < 0.0001f) return;
            _value = clamped;
            ValueChanged?.Invoke(this, new NyxSliderValueChangedEventArgs(_value));
            InvalidateRender();
        }
    }

    public event EventHandler<NyxSliderValueChangedEventArgs>? ValueChanged;

    private bool _dragThumb;

    private NyxRect TrackRect
    {
        get
        {
            const int trackH = 6;
            var pad = 8;
            return new NyxRect(Bounds.X + pad, Bounds.Y + (Bounds.Height - trackH) / 2, Math.Max(4, Bounds.Width - pad * 2), trackH);
        }
    }

    private NyxRect ThumbRect
    {
        get
        {
            var track = TrackRect;
            var t = Maximum > Minimum ? (_value - Minimum) / (Maximum - Minimum) : 0f;
            t = Math.Clamp(t, 0f, 1f);
            var size = Math.Min(16, Math.Max(12, Bounds.Height - 4));
            var cx = track.X + (int)(track.Width * t);
            return new NyxRect(cx - size / 2, Bounds.Y + (Bounds.Height - size) / 2, size, size);
        }
    }

    public override void OnMouseMove(int x, int y)
    {
        base.OnMouseMove(x, y);
        if (!_dragThumb) return;

        var track = TrackRect;
        var rel = Math.Clamp(x - track.X, 0, Math.Max(1, track.Width));
        var t = rel / (float)Math.Max(1, track.Width);
        Value = Minimum + t * (Maximum - Minimum);
    }

    public override void OnMouseDown(int x, int y, NyxMouseButton button)
    {
        base.OnMouseDown(x, y, button);
        if (!HitTest(x, y)) return;

        var thumb = ThumbRect;
        if (thumb.Contains(x, y))
        {
            _dragThumb = true;
            return;
        }

        var track = TrackRect;
        var rel = Math.Clamp(x - track.X, 0, Math.Max(1, track.Width));
        Value = Minimum + rel / (float)Math.Max(1, track.Width) * (Maximum - Minimum);
    }

    public override void OnMouseUp(int x, int y, NyxMouseButton button)
    {
        base.OnMouseUp(x, y, button);
        _dragThumb = false;
    }

    public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
    {
        if (!TryBeginPaintVisual(out var visual)) return;

        try
        {
            var track = TrackRect;
            var trackR = track.Height * 0.5f;
            painter.FillRoundedRect(track, Tint(theme.SliderTrack, visual), trackR);

            var t = Maximum > Minimum ? Math.Clamp((_value - Minimum) / (Maximum - Minimum), 0f, 1f) : 0f;
            var fillW = (int)(track.Width * t);
            if (fillW > 0)
                painter.FillRoundedRect(new NyxRect(track.X, track.Y, fillW, track.Height), Tint(theme.SliderFill, visual), trackR);

            var thumb = ThumbRect;
            var thumbR = thumb.Width * 0.5f;
            painter.DrawShadow(thumb, thumbR, spread: 4, offsetY: 1, alpha: 80);
            if (PointerInside || _dragThumb)
                painter.DrawRoundedRect(thumb.Inset(-2), Tint(theme.AccentGlow, visual), thumbR + 2f, 2);
            painter.FillRoundedRect(thumb, Tint(theme.SliderThumb, visual), thumbR);
            painter.DrawRoundedRect(thumb, Tint(_dragThumb ? theme.Accent : theme.ButtonBorder, visual), thumbR, 1);
        }
        finally
        {
            EndPaintVisual();
        }
    }
}
