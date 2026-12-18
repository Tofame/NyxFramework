namespace NyxGui;

/// <summary>
/// Circular or pill-shaped mobile action button with independent multi-touch capture,
/// optional cooldown fill overlay, and press/release/click events.
/// </summary>
public sealed class NyxTouchButton : NyxWidget, ICapturesPointer
{
	private int _activePointerId = -1;
	private bool _mousePressed;
	private bool _touchInside;

	public NyxTouchButton(string? id = null) : base(0) { Id = id; }

	public string Label { get; set; } = string.Empty;

	/// <summary>Optional secondary text (e.g. cooldown seconds or mana cost) shown at the bottom.</summary>
	public string SubLabel { get; set; } = string.Empty;

	/// <summary>Uses the theme's accent palette (primary attack/action button).</summary>
	public bool IsPrimary { get; set; }

	/// <summary>When true, renders as a full circle/pill; otherwise uses <see cref="NyxGuiTheme.ControlRadius"/>.</summary>
	public bool Circular { get; set; } = true;

	/// <summary>Cooldown remaining fraction in [0, 1] (0 = ready, 1 = full cooldown overlay).</summary>
	public float CooldownProgress { get; set; }

	public bool IsPressed => _activePointerId >= 0 || _mousePressed;

	public event EventHandler? Pressed;
	public event EventHandler? Released;
	public event EventHandler<NyxClickEventArgs>? Click;

	public override void OnTouchDown(int pointerId, int x, int y)
	{
		if (_activePointerId >= 0 || !HitTest(x, y))
			return;

		_activePointerId = pointerId;
		_touchInside = true;
		PointerPressed = true;
		Pressed?.Invoke(this, EventArgs.Empty);
		InvalidateRender();
	}

	public override void OnTouchMove(int pointerId, int x, int y)
	{
		if (pointerId != _activePointerId)
			return;
		_touchInside = HitTest(x, y);
	}

	public override void OnTouchUp(int pointerId, int x, int y)
	{
		if (pointerId != _activePointerId)
			return;

		var inside = HitTest(x, y);
		_activePointerId = -1;
		_touchInside = false;
		PointerPressed = false;
		Released?.Invoke(this, EventArgs.Empty);

		if (inside)
		{
			var args = new NyxClickEventArgs(NyxEventType.Click, this, x, y);
			Click?.Invoke(this, args);
			this.RaiseEvent(args);
		}
		InvalidateRender();
	}

	public override void OnTouchCancel(int pointerId)
	{
		if (pointerId != _activePointerId)
			return;

		_activePointerId = -1;
		_touchInside = false;
		PointerPressed = false;
		Released?.Invoke(this, EventArgs.Empty);
		InvalidateRender();
	}

	public override void OnMouseDown(int x, int y, NyxMouseButton button)
	{
		base.OnMouseDown(x, y, button);
		if (button == NyxMouseButton.Left && HitTest(x, y))
		{
			_mousePressed = true;
			Pressed?.Invoke(this, EventArgs.Empty);
		}
	}

	public override void OnMouseUp(int x, int y, NyxMouseButton button)
	{
		base.OnMouseUp(x, y, button);
		if (button == NyxMouseButton.Left && _mousePressed)
		{
			_mousePressed = false;
			Released?.Invoke(this, EventArgs.Empty);
			if (PointerInside)
			{
				var args = new NyxClickEventArgs(NyxEventType.Click, this, x, y);
				Click?.Invoke(this, args);
				this.RaiseEvent(args);
			}
		}
	}

	public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
	{
		if (!TryBeginPaintVisual(out var visual)) return;

		try
		{
			var pressed = IsPressed && (_mousePressed ? PointerInside : _touchInside);
			var r = Circular ? Math.Min(Bounds.Width, Bounds.Height) * 0.5f : theme.ControlRadius;

			painter.DrawShadow(Bounds, r, spread: 6, offsetY: 2, alpha: 90);

			NyxColor top, bot, border;
			if (IsPrimary)
			{
				top = pressed ? theme.AccentPressed : PointerInside ? theme.AccentHover : theme.Accent;
				bot = theme.AccentPressed;
				border = pressed ? theme.TextOnAccent : theme.AccentHover;
			}
			else
			{
				top = pressed ? theme.ButtonFacePressed : PointerInside ? theme.ButtonFaceHover : theme.ButtonFace;
				bot = pressed ? theme.ButtonFacePressed : theme.ButtonFaceBottom;
				border = pressed ? theme.Accent : theme.ButtonBorderHover;
			}

			painter.FillRectGradient(Bounds, Tint(top, visual), Tint(bot, visual), r);

			// Cooldown dim overlay rising from bottom
			var cd = Math.Clamp(CooldownProgress, 0f, 1f);
			if (cd > 0.001f)
			{
				var h = (int)MathF.Round(Bounds.Height * cd);
				var cdRect = new NyxRect(Bounds.X, Bounds.Bottom - h, Bounds.Width, h);
				painter.FillRoundedRect(cdRect, Tint(new NyxColor(0, 0, 0, 145), visual), Math.Min(r, h * 0.5f));
			}

			painter.DrawRoundedRect(Bounds, Tint(border, visual), r, pressed ? 2 : 1);

			if (Icon is { HasSource: true })
				PaintIcon(painter, visual);

			var font = GetPaintFont();
			var textColor = IsPrimary ? theme.TextOnAccent : theme.TextPrimary;
			if (!string.IsNullOrEmpty(Label))
			{
				var labelRect = string.IsNullOrEmpty(SubLabel)
					? Bounds
					: new NyxRect(Bounds.X, Bounds.Y + 4, Bounds.Width, Bounds.Height - 18);
				painter.DrawText(labelRect, Label, NyxTextAlign.Center, Tint(textColor, visual), font);
			}

			if (!string.IsNullOrEmpty(SubLabel))
			{
				var subRect = new NyxRect(Bounds.X, Bounds.Bottom - 18, Bounds.Width, 14);
				painter.DrawText(subRect, SubLabel, NyxTextAlign.Center, Tint(theme.TextMuted, visual), font);
			}
		}
		finally
		{
			EndPaintVisual();
		}
	}
}
