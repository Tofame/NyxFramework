namespace NyxGui;

public sealed class NyxNavItem(string label, string? badge = null)
{
	public string Label { get; set; } = label;
	public string? Badge { get; set; } = badge;
}

public sealed class NyxNavSelectionChangedEventArgs(int index, NyxNavItem item) : EventArgs
{
	public int Index { get; } = index;
	public NyxNavItem Item { get; } = item;
}

/// <summary>
/// Flutter / Material 3 style bottom navigation bar with active pill indicator,
/// optional badge tags, and touch + mouse selection.
/// </summary>
public sealed class NyxBottomNavBar : NyxWidget, ICapturesPointer
{
	private readonly List<NyxNavItem> _items = [];
	private int _selectedIndex;
	private int _hoveredIndex = -1;

	public NyxBottomNavBar(string? id = null) : base(0) { Id = id; }

	public IReadOnlyList<NyxNavItem> Items => _items;

	public int SelectedIndex
	{
		get => _selectedIndex;
		set => Select(value);
	}

	public event EventHandler<NyxNavSelectionChangedEventArgs>? SelectedIndexChanged;

	public void AddItem(string label, string? badge = null)
	{
		_items.Add(new NyxNavItem(label, badge));
		InvalidateRender();
	}

	public void SetItems(IEnumerable<NyxNavItem> items)
	{
		_items.Clear();
		_items.AddRange(items);
		_selectedIndex = _items.Count > 0 ? Math.Clamp(_selectedIndex, 0, _items.Count - 1) : -1;
		InvalidateRender();
	}

	public void Select(int index)
	{
		if (_items.Count == 0)
		{
			_selectedIndex = -1;
			return;
		}
		var clamped = Math.Clamp(index, 0, _items.Count - 1);
		if (clamped == _selectedIndex)
			return;
		_selectedIndex = clamped;
		SelectedIndexChanged?.Invoke(this, new NyxNavSelectionChangedEventArgs(clamped, _items[clamped]));
		InvalidateRender();
	}

	private int HitItem(int x, int y)
	{
		if (_items.Count == 0 || !Bounds.Contains(x, y))
			return -1;
		var slotW = Math.Max(1, Bounds.Width / _items.Count);
		return Math.Clamp((x - Bounds.X) / slotW, 0, _items.Count - 1);
	}

	public override void OnMouseMove(int x, int y)
	{
		base.OnMouseMove(x, y);
		_hoveredIndex = HitItem(x, y);
	}

	public override void OnMouseDown(int x, int y, NyxMouseButton button)
	{
		base.OnMouseDown(x, y, button);
		if (button == NyxMouseButton.Left)
		{
			var idx = HitItem(x, y);
			if (idx >= 0) Select(idx);
		}
	}

	public override void OnTouchDown(int pointerId, int x, int y)
	{
		var idx = HitItem(x, y);
		if (idx >= 0) Select(idx);
	}

	public override void OnTouchUp(int pointerId, int x, int y) { }

	public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
	{
		if (!TryBeginPaintVisual(out var visual)) return;

		try
		{
			painter.FillRect(Bounds, Tint(theme.PanelHeader, visual));
			painter.FillRect(new NyxRect(Bounds.X, Bounds.Y, Bounds.Width, 1), Tint(theme.PanelBorder, visual));

			if (_items.Count == 0)
				return;

			var slotW = Bounds.Width / _items.Count;
			var font = GetPaintFont();
			for (var i = 0; i < _items.Count; i++)
			{
				var x = Bounds.X + i * slotW;
				var w = i == _items.Count - 1 ? Bounds.Right - x : slotW;
				var itemRect = new NyxRect(x, Bounds.Y + 2, w, Math.Max(1, Bounds.Height - 2));
				var active = i == _selectedIndex;
				var hovered = i == _hoveredIndex;

				var pillW = Math.Min(w - 12, 88);
				var pillH = Math.Min(itemRect.Height - 10, 32);
				var pillRect = new NyxRect(x + (w - pillW) / 2, itemRect.Y + (itemRect.Height - pillH) / 2, Math.Max(16, pillW), Math.Max(16, pillH));

				if (active)
					painter.FillRoundedRect(pillRect, Tint(theme.AccentGlow, visual), pillRect.Height * 0.5f);
				else if (hovered)
					painter.FillRoundedRect(pillRect, Tint(theme.TabHover, visual), pillRect.Height * 0.5f);

				var color = active ? theme.TextPrimary : theme.TextMuted;
				painter.DrawText(itemRect, _items[i].Label, NyxTextAlign.Center, Tint(color, visual), font);

				if (active)
				{
					var barW = Math.Max(16, pillRect.Width - 20);
					painter.FillRoundedRect(new NyxRect(x + (w - barW) / 2, Bounds.Bottom - 3, barW, 2), Tint(theme.Accent, visual), 1f);
				}

				if (!string.IsNullOrEmpty(_items[i].Badge))
				{
					var bText = _items[i].Badge!;
					painter.MeasureText(bText, font, out var bw, out _);
					var badgeW = Math.Max(16, bw + 8);
					var badgeRect = new NyxRect(pillRect.Right - badgeW / 2, pillRect.Y - 2, badgeW, 15);
					painter.FillRoundedRect(badgeRect, Tint(theme.Danger, visual), 7.5f);
					painter.DrawText(badgeRect, bText, NyxTextAlign.Center, Tint(theme.TextOnAccent, visual), font);
				}
			}
		}
		finally
		{
			EndPaintVisual();
		}
	}
}
