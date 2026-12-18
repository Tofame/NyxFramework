using NyxGui;
using NyxGuiRender;
using Silk.NET.OpenGL;

namespace NyxMobile;

/// <summary>
/// Platform-agnostic Flutter-style mobile game shell with a live playable tile world behind
/// a transparent <see cref="NyxScaffold"/> HUD, DPI-scaled layout, multi-touch joystick + action
/// button, working chat input + Send button, bottom navigation bar, and snackbar feedback.
/// </summary>
public sealed class NyxMobileApp : IDisposable
{
	private readonly GL _gl;
	private readonly NyxGuiRenderer _guiRenderer;
	private readonly NyxMobileWorld _world;
	private readonly NyxGuiRootStack _roots = new();
	private readonly NyxGuiTheme _theme = new();
	private readonly NyxSafeAreaContainer _safeArea;
	private readonly NyxScaffold _scaffold;
	private readonly NyxContainer _body;
	private readonly NyxVirtualJoystick _joystick;
	private readonly NyxTouchButton _actionBtn;
	private readonly NyxTouchButton _mountBtn;
	private readonly NyxTextBox _chatInput;
	private readonly NyxButton _sendBtn;
	private readonly NyxSnackbar _snackbar;
	private readonly List<(string Text, float Remaining)> _chatLog = [];

	private int _width = 1;
	private int _height = 1;
	private float _density = 1f;
	private float _playerX = 8f;
	private float _playerY = 8f;
	private float _castFlash;
	private float _castCooldown;

	public NyxMobileApp(GL gl, INyxMobilePlatform? platform = null, string? fontPath = null, float density = 1f, string? dataRoot = null)
	{
		_gl = gl;
		_density = Math.Max(1f, density);
		_guiRenderer = new NyxGuiRenderer(gl, fontPath is not null
			? new NyxGuiFontOptions { FontFileName = fontPath, SizePt = 14f * _density }
			: null);
		_world = new NyxMobileWorld(gl, dataRoot);
		Host = new NyxMobileHost(_roots, platform);

		_snackbar = new NyxSnackbar("mobile_snackbar");
		_snackbar.Show(_world.StatusMessage, 3.0f);

		_safeArea = new NyxSafeAreaContainer("mobile_safe_area");
		_scaffold = new NyxScaffold("mobile_scaffold")
		{
			Title = _world.IsLoaded ? "NyxFramework Mobile" : _world.StatusMessage,
			TransparentBody = true,
		};

		var nav = new NyxBottomNavBar("mobile_nav");
		nav.AddItem("Play");
		nav.AddItem("Bag", "3");
		nav.AddItem("Skills");
		nav.AddItem("Settings");
		nav.SelectedIndexChanged += (_, e) => _snackbar.Show($"Tab: {e.Item.Label}");
		_scaffold.BottomBar = nav;

		_body = new NyxContainer(NyxRect.Empty) { Phantom = true };

		_chatInput = new NyxTextBox("mobile_chat")
		{
			Placeholder = "Type a message...",
		};
		_chatInput.AddHandler(NyxEventType.KeyDown, (_, args) =>
		{
			if (args is NyxKeyEventArgs { Key: NyxGuiKey.Enter })
			{
				SubmitChat();
				args.Handled = true;
			}
		});

		_sendBtn = new NyxButton("mobile_send")
		{
			Label = "Send",
			IsPrimary = true,
		};
		_sendBtn.Click += (_, _) => SubmitChat();

		_joystick = new NyxVirtualJoystick("mobile_joystick")
		{
			Deadzone = 0.16f,
		};

		_actionBtn = new NyxTouchButton("mobile_fab")
		{
			Label = "CAST",
			IsPrimary = true,
			Circular = true,
		};
		_actionBtn.Click += (_, _) =>
		{
			if (_castCooldown > 0f) return;
			_castCooldown = 1.2f;
			_castFlash = 0.45f;
			_world.TriggerCastEffect();
			_snackbar.Show(_world.IsLoaded
				? $"Cast! Tile ({_world.TileX}, {_world.TileY}, {_world.TileZ})"
				: $"Cast! Pos ({_playerX:0.0}, {_playerY:0.0})");
		};

		_mountBtn = new NyxTouchButton("mobile_mount")
		{
			Label = "MOUNT",
			Circular = true,
		};
		_mountBtn.Click += (_, _) =>
		{
			_world.ToggleMount();
			_snackbar.Show(_world.IsMounted ? "Mounted!" : "Dismounted!", 1.4f);
		};

		_body.AddChild(_chatInput);
		_body.AddChild(_sendBtn);
		_body.AddChild(_joystick);
		_body.AddChild(_mountBtn);
		_body.AddChild(_snackbar);

		_scaffold.Body = _body;
		_scaffold.FloatingActionButton = _actionBtn;
		_safeArea.AddChild(_scaffold);
		_roots.Add(_safeArea);
	}

