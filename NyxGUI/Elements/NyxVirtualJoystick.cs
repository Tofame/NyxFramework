namespace NyxGui;

public sealed class NyxJoystickEventArgs : EventArgs
{
	public NyxJoystickEventArgs(float axisX, float axisY, float magnitude, NyxDirection8 direction)
	{
		AxisX = axisX;
		AxisY = axisY;
		Magnitude = magnitude;
		Direction = direction;
	}

	/// <summary>Normalized horizontal axis in [-1, 1] (right is positive).</summary>
	public float AxisX { get; }

	/// <summary>Normalized vertical axis in [-1, 1] (down is positive).</summary>
	public float AxisY { get; }

	/// <summary>Normalized deflection magnitude in [0, 1].</summary>
	public float Magnitude { get; }

	/// <summary>Quantized 8-way (or 4-way) direction, or <see cref="NyxDirection8.None"/> inside deadzone.</summary>
	public NyxDirection8 Direction { get; }
}

/// <summary>
/// Mobile-ready virtual thumbstick supporting multi-touch and desktop mouse testing.
/// Supports fixed or floating origin, configurable deadzone, analog (AxisX/AxisY), and 4/8-way directional output.
/// </summary>
public sealed class NyxVirtualJoystick : NyxWidget, ICapturesPointer
{
	private int _activePointerId = -1;
	private bool _mouseActive;
	private float _originX;
	private float _originY;
	private float _knobOffsetX;
	private float _knobOffsetY;

	public NyxVirtualJoystick(string? id = null) : base(0) { Id = id; }

	/// <summary>When true, the stick re-centers to the initial touch point within <see cref="NyxElement.Bounds"/>.</summary>
	public bool Floating { get; set; }

	/// <summary>Normalized inner deadzone radius in [0, 0.9]. Default: 0.15.</summary>
	public float Deadzone { get; set; } = 0.15f;

	/// <summary>When true, <see cref="Direction"/> snaps to 4 cardinal directions instead of 8.</summary>
	public bool FourWayOnly { get; set; }

	/// <summary>Normalized horizontal axis in [-1, 1].</summary>
	public float AxisX { get; private set; }

	/// <summary>Normalized vertical axis in [-1, 1].</summary>
	public float AxisY { get; private set; }

	/// <summary>Normalized deflection magnitude in [0, 1].</summary>
	public float Magnitude { get; private set; }

	/// <summary>Current quantized direction.</summary>
	public NyxDirection8 Direction { get; private set; }

	/// <summary>True while a finger or mouse button is actively holding the stick.</summary>
	public bool IsActive => _activePointerId >= 0 || _mouseActive;

	public event EventHandler<NyxJoystickEventArgs>? AxisChanged;

	private float BaseRadius => Math.Max(16f, Math.Min(Bounds.Width, Bounds.Height) * 0.42f);

	public override void OnTouchDown(int pointerId, int x, int y)
	{
		if (_activePointerId >= 0 || !HitTest(x, y))
			return;

		_activePointerId = pointerId;
		PointerPressed = true;
		BeginStick(x, y);
	}

	public override void OnTouchMove(int pointerId, int x, int y)
	{
		if (pointerId != _activePointerId)
			return;
		UpdateStick(x, y);
	}

	public override void OnTouchUp(int pointerId, int x, int y)
	{
		if (pointerId != _activePointerId)
			return;
		EndStick();
	}

	public override void OnTouchCancel(int pointerId)
	{
		if (pointerId != _activePointerId)
			return;
		EndStick();
	}

	public override void OnMouseDown(int x, int y, NyxMouseButton button)
	{
		base.OnMouseDown(x, y, button);
		if (button != NyxMouseButton.Left || _activePointerId >= 0 || !HitTest(x, y))
			return;

		_mouseActive = true;
		BeginStick(x, y);
	}

	public override void OnMouseMove(int x, int y)
	{
		base.OnMouseMove(x, y);
		if (_mouseActive)
			UpdateStick(x, y);
	}

	public override void OnMouseUp(int x, int y, NyxMouseButton button)
	{
		base.OnMouseUp(x, y, button);
		if (button == NyxMouseButton.Left && _mouseActive)
			EndStick();
	}

	private void BeginStick(int x, int y)
	{
		if (Floating)
		{
			var r = BaseRadius;
			_originX = Math.Clamp(x, Bounds.X + r, Bounds.Right - r);
			_originY = Math.Clamp(y, Bounds.Y + r, Bounds.Bottom - r);
		}
		else
		{
			_originX = Bounds.X + Bounds.Width * 0.5f;
			_originY = Bounds.Y + Bounds.Height * 0.5f;
		}

		UpdateStick(x, y);
	}

