using NyxGui;
using Silk.NET.Input;

namespace Sandbox.UI;

/// <summary>
/// Desktop-runnable mobile HUD preview overlay. Toggle with <c>F9</c> to test
/// <see cref="NyxSafeAreaContainer"/>, <see cref="NyxVirtualJoystick"/>, <see cref="NyxDPad"/>,
/// <see cref="NyxTouchButton"/>, <see cref="NyxToggleSwitch"/>, and <see cref="NyxBadge"/> live on PC.
/// </summary>
internal sealed class SandboxMobilePreview
{
	private readonly NyxSafeAreaContainer _root;
	private readonly NyxBadge _banner;
	private readonly NyxToggleSwitch _dpadToggle;
	private readonly NyxVirtualJoystick _joystick;
	private readonly NyxDPad _dpad;
	private readonly NyxTouchButton _primaryBtn;
	private readonly NyxTouchButton _skill1Btn;
	private readonly NyxTouchButton _skill2Btn;
	private readonly NyxBottomNavBar _bottomNav;
	private readonly NyxSnackbar _snackbar;

	private float _primaryCd;
	private float _skill1Cd;
	private float _skill2Cd;
	private bool _toggleWasDown;
	private bool _visible;
	private Player? _player;

	public SandboxMobilePreview(NyxGuiRootStack roots, int width, int height)
	{
		_root = new NyxSafeAreaContainer("mobile_preview_root")
		{
			Visible = false,
		};

		_snackbar = new NyxSnackbar("mobile_snackbar");

		_banner = new NyxBadge("mobile_preview_badge")
		{
			Text = "MOBILE PREVIEW (F9)",
			Variant = NyxBadgeVariant.Accent,
		};

		_dpadToggle = new NyxToggleSwitch("mobile_dpad_toggle")
		{
			Label = "D-Pad",
		};

		_joystick = new NyxVirtualJoystick("mobile_joystick")
		{
			Deadzone = 0.18f,
		};

		_dpad = new NyxDPad("mobile_dpad")
		{
			Visible = false,
			AllowDiagonals = true,
		};

		_dpadToggle.Toggled += (_, e) =>
		{
			_joystick.Visible = !e.IsOn;
			_dpad.Visible = e.IsOn;
		};

		_primaryBtn = new NyxTouchButton("mobile_primary_btn")
		{
			Label = "MOUNT",
			IsPrimary = true,
			Circular = true,
		};
		_primaryBtn.Click += (_, _) =>
		{
			if (_primaryCd > 0f) return;
			_player?.ToggleMount();
			_primaryCd = 1.5f;
		};

		_skill1Btn = new NyxTouchButton("mobile_skill1_btn")
		{
			Label = "S1",
			Circular = true,
		};
		_skill1Btn.Click += (_, _) =>
		{
			if (_skill1Cd <= 0f)
			{
				_skill1Cd = 3.0f;
				_snackbar.Show("Skill S1 cast!", 1.8f);
			}
		};

		_skill2Btn = new NyxTouchButton("mobile_skill2_btn")
		{
			Label = "S2",
			Circular = true,
		};
		_skill2Btn.Click += (_, _) =>
		{
			if (_skill2Cd <= 0f)
			{
				_skill2Cd = 5.0f;
				_snackbar.Show("Skill S2 cast!", 1.8f);
			}
		};

		_bottomNav = new NyxBottomNavBar("mobile_bottom_nav");
		_bottomNav.AddItem("Play");
		_bottomNav.AddItem("Bag", "3");
		_bottomNav.AddItem("Skills");
		_bottomNav.AddItem("Map");
		_bottomNav.SelectedIndexChanged += (_, e) => _snackbar.Show($"Mobile tab: {e.Item.Label}", 1.6f);

		_root.AddChild(_banner);
		_root.AddChild(_dpadToggle);
		_root.AddChild(_joystick);
		_root.AddChild(_dpad);
		_root.AddChild(_primaryBtn);
		_root.AddChild(_skill1Btn);
		_root.AddChild(_skill2Btn);
		_root.AddChild(_bottomNav);
		_root.AddChild(_snackbar);

		roots.Add(_root, () => _visible);
		UpdateViewport(width, height);
	}

	public bool Visible
	{
		get => _visible;
		set
		{
			_visible = value;
			_root.Visible = value;
		}
	}

