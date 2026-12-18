namespace NyxGui;

/// <summary>Elevated rounded surface container with drop shadow and optional header.</summary>
public sealed class NyxCard : NyxContainer
{
	public NyxCard(NyxRect bounds, uint internalId = 0) : base(bounds, internalId) { }

	public NyxCard(string? id = null) : base(NyxRect.Empty, 0) { Id = id; }

	public string Title { get; set; } = string.Empty;

	public string Subtitle { get; set; } = string.Empty;

	public int HeaderHeight { get; set; } = 36;

	public bool ShowShadow { get; set; } = true;

	public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
	{
		if (!TryBeginPaintVisual(out var visual)) return;

		try
		{
			var r = theme.PanelRadius;
			if (ShowShadow)
				painter.DrawShadow(Bounds, r, spread: 10, offsetY: 4, alpha: 95);

			var bg = visual.HasBackground ? visual.BackgroundColor!.Value : theme.PanelBackgroundElevated;
			var border = visual.HasBorder ? visual.BorderColor!.Value : theme.PanelBorder;
			painter.FillRoundedRect(Bounds, Tint(bg, visual), r);

			if (!string.IsNullOrEmpty(Title))
			{
				var hh = Math.Min(HeaderHeight, Bounds.Height);
				var headerRect = new NyxRect(Bounds.X, Bounds.Y, Bounds.Width, hh);
				painter.FillRoundedRect(headerRect, Tint(theme.PanelHeader, visual), r);
				painter.FillRect(new NyxRect(Bounds.X + 1, Bounds.Y + hh - 1, Math.Max(0, Bounds.Width - 2), 1), Tint(theme.Separator, visual));

				var font = GetPaintFont();
				if (!string.IsNullOrEmpty(Subtitle))
				{
					painter.DrawText(new NyxRect(Bounds.X + 12, Bounds.Y + 4, Math.Max(0, Bounds.Width - 24), hh / 2), Title, NyxTextAlign.TopLeft, Tint(theme.TextPrimary, visual), font);
					painter.DrawText(new NyxRect(Bounds.X + 12, Bounds.Y + hh / 2 + 1, Math.Max(0, Bounds.Width - 24), hh / 2), Subtitle, NyxTextAlign.TopLeft, Tint(theme.TextMuted, visual), font);
				}
				else
				{
					painter.MeasureText(Title, font, out _, out var th);
					painter.DrawText(new NyxRect(Bounds.X + 12, Bounds.Y + Math.Max(0, (hh - th) / 2), Math.Max(0, Bounds.Width - 24), Math.Max(th, 1)), Title, NyxTextAlign.TopLeft, Tint(theme.TextPrimary, visual), font);
				}
			}

			painter.DrawRoundedRect(Bounds, Tint(border, visual), r, visual.HasBorder ? visual.BorderWidth!.Value : 1);

			foreach (var child in Children)
				child.Paint(painter, theme);

			NyxTooltipRouting.PaintActiveTooltip(this, painter, theme);
		}
		finally
		{
			EndPaintVisual();
		}
	}
}
