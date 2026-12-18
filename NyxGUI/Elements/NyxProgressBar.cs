namespace NyxGui;

/// <summary>Filled progress indicator between <see cref="Minimum"/> and <see cref="Maximum"/>.</summary>
public sealed class NyxProgressBar : NyxWidget
{
    public NyxProgressBar(string? id = null) : base(0) { Id = id; }

    public float Minimum { get; set; }
    public float Maximum { get; set; } = 100f;

    private float _value;
    private string? _cachedLabel;
    private float _cachedLabelVal = float.NaN;
    private float _cachedLabelMax = float.NaN;

    public float Value
    {
        get => _value;
        set { _value = value; InvalidateRender(); }
    }

    public bool ShowLabel { get; set; } = true;

    /// <summary>Optional custom fill color override (e.g. HP red, mana blue).</summary>
    public NyxColor? FillColor { get; set; }

    public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
    {
        if (!TryBeginPaintVisual(out var visual)) return;

        try
        {
            var r = Math.Min(theme.ControlRadius, Bounds.Height * 0.5f);
            painter.FillRoundedRect(Bounds, Tint(theme.ProgressTrack, visual), r);
            var t = Maximum > Minimum ? (_value - Minimum) / (Maximum - Minimum) : 0f;
            t = Math.Clamp(t, 0f, 1f);
            var fillW = (int)(Bounds.Width * t);
            if (fillW > 0)
            {
                var fillRect = new NyxRect(Bounds.X, Bounds.Y, fillW, Bounds.Height);
                var topColor = FillColor ?? theme.ProgressFillTop;
                var botColor = FillColor ?? theme.ProgressFill;
                painter.FillRectGradient(fillRect, Tint(topColor, visual), Tint(botColor, visual), r);
            }

            painter.DrawRoundedRect(Bounds, Tint(theme.PanelBorderSubtle, visual), r, 1);

            if (ShowLabel)
            {
                if (_cachedLabel is null || _cachedLabelVal != _value || _cachedLabelMax != Maximum)
                {
                    _cachedLabelVal = _value;
                    _cachedLabelMax = Maximum;
                    _cachedLabel = $"{Math.Round(_value, 1)} / {Math.Round(Maximum, 1)}";
                }
                painter.DrawText(Bounds, _cachedLabel, NyxTextAlign.Center, Tint(theme.TextPrimary, visual), GetPaintFont());
            }
        }
        finally
        {
            EndPaintVisual();
        }
    }
}