	public void UpdateViewport(int width, int height)
	{
		if (width <= 0 || height <= 0)
			return;

		// Simulate mobile safe-area insets (notch / gesture bar) for previewing responsive layout.
		var metrics = new NyxDisplayMetrics(
			scaleFactor: 1f,
			safeArea: new NyxThickness(16, 12, 16, 14),
			isTouchDevice: true,
			minTouchTargetPx: 44,
			viewportWidth: width,
			viewportHeight: height);

		_root.ApplyDisplayMetrics(metrics);
		_root.Arrange(new NyxRect(0, 0, width, height));

		var safe = _root.Bounds;
		_banner.SetBounds(new NyxRect(safe.X + (safe.Width - 170) / 2, safe.Y + 4, 170, 24));
		_dpadToggle.SetBounds(new NyxRect(safe.X + 8, safe.Y + 4, 110, 26));

		const int navW = 320;
		const int navH = 44;
		var navX = safe.X + (safe.Width - navW) / 2;
		var navY = safe.Bottom - navH - 4;
		_bottomNav.SetBounds(new NyxRect(navX, navY, Math.Min(navW, safe.Width), navH));
		_snackbar.SetBounds(new NyxRect(navX, navY - 46, Math.Min(navW, safe.Width), 38));

		const int padSize = 136;
		var stickRect = new NyxRect(safe.X + 12, safe.Bottom - padSize - 12, padSize, padSize);
		_joystick.SetBounds(stickRect);
		_dpad.SetBounds(stickRect);

		const int primarySize = 68;
		const int skillSize = 52;
		var primaryX = safe.Right - primarySize - 18;
		var primaryY = safe.Bottom - primarySize - 18;
		_primaryBtn.SetBounds(new NyxRect(primaryX, primaryY, primarySize, primarySize));
		_skill1Btn.SetBounds(new NyxRect(primaryX - skillSize - 14, primaryY + 14, skillSize, skillSize));
		_skill2Btn.SetBounds(new NyxRect(primaryX + 8, primaryY - skillSize - 14, skillSize, skillSize));
	}

	public void Update(double deltaTime, IInputContext? input, SandboxGameWorld gameWorld, NyxGuiRootStack? roots)
	{
		_player = gameWorld.Player;

		if (input is { Keyboards.Count: > 0 } && input.Keyboards[0] is { } kb &&
			(roots is null || !NyxGuiKeyboardInput.CapturesGlobalShortcuts(roots)))
		{
			var down = kb.IsKeyPressed(Key.F9);
			if (down && !_toggleWasDown)
				Visible = !Visible;
			_toggleWasDown = down;
		}

		if (!_visible)
			return;

		var dt = (float)deltaTime;
		_snackbar.Update(dt);
		TickCooldown(ref _primaryCd, 1.5f, dt, _primaryBtn);
		TickCooldown(ref _skill1Cd, 3.0f, dt, _skill1Btn);
		TickCooldown(ref _skill2Cd, 5.0f, dt, _skill2Btn);

		if (gameWorld.Player is not null && gameWorld.Map is not null)
		{
			var dir = _dpadToggle.IsToggled ? _dpad.Direction : _joystick.Direction;
			if (dir != NyxDirection8.None)
			{
				var (dx, dy) = ToStep(dir);
				gameWorld.Player.TryStep(dx, dy, gameWorld.Map);
			}
		}
	}

	private static void TickCooldown(ref float remaining, float duration, float dt, NyxTouchButton btn)
	{
		if (remaining > 0f)
		{
			remaining = Math.Max(0f, remaining - dt);
			btn.CooldownProgress = remaining / duration;
			btn.SubLabel = remaining > 0f ? $"{remaining:0.0}s" : string.Empty;
		}
		else
		{
			btn.CooldownProgress = 0f;
			btn.SubLabel = string.Empty;
		}
	}

	private static (int Dx, int Dy) ToStep(NyxDirection8 dir) => dir switch
	{
		NyxDirection8.North => (0, -1),
		NyxDirection8.NorthEast => (1, -1),
		NyxDirection8.East => (1, 0),
		NyxDirection8.SouthEast => (1, 1),
		NyxDirection8.South => (0, 1),
		NyxDirection8.SouthWest => (-1, 1),
		NyxDirection8.West => (-1, 0),
		NyxDirection8.NorthWest => (-1, -1),
		_ => (0, 0),
	};
}
