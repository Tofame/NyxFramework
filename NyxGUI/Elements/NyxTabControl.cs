namespace NyxGui;

public sealed class NyxTabChangedEventArgs : EventArgs
{
	public NyxTabChangedEventArgs(int index, string title)
	{
		Index = index;
		Title = title;
	}

	public int Index { get; }
	public string Title { get; }
}

/// <summary>Modern tabbed container with top tab strip, active accent indicator, and switchable pages.</summary>
public sealed class NyxTabControl : NyxContainer
{
	private readonly List<(string Title, NyxElement Content)> _tabs = [];
	private int _selectedIndex = -1;
	private int _hoveredTab = -1;

	public NyxTabControl(NyxRect bounds, uint internalId = 0) : base(bounds, internalId) { }

	public NyxTabControl(string? id = null) : base(NyxRect.Empty, 0) { Id = id; }

	public int TabHeight { get; set; } = 32;

	public int SelectedIndex
	{
		get => _selectedIndex;
		set => SelectTab(value);
	}

	public int TabCount => _tabs.Count;

	public event EventHandler<NyxTabChangedEventArgs>? SelectedTabChanged;

	public void AddTab(string title, NyxElement content)
	{
		ArgumentNullException.ThrowIfNull(content);
		_tabs.Add((title ?? string.Empty, content));
		AddChild(content);

		if (_selectedIndex < 0)
			_selectedIndex = 0;

		SyncTabPages();
		InvalidateRender();
	}

	public void SelectTab(int index)
	{
		if (_tabs.Count == 0)
		{
			_selectedIndex = -1;
			return;
		}

		var clamped = Math.Clamp(index, 0, _tabs.Count - 1);
		if (clamped == _selectedIndex)
			return;

		_selectedIndex = clamped;
		SyncTabPages();
		SelectedTabChanged?.Invoke(this, new NyxTabChangedEventArgs(_selectedIndex, _tabs[_selectedIndex].Title));
		InvalidateRender();
	}

	public NyxRect ContentRect =>
		new(Bounds.X + 1, Bounds.Y + TabHeight + 1, Math.Max(0, Bounds.Width - 2), Math.Max(0, Bounds.Height - TabHeight - 2));

	private NyxRect GetTabRect(int index)
	{
		if (_tabs.Count == 0)
			return NyxRect.Empty;
		var w = Bounds.Width / _tabs.Count;
		var x = Bounds.X + index * w;
		var width = index == _tabs.Count - 1 ? Bounds.Right - x : w;
		return new NyxRect(x, Bounds.Y, width, TabHeight);
	}

	private void SyncTabPages()
	{
		var contentRect = ContentRect;
		for (var i = 0; i < _tabs.Count; i++)
		{
			var page = _tabs[i].Content;
			page.Visible = i == _selectedIndex;
			if (contentRect.Width > 0 && contentRect.Height > 0)
				page.SetBounds(contentRect);
		}
	}

	public override void SetBounds(NyxRect bounds)
	{
		base.SetBounds(bounds);
		SyncTabPages();
	}

	public override void OnMouseMove(int x, int y)
	{
		base.OnMouseMove(x, y);
		_hoveredTab = -1;
		if (y >= Bounds.Y && y < Bounds.Y + TabHeight && x >= Bounds.X && x < Bounds.Right)
		{
			for (var i = 0; i < _tabs.Count; i++)
			{
				if (GetTabRect(i).Contains(x, y))
				{
					_hoveredTab = i;
					break;
				}
			}
		}
	}

	public override void OnMouseDown(int x, int y, NyxMouseButton button)
	{
		if (button == NyxMouseButton.Left && y >= Bounds.Y && y < Bounds.Y + TabHeight && x >= Bounds.X && x < Bounds.Right)
		{
			for (var i = 0; i < _tabs.Count; i++)
			{
				if (GetTabRect(i).Contains(x, y))
				{
					SelectTab(i);
					return;
				}
			}
		}

		base.OnMouseDown(x, y, button);
	}

	public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
	{
		if (!TryBeginPaintVisual(out var visual)) return;

		try
		{
			var r = theme.PanelRadius;
			painter.FillRoundedRect(Bounds, Tint(theme.PanelBackground, visual), r);

			// Tab strip background
			var stripRect = new NyxRect(Bounds.X, Bounds.Y, Bounds.Width, TabHeight);
			painter.FillRoundedRect(stripRect, Tint(theme.TabInactive, visual), r);

			var font = GetPaintFont();
			for (var i = 0; i < _tabs.Count; i++)
			{
				var tabRect = GetTabRect(i);
				var active = i == _selectedIndex;
				var hovered = i == _hoveredTab;

				if (active)
				{
					var pill = new NyxRect(tabRect.X + 3, tabRect.Y + 3, Math.Max(0, tabRect.Width - 6), Math.Max(0, tabRect.Height - 5));
					painter.FillRoundedRect(pill, Tint(theme.TabActive, visual), theme.ControlRadius);
					// Active bottom accent indicator
					var indicatorW = Math.Max(12, pill.Width - 16);
					var indicatorX = pill.X + (pill.Width - indicatorW) / 2;
					painter.FillRoundedRect(new NyxRect(indicatorX, tabRect.Bottom - 3, indicatorW, 2), Tint(theme.Accent, visual), 1f);
				}
				else if (hovered)
				{
					var pill = new NyxRect(tabRect.X + 3, tabRect.Y + 3, Math.Max(0, tabRect.Width - 6), Math.Max(0, tabRect.Height - 5));
					painter.FillRoundedRect(pill, Tint(theme.TabHover, visual), theme.ControlRadius);
				}

				var textColor = active ? theme.TextPrimary : theme.TextMuted;
				painter.DrawText(tabRect, _tabs[i].Title, NyxTextAlign.Center, Tint(textColor, visual), font);
			}

			// Divider under tab strip
			painter.FillRect(new NyxRect(Bounds.X + 1, Bounds.Y + TabHeight, Math.Max(0, Bounds.Width - 2), 1), Tint(theme.Separator, visual));

			// Active page content
			var content = ContentRect;
			if (_selectedIndex >= 0 && _selectedIndex < _tabs.Count && content.Width > 0 && content.Height > 0)
			{
				var activePage = _tabs[_selectedIndex].Content;
				if (!activePage.Bounds.Equals(content))
					activePage.SetBounds(content);

				painter.PushClip(content);
				try
				{
					activePage.Paint(painter, theme);
				}
				finally
				{
					painter.PopClip();
				}
			}

			painter.DrawRoundedRect(Bounds, Tint(theme.PanelBorder, visual), r, 1);
			NyxTooltipRouting.PaintActiveTooltip(this, painter, theme);
		}
		finally
		{
			EndPaintVisual();
		}
	}
}
