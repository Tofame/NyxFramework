namespace NyxGui;

/// <summary>
/// Flutter-style page layout container providing an optional top AppBar, safe-area Body,
/// optional <see cref="NyxBottomNavBar"/>, and optional floating action button (<see cref="NyxTouchButton"/>).
/// </summary>
public sealed class NyxScaffold : NyxContainer
{
	private NyxElement? _body;
	private NyxBottomNavBar? _bottomBar;
	private NyxTouchButton? _fab;

	public NyxScaffold(NyxRect bounds, uint internalId = 0) : base(bounds, internalId) { }

	public NyxScaffold(string? id = null) : base(NyxRect.Empty, 0) { Id = id; }

	/// <summary>When non-empty, renders a modern top AppBar with this title.</summary>
	public string Title { get; set; } = string.Empty;

	public int AppBarHeight { get; set; } = 48;

	public int BottomBarHeight { get; set; } = 56;

	public int FabSize { get; set; } = 56;

	/// <summary>When true, leaves the body area transparent so a game world rendered behind the UI stays visible.</summary>
	public bool TransparentBody { get; set; }

	public NyxElement? Body
	{
		get => _body;
		set
		{
			if (ReferenceEquals(_body, value)) return;
			if (_body is not null) RemoveChild(_body);
			_body = value;
			if (_body is not null) AddChild(_body);
			LayoutSlots();
		}
	}

	public NyxBottomNavBar? BottomBar
	{
		get => _bottomBar;
		set
		{
			if (ReferenceEquals(_bottomBar, value)) return;
			if (_bottomBar is not null) RemoveChild(_bottomBar);
			_bottomBar = value;
			if (_bottomBar is not null) AddChild(_bottomBar);
			LayoutSlots();
		}
	}

	public NyxTouchButton? FloatingActionButton
	{
		get => _fab;
		set
		{
			if (ReferenceEquals(_fab, value)) return;
			if (_fab is not null) RemoveChild(_fab);
			_fab = value;
			if (_fab is not null) AddChild(_fab);
			LayoutSlots();
		}
	}

	public override void SetBounds(NyxRect bounds)
	{
		base.SetBounds(bounds);
		LayoutSlots();
	}

	public override void Arrange(NyxRect finalRect)
	{
		base.SetBounds(finalRect);
		LayoutSlots();
	}

	public void LayoutSlots()
	{
		var topY = Bounds.Y + (string.IsNullOrEmpty(Title) ? 0 : Math.Min(AppBarHeight, Bounds.Height));
		var bottomH = _bottomBar is { Visible: true } ? Math.Min(BottomBarHeight, Bounds.Height) : 0;
		var bodyH = Math.Max(0, Bounds.Bottom - topY - bottomH);

		if (_body is not null)
		{
			var bodyRect = new NyxRect(Bounds.X, topY, Bounds.Width, bodyH);
			_body.Arrange(bodyRect);
		}

		if (_bottomBar is not null)
		{
			_bottomBar.SetBounds(new NyxRect(Bounds.X, Bounds.Bottom - bottomH, Bounds.Width, bottomH));
		}

		if (_fab is not null)
		{
			var s = Math.Max(36, FabSize);
			_fab.SetBounds(new NyxRect(Bounds.Right - s - 16, Bounds.Bottom - bottomH - s - 16, s, s));
			BringChildToFront(_fab);
		}
	}

	public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
	{
		if (!TryBeginPaintVisual(out var visual)) return;

		try
		{
			if (!TransparentBody)
				painter.FillRect(Bounds, Tint(theme.PanelBackground, visual));

			if (!string.IsNullOrEmpty(Title))
			{
				var hh = Math.Min(AppBarHeight, Bounds.Height);
				var bar = new NyxRect(Bounds.X, Bounds.Y, Bounds.Width, hh);
				painter.FillRect(bar, Tint(theme.PanelHeader, visual));
				painter.FillRect(new NyxRect(Bounds.X, bar.Bottom - 1, Bounds.Width, 1), Tint(theme.PanelBorder, visual));

				var font = GetPaintFont();
				painter.MeasureText(Title, font, out _, out var th);
				var titleRect = new NyxRect(Bounds.X + 16, Bounds.Y + Math.Max(0, (hh - th) / 2), Math.Max(0, Bounds.Width - 32), Math.Max(th, 1));
				painter.DrawText(titleRect, Title, NyxTextAlign.TopLeft, Tint(theme.TextPrimary, visual), font);
			}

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