	public NyxMobileHost Host { get; }
	public bool IsWorldLoaded => _world.IsLoaded;
	public string WorldStatus => _world.StatusMessage;

	private void SubmitChat()
	{
		var msg = _chatInput.Text.Trim();
		if (string.IsNullOrEmpty(msg))
			return;

		_chatLog.Add(($"You: {msg}", 8f));
		if (_chatLog.Count > 5)
			_chatLog.RemoveAt(0);

		_chatInput.Text = string.Empty;
		_roots.Focus.Clear();
		Host.SyncSoftKeyboard();
		_snackbar.Show($"Sent: {msg}", 1.8f);
	}

	public void Resize(int width, int height, NyxDisplayMetrics metrics)
	{
		_width = Math.Max(1, width);
		_height = Math.Max(1, height);
		_density = Math.Max(1f, metrics.ScaleFactor);

		_guiRenderer.UpdateViewport(_width, _height);
		Host.FeedDisplayMetrics(metrics);

		int Dp(float dp) => metrics.DpToPx(dp);

		_scaffold.AppBarHeight = Dp(48);
		_scaffold.BottomBarHeight = Dp(58);
		_scaffold.FabSize = Dp(68);

		_safeArea.Arrange(new NyxRect(0, 0, _width, _height));
		_scaffold.Arrange(_safeArea.Bounds);

		var body = _body.Bounds;
		var pad = Dp(12);
		var inputH = Dp(42);
		var sendW = Dp(74);
		var gap = Dp(8);
		var inputW = Math.Max(Dp(100), body.Width - pad * 2 - sendW - gap);

		_chatInput.SetBounds(new NyxRect(body.X + pad, body.Y + pad, inputW, inputH));
		_sendBtn.SetBounds(new NyxRect(body.X + pad + inputW + gap, body.Y + pad, sendW, inputH));

		var stickSize = Dp(144);
		_joystick.SetBounds(new NyxRect(body.X + pad, body.Bottom - stickSize - pad, stickSize, stickSize));

		var mountSize = Dp(54);
		_mountBtn.SetBounds(new NyxRect(body.Right - mountSize - Dp(22), _actionBtn.Bounds.Y - mountSize - Dp(14), mountSize, mountSize));

		var snackW = Math.Min(Dp(300), Math.Max(Dp(180), body.Width - pad * 2));
		var snackH = Dp(40);
		_snackbar.SetBounds(new NyxRect(body.X + (body.Width - snackW) / 2, body.Y + pad + inputH + Dp(8), snackW, snackH));
	}

	public void Render(float deltaSeconds)
	{
		var dt = Math.Clamp(deltaSeconds, 0f, 0.1f);
		_snackbar.Update(dt);

		if (_world.IsLoaded)
		{
			_world.Update(dt, _joystick.Direction);
		}
		else if (_joystick.Magnitude > 0f)
		{
			const float moveSpeed = 4.5f;
			_playerX += _joystick.AxisX * moveSpeed * dt;
			_playerY += _joystick.AxisY * moveSpeed * dt;
		}

		if (_castCooldown > 0f)
		{
			_castCooldown = Math.Max(0f, _castCooldown - dt);
			_actionBtn.CooldownProgress = _castCooldown / 1.2f;
			_actionBtn.SubLabel = _castCooldown > 0f ? $"{_castCooldown:0.0}s" : string.Empty;
		}
		else
		{
			_actionBtn.CooldownProgress = 0f;
			_actionBtn.SubLabel = string.Empty;
		}

		if (_castFlash > 0f)
			_castFlash = Math.Max(0f, _castFlash - dt);

		for (var i = _chatLog.Count - 1; i >= 0; i--)
		{
			var rem = _chatLog[i].Remaining - dt;
			if (rem <= 0f) _chatLog.RemoveAt(i);
			else _chatLog[i] = (_chatLog[i].Text, rem);
		}

		_gl.ClearColor(0.08f, 0.12f, 0.10f, 1f);
		_gl.Clear(ClearBufferMask.ColorBufferBit);

		if (_world.IsLoaded)
			_world.Render(_body.Bounds, _height, _density);

		_guiRenderer.BeginFrame();
		if (!_world.IsLoaded)
			DrawWorldPreview(_guiRenderer);
		else
			DrawChatLogOverlay(_guiRenderer);
		_roots.Paint(_guiRenderer, _theme);
		_guiRenderer.EndFrame();
	}

