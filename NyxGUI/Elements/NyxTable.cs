namespace NyxGui;

/// <summary>Read-only grid of strings with optional header row.</summary>
public sealed class NyxTable : NyxWidget
{
    public NyxTable(string? id = null) : base(0) { Id = id; }

    private readonly List<string[]> _rows = [];
    private int[] _columnWidths = [];

    public bool ShowHeader { get; set; } = true;
    public int RowHeight { get; set; } = 22;
    public int HeaderHeight { get; set; } = 24;
    public IReadOnlyList<string[]> Rows => _rows;

    public void SetColumnWidths(params int[] widths) => _columnWidths = widths;

    public void SetRows(IEnumerable<string[]> rows)
    {
        _rows.Clear();
        _rows.AddRange(rows);
        InvalidateRender();
    }

    public void SetHeader(params string[] cells)
    {
        if (_rows.Count == 0) _rows.Add(cells);
        else _rows[0] = cells;
        InvalidateRender();
    }

    public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
    {
        if (!Visible) return;

        var r = theme.ControlRadius;
        painter.FillRoundedRect(Bounds, theme.PanelBackground, r);

        if (_rows.Count == 0)
        {
            painter.DrawRoundedRect(Bounds, theme.PanelBorder, r, 1);
            return;
        }

        var colCount = 0;
        for (var i = 0; i < _rows.Count; i++)
            if (_rows[i].Length > colCount) colCount = _rows[i].Length;

        if (_columnWidths.Length != colCount)
        {
            var w = colCount > 0 ? Bounds.Width / colCount : Bounds.Width;
            _columnWidths = new int[colCount];
            Array.Fill(_columnWidths, w);
        }

        var y = Bounds.Y;
        var rowIndex = 0;
        var font = GetPaintFont();
        foreach (var row in _rows)
        {
            var isHeader = ShowHeader && rowIndex == 0;
            var h = isHeader ? HeaderHeight : RowHeight;
            var rowRect = new NyxRect(Bounds.X + 1, y, Math.Max(0, Bounds.Width - 2), h);
            var bg = isHeader ? theme.TableHeader : rowIndex % 2 == 0 ? theme.PanelBackground : theme.TableRowAlt;
            if (isHeader)
                painter.FillRoundedRect(rowRect, bg, r);
            else
                painter.FillRect(rowRect, bg);

            var textColor = isHeader ? theme.TextMuted : theme.TextPrimary;
            var x = Bounds.X;
            for (var c = 0; c < colCount; c++)
            {
                var cw = c < _columnWidths.Length ? _columnWidths[c] : 0;
                var cell = new NyxRect(x, y, cw, h);
                var text = c < row.Length ? row[c] : string.Empty;
                painter.DrawText(cell.Inset(8, 0, 8, 0), text, NyxTextAlign.Center, textColor, font);
                x += cw;
            }

            painter.FillRect(new NyxRect(Bounds.X + 1, y + h - 1, Math.Max(0, Bounds.Width - 2), 1), isHeader ? theme.PanelBorder : theme.TableGrid);
            y += h;
            rowIndex++;
            if (y >= Bounds.Bottom) break;
        }

        painter.DrawRoundedRect(Bounds, theme.PanelBorder, r, 1);
    }
}
