namespace NyxGui;

public enum NyxBadgeVariant
{
	Default = 0,
	Accent = 1,
	Success = 2,
	Warning = 3,
	Danger = 4,
}

/// <summary>Compact rounded pill badge for counts, statuses, and tags.</summary>
public sealed class NyxBadge : NyxWidget
{
	public NyxBadge(string? id = null) : base(0) { Id = id; }

	public string Text { get; set; } = string.Empty;

	public NyxBadgeVariant Variant { get; set; } = NyxBadgeVariant.Accent;

	public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
	{
		if (!TryBeginPaintVisual(out var visual)) return;

		try
		{
			var (bg, fg, border) = Variant switch
			{
				NyxBadgeVariant.Accent => (theme.Accent, theme.TextOnAccent, theme.AccentHover),
				NyxBadgeVariant.Success => (theme.Success, NyxColor.FromRgb(10, 26, 18), theme.Success),
				NyxBadgeVariant.Warning => (theme.Warning, NyxColor.FromRgb(30, 20, 6), theme.Warning),
				NyxBadgeVariant.Danger => (theme.Danger, theme.TextOnAccent, theme.Danger),
				_ => (theme.PanelBackgroundElevated, theme.TextPrimary, theme.PanelBorder),
			};

			var r = Bounds.Height * 0.5f;
			painter.FillRoundedRect(Bounds, Tint(bg, visual), r);
			if (Variant == NyxBadgeVariant.Default)
				painter.DrawRoundedRect(Bounds, Tint(border, visual), r, 1);

			if (!string.IsNullOrEmpty(Text))
				painter.DrawText(Bounds, Text, NyxTextAlign.Center, Tint(fg, visual), GetPaintFont());
		}
		finally
		{
			EndPaintVisual();
		}
	}
}
