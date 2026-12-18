namespace NyxGui;

public sealed class NyxDPadEventArgs : EventArgs
{
	public NyxDPadEventArgs(NyxDirection8 direction) => Direction = direction;
	public NyxDirection8 Direction { get; }
}

/// <summary>
/// Mobile 4-way or 8-way directional pad (ideal for grid/tile RPG movement).
/// Supports multi-touch thumb sliding and desktop mouse testing.
/// </summary>
public sealed class NyxDPad : NyxWidget, ICapturesPointer
{
	private int _activePointerId = -1;
	private bool _mouseActive;

	public NyxDPad(string? id = null) : base(0) { Id = id; }

	/// <summary>When true, allows diagonal directions (NorthEast, SouthEast, etc.). Default: true.</summary>
	public bool AllowDiagonals { get; set; } = true;

	public NyxDirection8 Direction { get; private set; }

	public bool IsActive => _activePointerId >= 0 || _mouseActive;

	public event EventHandler<NyxDPadEventArgs>? DirectionChanged;

	public override void OnTouchDown(int pointerId, int x, int y)
	{
		if (_activePointerId >= 0 || !HitTest(x, y))
			return;
		_activePointerId = pointerId;
		PointerPressed = true;
		UpdateDirection(x, y);
	}

	public override void OnTouchMove(int pointerId, int x, int y)
	{
		if (pointerId != _activePointerId)
			return;
		UpdateDirection(x, y);
	}

	public override void OnTouchUp(int pointerId, int x, int y)
	{
		if (pointerId != _activePointerId)
			return;
		EndPad();
	}

	public override void OnTouchCancel(int pointerId)
	{
		if (pointerId != _activePointerId)
			return;
		EndPad();
	}

	public override void OnMouseDown(int x, int y, NyxMouseButton button)
	{
		base.OnMouseDown(x, y, button);
		if (button != NyxMouseButton.Left || _activePointerId >= 0 || !HitTest(x, y))
			return;
		_mouseActive = true;
		UpdateDirection(x, y);
	}

	public override void OnMouseMove(int x, int y)
	{
		base.OnMouseMove(x, y);
		if (_mouseActive)
			UpdateDirection(x, y);
	}

	public override void OnMouseUp(int x, int y, NyxMouseButton button)
	{
		base.OnMouseUp(x, y, button);
		if (button == NyxMouseButton.Left && _mouseActive)
			EndPad();
	}

	private void UpdateDirection(int x, int y)
	{
		var cx = Bounds.X + Bounds.Width * 0.5f;
		var cy = Bounds.Y + Bounds.Height * 0.5f;
		var dx = x - cx;
		var dy = y - cy;
		var dead = Math.Min(Bounds.Width, Bounds.Height) * 0.14f;

		NyxDirection8 next;
		if (dx * dx + dy * dy < dead * dead)
		{
			next = NyxDirection8.None;
		}
		else
		{
			var deg = MathF.Atan2(dy, dx) * (180f / MathF.PI);
			if (deg < 0f) deg += 360f;
			if (!AllowDiagonals)
			{
				var s = ((int)MathF.Floor((deg + 45f) / 90f)) % 4;
				next = s switch
				{
					0 => NyxDirection8.East,
					1 => NyxDirection8.South,
					2 => NyxDirection8.West,
					_ => NyxDirection8.North,
				};
			}
			else
			{
				var o = ((int)MathF.Floor((deg + 22.5f) / 45f)) % 8;
				next = o switch
				{
					0 => NyxDirection8.East,
					1 => NyxDirection8.SouthEast,
					2 => NyxDirection8.South,
					3 => NyxDirection8.SouthWest,
					4 => NyxDirection8.West,
					5 => NyxDirection8.NorthWest,
					6 => NyxDirection8.North,
					_ => NyxDirection8.NorthEast,
				};
			}
		}

		SetDirection(next);
	}

	private void EndPad()
	{
		_activePointerId = -1;
		_mouseActive = false;
		PointerPressed = false;
		SetDirection(NyxDirection8.None);
	}

	private void SetDirection(NyxDirection8 next)
	{
		if (next == Direction)
			return;
		Direction = next;
		DirectionChanged?.Invoke(this, new NyxDPadEventArgs(next));
		InvalidateRender();
	}

	public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
	{
		if (!TryBeginPaintVisual(out var visual)) return;

		try
		{
			var arm = Math.Max(20, Math.Min(Bounds.Width, Bounds.Height) / 3);
			var cx = Bounds.X + (Bounds.Width - arm) / 2;
			var cy = Bounds.Y + (Bounds.Height - arm) / 2;
			var r = (int)MathF.Round(theme.ControlRadius);

			var upRect = new NyxRect(cx, Bounds.Y, arm, cy - Bounds.Y + r);
			var downRect = new NyxRect(cx, cy + arm - r, arm, Bounds.Bottom - (cy + arm - r));
			var leftRect = new NyxRect(Bounds.X, cy, cx - Bounds.X + r, arm);
			var rightRect = new NyxRect(cx + arm - r, cy, Bounds.Right - (cx + arm - r), arm);
			var centerRect = new NyxRect(cx, cy, arm, arm);

			var idle = new NyxColor(theme.ButtonFace.R, theme.ButtonFace.G, theme.ButtonFace.B, 175);
			var active = theme.Accent;

			var nOn = Direction is NyxDirection8.North or NyxDirection8.NorthEast or NyxDirection8.NorthWest;
			var sOn = Direction is NyxDirection8.South or NyxDirection8.SouthEast or NyxDirection8.SouthWest;
			var wOn = Direction is NyxDirection8.West or NyxDirection8.NorthWest or NyxDirection8.SouthWest;
			var eOn = Direction is NyxDirection8.East or NyxDirection8.NorthEast or NyxDirection8.SouthEast;

			painter.FillRoundedRect(upRect, Tint(nOn ? active : idle, visual), r);
			painter.FillRoundedRect(downRect, Tint(sOn ? active : idle, visual), r);
			painter.FillRoundedRect(leftRect, Tint(wOn ? active : idle, visual), r);
			painter.FillRoundedRect(rightRect, Tint(eOn ? active : idle, visual), r);
			painter.FillRect(centerRect, Tint(idle, visual));

			painter.DrawRoundedRect(upRect, Tint(theme.ButtonBorder, visual), r, 1);
			painter.DrawRoundedRect(downRect, Tint(theme.ButtonBorder, visual), r, 1);
			painter.DrawRoundedRect(leftRect, Tint(theme.ButtonBorder, visual), r, 1);
			painter.DrawRoundedRect(rightRect, Tint(theme.ButtonBorder, visual), r, 1);

			var font = GetPaintFont();
			painter.DrawText(upRect, "^", NyxTextAlign.Center, Tint(nOn ? theme.TextOnAccent : theme.TextMuted, visual), font);
			painter.DrawText(downRect, "v", NyxTextAlign.Center, Tint(sOn ? theme.TextOnAccent : theme.TextMuted, visual), font);
			painter.DrawText(leftRect, "<", NyxTextAlign.Center, Tint(wOn ? theme.TextOnAccent : theme.TextMuted, visual), font);
			painter.DrawText(rightRect, ">", NyxTextAlign.Center, Tint(eOn ? theme.TextOnAccent : theme.TextMuted, visual), font);
		}
		finally
		{
			EndPaintVisual();
		}
	}
}
