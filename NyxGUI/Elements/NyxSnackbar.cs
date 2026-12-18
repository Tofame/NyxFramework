namespace NyxGui;

/// <summary>
/// Flutter-style floating snackbar/toast notification with optional action button and auto-dismiss timer.
/// Call <see cref="Update(float)"/> each frame with elapsed seconds.
/// </summary>
public sealed class NyxSnackbar : NyxWidget, ICapturesPointer
{
	private string _message = string.Empty;
	private string? _actionLabel;
	private Action? _onAction;
	private float _remainingSeconds;

	public NyxSnackbar(string? id = null) : base(0)
	{
		Id = id;
		Visible = false;
	}

	public bool IsShowing => Visible && _remainingSeconds > 0f;

	public void Show(string message, float durationSeconds = 2.5f, string? actionLabel = null, Action? onAction = null)
	{
		_message = message ?? string.Empty;
		_actionLabel = actionLabel;
		_onAction = onAction;
		_remainingSeconds = Math.Max(0.2f, durationSeconds);
		Visible = true;
		InvalidateRender();
	}

	public void Dismiss()
	{
		_remainingSeconds = 0f;
		Visible = false;
		_onAction = null;
		InvalidateRender();
	}

	public void Update(float deltaSeconds)
	{
		if (!Visible)
			return;
		_remainingSeconds -= Math.Max(0f, deltaSeconds);
		if (_remainingSeconds <= 0f)
			Dismiss();
	}

	private NyxRect ActionRect =>
		string.IsNullOrEmpty(_actionLabel)
			? NyxRect.Empty
			: new NyxRect(Bounds.Right - 78, Bounds.Y + 5, 70, Math.Max(1, Bounds.Height - 10));

	public override void OnMouseUp(int x, int y, NyxMouseButton button)
	{
		base.OnMouseUp(x, y, button);
		if (button == NyxMouseButton.Left && !string.IsNullOrEmpty(_actionLabel) && ActionRect.Contains(x, y))
		{
			var cb = _onAction;
			Dismiss();
			cb?.Invoke();
		}
	}

	public override void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
	{
		if (!Visible || !TryBeginPaintVisual(out var visual))
			return;

		try
		{
			var r = theme.ControlRadius;
			painter.DrawShadow(Bounds, r, spread: 10, offsetY: 4, alpha: 120);
			painter.FillRoundedRect(Bounds, Tint(theme.PanelBackgroundElevated, visual), r);
			painter.DrawRoundedRect(Bounds, Tint(theme.PanelBorder, visual), r, 1);

			var font = GetPaintFont();
			var actionW = string.IsNullOrEmpty(_actionLabel) ? 0 : 82;
			var msgRect = new NyxRect(Bounds.X + 14, Bounds.Y, Math.Max(0, Bounds.Width - 28 - actionW), Bounds.Height);
			painter.MeasureText(_message.Length > 0 ? _message : "A", font, out _, out var th);
			var alignedMsg = new NyxRect(msgRect.X, Bounds.Y + Math.Max(0, (Bounds.Height - th) / 2), msgRect.Width, Math.Max(th, 1));
			painter.DrawText(alignedMsg, _message, NyxTextAlign.TopLeft, Tint(theme.TextPrimary, visual), font);

			if (!string.IsNullOrEmpty(_actionLabel))
			{
				var ar = ActionRect;
				painter.FillRoundedRect(ar, Tint(theme.AccentGlow, visual), theme.SmallRadius);
				painter.DrawText(ar, _actionLabel, NyxTextAlign.Center, Tint(theme.AccentHover, visual), font);
			}
		}
		finally
		{
			EndPaintVisual();
		}
	}
}
