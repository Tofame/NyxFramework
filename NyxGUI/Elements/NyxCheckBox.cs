namespace NyxGui;

public sealed class NyxCheckBoxChangedEventArgs : EventArgs
{
    public NyxCheckBoxChangedEventArgs(bool isChecked) => IsChecked = isChecked;
    public bool IsChecked { get; }
}

/// <summary>Two-state toggle checkbox.</summary>
public sealed class NyxCheckBox : NyxWidget, ICapturesPointer
{
    public NyxCheckBox(string? id = null) : base(0) { Id = id; }

    public string Label { get; set; } = string.Empty;

    private bool _isChecked;
    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked == value) return;
            _isChecked = value;
            Changed?.Invoke(this, new NyxCheckBoxChangedEventArgs(_isChecked));
            InvalidateRender();
        }
    }

    public event EventHandler<NyxCheckBoxChangedEventArgs>? Changed;

    private NyxRect BoxRect
    {
        get
        {
            var side = Math.Min(16, Math.Min(Bounds.Width, Bounds.Height));
            return new NyxRect(Bounds.X + 2, Bounds.Y + (Bounds.Height - side) / 2, side, side);
        }
    }

    private NyxRect LabelRect =>
        new(BoxRect.Right + 6, Bounds.Y, Math.Max(0, Bounds.Width - BoxRect.Width - 10), Bounds.Height);

    public override void OnMouseUp(int x, int y, NyxMouseButton button)
    {
        base.OnMouseUp(x, y, button);
        if (button == NyxMouseButton.Left && PointerInside)
        {
            IsChecked = !IsChecked;
        }
    }

    public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
    {
        if (!TryBeginPaintVisual(out var visual)) return;

        try
        {
            var box = BoxRect;
            var r = theme.SmallRadius;

            if (IsChecked)
            {
                var fill = PointerPressed ? theme.AccentPressed : PointerInside ? theme.AccentHover : theme.CheckOn;
                painter.FillRoundedRect(box, Tint(fill, visual), r);
                painter.DrawCheckmark(box, Tint(theme.TextOnAccent, visual));
            }
            else
            {
                var face = PointerPressed
                    ? theme.ButtonFacePressed
                    : PointerInside ? theme.ButtonFaceHover : theme.InputBackground;
                var border = PointerInside ? theme.ButtonBorderHover : theme.InputBorder;
                painter.FillRoundedRect(box, Tint(face, visual), r);
                painter.DrawRoundedRect(box, Tint(border, visual), r, 1);
            }

            if (!string.IsNullOrEmpty(Label))
            {
                var font = GetPaintFont();
                painter.MeasureText(Label, font, out _, out var th);
                var labelRect = new NyxRect(LabelRect.X, Bounds.Y + Math.Max(0, (Bounds.Height - th) / 2), LabelRect.Width, Math.Max(th, 1));
                painter.DrawText(labelRect, Label, NyxTextAlign.TopLeft, Tint(theme.TextPrimary, visual), font);
            }
        }
        finally
        {
            EndPaintVisual();
        }
    }
}
