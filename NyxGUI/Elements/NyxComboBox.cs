namespace NyxGui;

public sealed class NyxComboSelectionChangedEventArgs : EventArgs
{
    public NyxComboSelectionChangedEventArgs(int index, string item) { Index = index; Item = item; }
    public int Index { get; }
    public string Item { get; }
}

/// <summary>Drop-down list of strings.</summary>
public sealed class NyxComboBox : NyxElement
{
    private readonly List<string> _items = [];
    private int _selectedIndex = -1;
    private int _hoveredRow = -1;
    private bool _open;

    public NyxComboBox(NyxRect bounds, uint internalId = 0)
        : base(internalId)
    {
    }

    public NyxComboBox(string? id = null) : base(0) { Id = id; }

    public IReadOnlyList<string> Items => _items;
    public int SelectedIndex => _selectedIndex;

    public string? SelectedItem =>
        _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null;

    public int RowHeight { get; set; } = 22;
    public int MaxVisibleRows { get; set; } = 6;

    public event EventHandler<NyxComboSelectionChangedEventArgs>? SelectionChanged;

    public void SetItems(IEnumerable<string> items)
    {
        _items.Clear();
        _items.AddRange(items);
        if (_selectedIndex >= _items.Count)
            _selectedIndex = _items.Count > 0 ? 0 : -1;
    }

    public void SelectIndex(int index)
    {
        if (_items.Count == 0)
        {
            _selectedIndex = -1;
            return;
        }

        var i = Math.Clamp(index, 0, _items.Count - 1);
        if (i == _selectedIndex)
            return;
        _selectedIndex = i;
        SelectionChanged?.Invoke(this, new NyxComboSelectionChangedEventArgs(i, _items[i]));
    }

    private NyxRect DropdownRect
    {
        get
        {
            var rows = Math.Min(_items.Count, MaxVisibleRows);
            var h = rows * RowHeight;
            return new NyxRect(Bounds.X, Bounds.Bottom, Bounds.Width, h);
        }
    }

    public override bool HitTest(int x, int y)
    {
        if (!Enabled || !Visible || Phantom)
            return false;
        if (Bounds.Contains(x, y))
            return true;
        return _open && DropdownRect.Contains(x, y);
    }

    public override void OnMouseMove(int x, int y)
    {
        base.OnMouseMove(x, y);
        if (_open && DropdownRect.Contains(x, y))
        {
            var idx = (y - DropdownRect.Y) / RowHeight;
            _hoveredRow = idx >= 0 && idx < Math.Min(_items.Count, MaxVisibleRows) ? idx : -1;
        }
        else
        {
            _hoveredRow = -1;
        }
    }

    public override void OnMouseDown(int x, int y, NyxMouseButton button)
    {
        if (!HitTest(x, y))
            return;

        PointerPressed = true;

        if (_open && DropdownRect.Contains(x, y))
        {
            var relY = y - DropdownRect.Y;
            var idx = relY / RowHeight;
            if (idx >= 0 && idx < _items.Count)
            {
                SelectIndex(idx);
                _open = false;
            }

            return;
        }

        if (Bounds.Contains(x, y))
            _open = !_open;
        else
            _open = false;
    }

    public override void OnMouseUp(int x, int y, NyxMouseButton button)
    {
        PointerPressed = false;
        if (!_open && !Bounds.Contains(x, y))
            _open = false;
    }

    public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
    {
        if (!Visible)
            return;

        var r = theme.ControlRadius;
        if (_open)
            painter.DrawRoundedRect(Bounds.Inset(-2), theme.AccentGlow, r + 2f, 2);

        var top = PointerInside || _open ? theme.ButtonFaceHover : theme.ButtonFace;
        var bot = PointerInside || _open ? theme.ButtonFaceHoverBottom : theme.ButtonFaceBottom;
        var border = _open ? theme.InputBorderFocused : PointerInside ? theme.ButtonBorderHover : theme.ButtonBorder;
        painter.FillRectGradient(Bounds, top, bot, r);
        painter.DrawRoundedRect(Bounds, border, r, 1);

        var label = SelectedItem ?? string.Empty;
        var textRect = Bounds.Inset(10, 0, 24, 0);
        var font = GetPaintFont();
        painter.MeasureText(label.Length > 0 ? label : "A", font, out _, out var th);
        var alignedText = new NyxRect(textRect.X, Bounds.Y + Math.Max(0, (Bounds.Height - th) / 2), textRect.Width, Math.Max(th, 1));
        painter.DrawText(alignedText, label, NyxTextAlign.TopLeft, theme.TextPrimary, font);

        // Clean stepped chevron
        var arrowX = Bounds.Right - 15;
        var arrowY = Bounds.Y + Bounds.Height / 2 - 2;
        painter.FillRect(new NyxRect(arrowX, arrowY, 8, 1), theme.TextMuted);
        painter.FillRect(new NyxRect(arrowX + 1, arrowY + 1, 6, 1), theme.TextMuted);
        painter.FillRect(new NyxRect(arrowX + 2, arrowY + 2, 4, 1), theme.TextMuted);
        painter.FillRect(new NyxRect(arrowX + 3, arrowY + 3, 2, 1), theme.TextMuted);

        if (!_open || _items.Count == 0)
            return;

        var drop = new NyxRect(DropdownRect.X, DropdownRect.Y + 3, DropdownRect.Width, DropdownRect.Height);
        painter.DrawShadow(drop, r, spread: 8, offsetY: 4, alpha: 110);
        painter.FillRoundedRect(drop, theme.ComboDropdown, r);
        painter.DrawRoundedRect(drop, theme.PanelBorder, r, 1);

        var visibleCount = Math.Min(_items.Count, MaxVisibleRows);
        for (var i = 0; i < visibleCount; i++)
        {
            var row = new NyxRect(drop.X + 3, drop.Y + i * RowHeight + 2, Math.Max(0, drop.Width - 6), Math.Max(1, RowHeight - 4));
            if (i == _selectedIndex)
                painter.FillRoundedRect(row, theme.Accent, theme.SmallRadius);
            else if (i == _hoveredRow)
                painter.FillRoundedRect(row, theme.ComboItemHover, theme.SmallRadius);

            var rowColor = i == _selectedIndex ? theme.TextOnAccent : theme.TextPrimary;
            var rowText = new NyxRect(row.X + 7, row.Y + Math.Max(0, (row.Height - th) / 2), Math.Max(0, row.Width - 10), Math.Max(th, 1));
            painter.DrawText(rowText, _items[i], NyxTextAlign.TopLeft, rowColor, font);
        }
    }
}