	private void UpdateStick(int x, int y)
	{
		var maxR = BaseRadius;
		var dx = x - _originX;
		var dy = y - _originY;
		var dist = MathF.Sqrt(dx * dx + dy * dy);

		if (dist > maxR && dist > 0.0001f)
		{
			var scale = maxR / dist;
			dx *= scale;
			dy *= scale;
			dist = maxR;
		}

		_knobOffsetX = dx;
		_knobOffsetY = dy;

		var normMag = maxR > 0.0001f ? Math.Clamp(dist / maxR, 0f, 1f) : 0f;
		var dz = Math.Clamp(Deadzone, 0f, 0.9f);

		float ax, ay, mag;
		NyxDirection8 dir;
		if (normMag <= dz)
		{
			ax = 0f;
			ay = 0f;
			mag = 0f;
			dir = NyxDirection8.None;
		}
		else
		{
			var rescaled = (normMag - dz) / (1f - dz);
			var inv = dist > 0.0001f ? 1f / dist : 0f;
			ax = dx * inv * rescaled;
			ay = dy * inv * rescaled;
			mag = rescaled;
			dir = QuantizeDirection(ax, ay, FourWayOnly);
		}

		SetAxis(ax, ay, mag, dir);
	}

	private void EndStick()
	{
		_activePointerId = -1;
		_mouseActive = false;
		PointerPressed = false;
		_knobOffsetX = 0f;
		_knobOffsetY = 0f;
		SetAxis(0f, 0f, 0f, NyxDirection8.None);
	}

	private void SetAxis(float ax, float ay, float mag, NyxDirection8 dir)
	{
		if (Math.Abs(ax - AxisX) < 0.001f &&
			Math.Abs(ay - AxisY) < 0.001f &&
			dir == Direction)
		{
			InvalidateRender();
			return;
		}

		AxisX = ax;
		AxisY = ay;
		Magnitude = mag;
		Direction = dir;
		AxisChanged?.Invoke(this, new NyxJoystickEventArgs(ax, ay, mag, dir));
		InvalidateRender();
	}

	private static NyxDirection8 QuantizeDirection(float ax, float ay, bool fourWay)
	{
		// Angle in degrees: 0 = East, 90 = South, -90 = North, ±180 = West
		var deg = MathF.Atan2(ay, ax) * (180f / MathF.PI);
		if (deg < 0f) deg += 360f;

		if (fourWay)
		{
			var sector = ((int)MathF.Floor((deg + 45f) / 90f)) % 4;
			return sector switch
			{
				0 => NyxDirection8.East,
				1 => NyxDirection8.South,
				2 => NyxDirection8.West,
				_ => NyxDirection8.North,
			};
		}

		var oct = ((int)MathF.Floor((deg + 22.5f) / 45f)) % 8;
		return oct switch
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

	public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
	{
		if (!TryBeginPaintVisual(out var visual)) return;

		try
		{
			var cx = IsActive ? _originX : Bounds.X + Bounds.Width * 0.5f;
			var cy = IsActive ? _originY : Bounds.Y + Bounds.Height * 0.5f;
			var r = (int)MathF.Round(BaseRadius);
			var baseRect = new NyxRect((int)MathF.Round(cx) - r, (int)MathF.Round(cy) - r, r * 2, r * 2);

			// Translucent outer ring
			var baseBg = new NyxColor(theme.PanelBackground.R, theme.PanelBackground.G, theme.PanelBackground.B, IsActive ? (byte)155 : (byte)110);
			var baseBorder = IsActive ? theme.Accent : theme.PanelBorder;
			painter.FillRoundedRect(baseRect, Tint(baseBg, visual), r);
			painter.DrawRoundedRect(baseRect, Tint(baseBorder, visual), r, IsActive ? 2 : 1);

			// Inner subtle guide ring
			var innerR = Math.Max(6, r / 2);
			var innerRect = new NyxRect((int)MathF.Round(cx) - innerR, (int)MathF.Round(cy) - innerR, innerR * 2, innerR * 2);
			painter.DrawRoundedRect(innerRect, Tint(new NyxColor(255, 255, 255, 24), visual), innerR, 1);

			// Thumb knob
			var knobR = Math.Max(12, (int)MathF.Round(r * 0.42f));
			var kx = (int)MathF.Round(cx + _knobOffsetX) - knobR;
			var ky = (int)MathF.Round(cy + _knobOffsetY) - knobR;
			var knobRect = new NyxRect(kx, ky, knobR * 2, knobR * 2);

			painter.DrawShadow(knobRect, knobR, spread: 6, offsetY: 2, alpha: 95);
			var knobTop = IsActive ? theme.AccentHover : theme.ButtonFaceHover;
			var knobBot = IsActive ? theme.AccentPressed : theme.ButtonFaceBottom;
			painter.FillRectGradient(knobRect, Tint(knobTop, visual), Tint(knobBot, visual), knobR);
			painter.DrawRoundedRect(knobRect, Tint(IsActive ? theme.TextOnAccent : theme.ButtonBorderHover, visual), knobR, 1);
		}
		finally
		{
			EndPaintVisual();
		}
	}
}
