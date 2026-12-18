namespace NyxGui;

public sealed class NyxToggleChangedEventArgs : EventArgs
{
	public NyxToggleChangedEventArgs(bool isOn) => IsOn = isOn;
	public bool IsOn { get; }
}

/// <summary>Modern pill toggle switch with circular knob and optional label.</summary>
public sealed class NyxToggleSwitch : NyxWidget, ICapturesPointer
{
	public NyxToggleSwitch(string? id = null) : base(0) { Id = id; }

	public string Label { get; set; } = string.Empty;

	public bool IsToggled
	{
		get => IsOn;
		set
		{
			if (IsOn == value) return;
			IsOn = value;
			Toggled?.Invoke(this, new NyxToggleChangedEventArgs(IsOn));
			InvalidateRender();
		}
	}

	public event EventHandler<NyxToggleChangedEventArgs>? Toggled;

	private NyxRect TrackRect
	{
		get
		{
			var h = Math.Clamp(Bounds.Height - 4, 16, 24);
			var w = Math.Min(Bounds.Width, h * 2 - 4);
			return new NyxRect(Bounds.X + 2, Bounds.Y + (Bounds.Height - h) / 2, w, h);
		}
	}

	public override void OnMouseUp(int x, int y, NyxMouseButton button)
	{
		base.OnMouseUp(x, y, button);
		if (button == NyxMouseButton.Left && PointerInside)
			IsToggled = !IsToggled;
	}

	public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
	{
		if (!TryBeginPaintVisual(out var visual)) return;

		try
		{
			var track = TrackRect;
			var radius = track.Height * 0.5f;

			var trackColor = IsOn
				? (PointerPressed ? theme.AccentPressed : PointerInside ? theme.AccentHover : theme.Accent)
				: (PointerPressed ? theme.ButtonFacePressed : PointerInside ? theme.ButtonFaceHover : theme.SliderTrack);
			painter.FillRoundedRect(track, Tint(trackColor, visual), radius);

			if (!IsOn)
				painter.DrawRoundedRect(track, Tint(PointerInside ? theme.ButtonBorderHover : theme.InputBorder, visual), radius, 1);

			var pad = 3;
			var knobSize = Math.Max(8, track.Height - pad * 2);
			var knobX = IsOn ? track.Right - pad - knobSize : track.X + pad;
			var knobRect = new NyxRect(knobX, track.Y + pad, knobSize, knobSize);
			var knobR = knobSize * 0.5f;
			painter.DrawShadow(knobRect, knobR, spread: 3, offsetY: 1, alpha: 70);
			painter.FillRoundedRect(knobRect, Tint(theme.SliderThumb, visual), knobR);

			if (!string.IsNullOrEmpty(Label))
			{
				var font = GetPaintFont();
				painter.MeasureText(Label, font, out _, out var th);
				var labelX = track.Right + 8;
				var labelRect = new NyxRect(labelX, Bounds.Y + Math.Max(0, (Bounds.Height - th) / 2), Math.Max(0, Bounds.Right - labelX), Math.Max(th, 1));
				painter.DrawText(labelRect, Label, NyxTextAlign.TopLeft, Tint(theme.TextPrimary, visual), font);
			}
		}
		finally
		{
			EndPaintVisual();
		}
	}
}