	private void DrawChatLogOverlay(INyxGuiPainter painter)
	{
		if (_chatLog.Count == 0)
			return;
		var view = _body.Bounds;
		var lineH = (int)(22 * _density);
		var pad = (int)(12 * _density);
		var y = _joystick.Bounds.Y - pad - _chatLog.Count * lineH;
		for (var i = 0; i < _chatLog.Count; i++)
		{
			var msgRect = new NyxRect(view.X + pad, y + i * lineH, view.Width - pad * 2, lineH);
			painter.FillRoundedRect(msgRect, new NyxColor(16, 18, 24, 175), 4f * _density);
			painter.DrawText(msgRect.Inset((int)(8 * _density), 0, (int)(8 * _density), 0), _chatLog[i].Text, NyxTextAlign.TopLeft, _theme.TextPrimary);
		}
	}

	private void DrawWorldPreview(INyxGuiPainter painter)
	{
		var view = _body.Bounds;
		if (view.Width <= 0 || view.Height <= 0)
			return;

		painter.PushClip(view);
		try
		{
			var tilePx = Math.Max(32, (int)MathF.Round(42f * _density));
			var centerX = view.X + view.Width * 0.5f;
			var centerY = view.Y + view.Height * 0.5f;

			var startTx = (int)MathF.Floor(_playerX - view.Width / (2f * tilePx)) - 1;
			var endTx = (int)MathF.Ceiling(_playerX + view.Width / (2f * tilePx)) + 1;
			var startTy = (int)MathF.Floor(_playerY - view.Height / (2f * tilePx)) - 1;
			var endTy = (int)MathF.Ceiling(_playerY + view.Height / (2f * tilePx)) + 1;

			var grassA = NyxColor.FromRgb(42, 74, 46);
			var grassB = NyxColor.FromRgb(37, 67, 41);
			var pathTile = NyxColor.FromRgb(108, 92, 68);
			var gridLine = new NyxColor(0, 0, 0, 32);

			for (var ty = startTy; ty <= endTy; ty++)
			{
				var py = (int)MathF.Round(centerY + (ty - _playerY) * tilePx);
				for (var tx = startTx; tx <= endTx; tx++)
				{
					var px = (int)MathF.Round(centerX + (tx - _playerX) * tilePx);
					var isPath = Math.Abs(tx % 9) == 0 || Math.Abs(ty % 9) == 0;
					var color = isPath ? pathTile : ((tx + ty) & 1) == 0 ? grassA : grassB;
					var r = new NyxRect(px, py, tilePx, tilePx);
					painter.FillRect(r, color);
					painter.DrawRect(r, gridLine, 1);
				}
			}

			// Expanding spell ring when CAST is tapped
			if (_castFlash > 0f)
			{
				var t = 1f - (_castFlash / 0.45f);
				var ringR = (int)(tilePx * (0.8f + t * 2.2f));
				var alpha = (byte)(220 * (1f - t));
				var ringRect = new NyxRect((int)centerX - ringR, (int)centerY - ringR, ringR * 2, ringR * 2);
				painter.DrawRoundedRect(ringRect, new NyxColor(99, 168, 255, alpha), ringR, Math.Max(2, (int)(3 * _density)));
			}

			// Player avatar at screen center
			var avatarSize = (int)(tilePx * 0.72f);
			var avatarRect = new NyxRect((int)centerX - avatarSize / 2, (int)centerY - avatarSize / 2, avatarSize, avatarSize);
			painter.DrawShadow(avatarRect, avatarSize * 0.5f, spread: (int)(6 * _density), offsetY: (int)(2 * _density), alpha: 120);
			painter.FillRectGradient(avatarRect, _theme.AccentHover, _theme.AccentPressed, avatarSize * 0.5f);
			painter.DrawRoundedRect(avatarRect, _theme.TextOnAccent, avatarSize * 0.5f, Math.Max(1, (int)(1.5f * _density)));

			// Recent chat messages above the joystick
			if (_chatLog.Count > 0)
			{
				var lineH = (int)(22 * _density);
				var pad = (int)(12 * _density);
				var y = _joystick.Bounds.Y - pad - _chatLog.Count * lineH;
				for (var i = 0; i < _chatLog.Count; i++)
				{
					var msgRect = new NyxRect(view.X + pad, y + i * lineH, view.Width - pad * 2, lineH);
					painter.FillRoundedRect(msgRect, new NyxColor(16, 18, 24, 150), 4f * _density);
					painter.DrawText(msgRect.Inset((int)(8 * _density), 0, (int)(8 * _density), 0), _chatLog[i].Text, NyxTextAlign.TopLeft, _theme.TextPrimary);
				}
			}
		}
		finally
		{
			painter.PopClip();
		}
	}

	public void Dispose()
	{
		_world.Dispose();
		_guiRenderer.Dispose();
	}
}
