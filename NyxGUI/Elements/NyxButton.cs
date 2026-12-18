namespace NyxGui;

/// <summary>Push button with hover/pressed visuals and click events.</summary>
public class NyxButton : NyxWidget, ICapturesPointer
{
    public NyxButton(string? id = null) : base(0) { Id = id; }

    public string Label { get; set; } = string.Empty;

    /// <summary>Optional metadata (not shown in UI). Use <see cref="NyxElement.Tooltip"/> for hover hints.</summary>
    public string Description { get; set; } = string.Empty;


    /// <summary>Toggle/selection state. Uses NyxClient $on styling via <see cref="NyxElement.IsOn"/>.</summary>
    public bool IsSelected
    {
        get => IsOn;
        set => IsOn = value;
    }

    /// <summary>Uses the theme's accent palette (primary CTA button) when no image skin is set.</summary>
    public bool IsPrimary { get; set; }

    public event EventHandler<NyxClickEventArgs>? Click;

    /// <summary>Event raised when the button is right-clicked.</summary>
    public event EventHandler<NyxClickEventArgs>? RightClick;

    public override void OnMouseUp(int x, int y, NyxMouseButton button)
    {
        base.OnMouseUp(x, y, button);
        if (button == NyxMouseButton.Left && PointerInside)
        {
            var args = new NyxClickEventArgs(NyxEventType.Click, this, x, y);
            Click?.Invoke(this, args);
            this.RaiseEvent(args);
        }
        else if (button == NyxMouseButton.Right && PointerInside)
        {
            var args = new NyxClickEventArgs(NyxEventType.RightClick, this, x, y);
            RightClick?.Invoke(this, args);
        }
    }

    public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
    {
        if (!TryBeginPaintVisual(out var visual)) return;

        try
        {
            var hasSkin = visual.Image is not null && !string.IsNullOrEmpty(visual.Image.ImageSource);
            var useAccent = !hasSkin && !visual.HasBackground && (IsPrimary || IsSelected);

            if (hasSkin)
            {
                PaintBackground(painter, visual);
                if (visual.HasBorder)
                    PaintStateBorder(painter, visual);
            }
            else if (visual.HasBackground)
            {
                painter.FillRoundedRect(Bounds, Tint(visual.BackgroundColor!.Value, visual), theme.ControlRadius);
                if (visual.HasBorder)
                    painter.DrawRoundedRect(Bounds, Tint(visual.BorderColor!.Value, visual), theme.ControlRadius, visual.BorderWidth!.Value);
            }
            else
            {
                var r = theme.ControlRadius;
                NyxColor top, bot, border;
                if (useAccent)
                {
                    top = PointerPressed ? theme.AccentPressed : PointerInside ? theme.AccentHover : theme.Accent;
                    bot = PointerPressed ? theme.AccentPressed : theme.AccentPressed;
                    border = PointerInside ? theme.AccentHover : theme.Accent;
                }
                else
                {
                    top = PointerPressed ? theme.ButtonFacePressed : PointerInside ? theme.ButtonFaceHover : theme.ButtonFace;
                    bot = PointerPressed ? theme.ButtonFacePressed : PointerInside ? theme.ButtonFaceHoverBottom : theme.ButtonFaceBottom;
                    border = PointerInside ? theme.ButtonBorderHover : theme.ButtonBorder;
                }

                painter.FillRectGradient(Bounds, Tint(top, visual), Tint(bot, visual), r);
                if (!PointerPressed && Bounds.Height >= 16)
                {
                    // Subtle top specular highlight for depth
                    painter.FillRect(new NyxRect(Bounds.X + 4, Bounds.Y + 1, Math.Max(0, Bounds.Width - 8), 1), Tint(theme.ButtonHighlight, visual));
                }
                painter.DrawRoundedRect(Bounds, Tint(visual.HasBorder ? visual.BorderColor!.Value : border, visual), r, visual.HasBorder ? visual.BorderWidth!.Value : 1);
            }

            var textColor = useAccent ? theme.TextOnAccent : theme.TextPrimary;
            var textBounds = PointerPressed && !hasSkin
                ? new NyxRect(TextLayoutBounds.X, TextLayoutBounds.Y + 1, TextLayoutBounds.Width, TextLayoutBounds.Height)
                : TextLayoutBounds;
            painter.DrawText(textBounds, Label, NyxTextAlign.Center, Tint(textColor, visual), GetPaintFont());
        }
        finally
        {
            EndPaintVisual();
        }
    }
}
