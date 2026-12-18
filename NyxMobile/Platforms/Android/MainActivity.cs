using System.Runtime.InteropServices;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Opengl;
using Android.OS;
using Android.Views;
using Android.Views.InputMethods;
using Javax.Microedition.Khronos.Egl;
using Javax.Microedition.Khronos.Opengles;
using NyxGui;
using Silk.NET.Core.Contexts;
using Silk.NET.OpenGL;

namespace NyxMobile;

[Activity(
	Label = "NyxMobile",
	MainLauncher = true,
	ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden)]
public sealed class MainActivity : Activity, INyxMobilePlatform
{
	private NyxGlSurfaceView? _glView;

	protected override void OnCreate(Bundle? savedInstanceState)
	{
		base.OnCreate(savedInstanceState);

		NyxClipboard.CustomSetText = text =>
		{
			if (GetSystemService(ClipboardService) is ClipboardManager cm)
				cm.PrimaryClip = ClipData.NewPlainText("NyxGUI", text);
		};
		NyxClipboard.CustomGetText = () =>
		{
			if (GetSystemService(ClipboardService) is ClipboardManager cm &&
				cm.PrimaryClip is { ItemCount: > 0 } clip)
				return clip.GetItemAt(0)?.Text ?? string.Empty;
			return string.Empty;
		};

		_glView = new NyxGlSurfaceView(this, this);
		SetContentView(_glView);
	}

	protected override void OnResume()
	{
		base.OnResume();
		_glView?.OnResume();
	}

	protected override void OnPause()
	{
		_glView?.OnPause();
		base.OnPause();
	}

	public void ShowSoftKeyboard()
	{
		RunOnUiThread(() =>
		{
			if (_glView is null) return;
			_glView.RequestFocus();
			if (GetSystemService(InputMethodService) is InputMethodManager imm)
				imm.ShowSoftInput(_glView, ShowFlags.Implicit);
		});
	}

	public void HideSoftKeyboard()
	{
		RunOnUiThread(() =>
		{
			if (_glView is null) return;
			if (GetSystemService(InputMethodService) is InputMethodManager imm)
				imm.HideSoftInputFromWindow(_glView.WindowToken, HideSoftInputFlags.None);
		});
	}

	public override bool DispatchKeyEvent(KeyEvent? e)
	{
		if (e is not null && e.Action == KeyEventActions.Down && _glView is not null)
		{
			if (_glView.TryHandleKeyEvent(e))
				return true;
		}
		return base.DispatchKeyEvent(e);
	}
}

internal sealed class NyxGlSurfaceView : GLSurfaceView, GLSurfaceView.IRenderer
{
	private readonly Activity _activity;
	private readonly INyxMobilePlatform _platform;
	private readonly object _inputLock = new();
	private readonly List<NyxTouchPoint> _pendingTouches = [];
	private readonly List<(NyxGuiKey Key, char? Char)> _pendingKeys = [];

	private NyxMobileApp? _app;
	private long _lastFrameTicks;
	private NyxThickness _safeArea;
	private int _surfaceW;
	private int _surfaceH;
	private bool _metricsDirty;

	public NyxGlSurfaceView(Activity activity, INyxMobilePlatform platform) : base(activity)
	{
		_activity = activity;
		_platform = platform;
		Focusable = true;
		FocusableInTouchMode = true;
		SetEGLContextClientVersion(3);
		SetRenderer(this);
		RenderMode = Rendermode.Continuously;
	}

	public override WindowInsets? OnApplyWindowInsets(WindowInsets? insets)
	{
		if (insets is not null)
		{
			if (OperatingSystem.IsAndroidVersionAtLeast(30))
			{
				var sys = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
				_safeArea = new NyxThickness(sys.Left, sys.Top, sys.Right, sys.Bottom);
			}
			else
			{
#pragma warning disable CA1422
				_safeArea = new NyxThickness(insets.SystemWindowInsetLeft, insets.SystemWindowInsetTop, insets.SystemWindowInsetRight, insets.SystemWindowInsetBottom);
#pragma warning restore CA1422
			}
			_metricsDirty = true;
		}
		return base.OnApplyWindowInsets(insets);
	}

	public override bool OnTouchEvent(MotionEvent? e)
	{
		if (e is null) return false;

		var action = e.ActionMasked;
		var actionIdx = e.ActionIndex;

		lock (_inputLock)
		{
			if (action == MotionEventActions.Move)
			{
				for (var i = 0; i < e.PointerCount; i++)
				{
					_pendingTouches.Add(new NyxTouchPoint(
						e.GetPointerId(i),
						(int)MathF.Round(e.GetX(i)),
						(int)MathF.Round(e.GetY(i)),
						NyxTouchPhase.Moved));
				}
			}
			else
			{
				var phase = action switch
				{
					MotionEventActions.Down or MotionEventActions.PointerDown => NyxTouchPhase.Began,
					MotionEventActions.Up or MotionEventActions.PointerUp => NyxTouchPhase.Ended,
					MotionEventActions.Cancel => NyxTouchPhase.Cancelled,
					_ => (NyxTouchPhase?)null,
				};

				if (phase is { } p)
				{
					_pendingTouches.Add(new NyxTouchPoint(
						e.GetPointerId(actionIdx),
						(int)MathF.Round(e.GetX(actionIdx)),
						(int)MathF.Round(e.GetY(actionIdx)),
						p));
				}
			}
		}

		return true;
	}

	public bool TryHandleKeyEvent(KeyEvent e)
	{
		var mapped = e.KeyCode switch
		{
			Keycode.Del => NyxGuiKey.Backspace,
			Keycode.ForwardDel => NyxGuiKey.Delete,
			Keycode.Enter or Keycode.NumpadEnter => NyxGuiKey.Enter,
			Keycode.Escape => NyxGuiKey.Escape,
			Keycode.DpadLeft => NyxGuiKey.Left,
			Keycode.DpadRight => NyxGuiKey.Right,
			Keycode.DpadUp => NyxGuiKey.Up,
			Keycode.DpadDown => NyxGuiKey.Down,
			_ => NyxGuiKey.None,
		};

		var uni = e.UnicodeChar;
		char? ch = uni >= 32 ? (char)uni : null;
		if (mapped == NyxGuiKey.None && ch is null)
			return false;

		lock (_inputLock)
			_pendingKeys.Add((mapped, ch));
		return true;
	}

	public void OnSurfaceCreated(IGL10? gl, Javax.Microedition.Khronos.Egl.EGLConfig? config)
	{
		_app?.Dispose();
		var silkGl = GL.GetApi(new AndroidEglContext());
		var fontPath = File.Exists("/system/fonts/Roboto-Regular.ttf") ? "/system/fonts/Roboto-Regular.ttf" : null;
		var density = _activity.Resources?.DisplayMetrics?.Density ?? 1f;
		var internalRoot = _activity.FilesDir?.AbsolutePath;
		var externalRoot = _activity.GetExternalFilesDir(null)?.AbsolutePath;
		var dataRoot = internalRoot is not null && File.Exists(Path.Combine(internalRoot, "assets", "things.json"))
			? internalRoot
			: externalRoot ?? internalRoot;
		Android.Util.Log.Info("NyxMobile", $"OnSurfaceCreated dataRoot={dataRoot}");
		_app = new NyxMobileApp(silkGl, _platform, fontPath, density, dataRoot);
		Android.Util.Log.Info("NyxMobile", $"World loaded={_app.IsWorldLoaded} status={_app.WorldStatus}");
		_lastFrameTicks = System.Diagnostics.Stopwatch.GetTimestamp();
	}

	public void OnSurfaceChanged(IGL10? gl, int width, int height)
	{
		_surfaceW = width;
		_surfaceH = height;
		ApplyMetricsToApp();
	}

	private void ApplyMetricsToApp()
	{
		if (_app is null || _surfaceW <= 0 || _surfaceH <= 0)
			return;
		var density = _activity.Resources?.DisplayMetrics?.Density ?? 1f;
		var metrics = new NyxDisplayMetrics(
			scaleFactor: density,
			safeArea: _safeArea,
			isTouchDevice: true,
			minTouchTargetPx: (int)MathF.Round(48f * density),
			viewportWidth: _surfaceW,
			viewportHeight: _surfaceH);
		_app.Resize(_surfaceW, _surfaceH, metrics);
		_metricsDirty = false;
	}

	public void OnDrawFrame(IGL10? gl)
	{
		if (_app is null) return;
		if (_metricsDirty) ApplyMetricsToApp();

		NyxTouchPoint[]? touches = null;
		(NyxGuiKey Key, char? Char)[]? keys = null;
		lock (_inputLock)
		{
			if (_pendingTouches.Count > 0)
			{
				touches = _pendingTouches.ToArray();
				_pendingTouches.Clear();
			}
			if (_pendingKeys.Count > 0)
			{
				keys = _pendingKeys.ToArray();
				_pendingKeys.Clear();
			}
		}

		if (touches is not null)
			_app.Host.FeedTouch(touches);
		if (keys is not null)
		{
			foreach (var (key, ch) in keys)
				_app.Host.FeedSoftKey(key, ch);
		}

		var now = System.Diagnostics.Stopwatch.GetTimestamp();
		var dt = (float)((now - _lastFrameTicks) / (double)System.Diagnostics.Stopwatch.Frequency);
		_lastFrameTicks = now;

		_app.Render(dt);
	}

	private sealed class AndroidEglContext : INativeContext
	{
		[DllImport("libEGL.so", EntryPoint = "eglGetProcAddress", CharSet = CharSet.Ansi)]
		private static extern nint EglGetProcAddress(string procName);

		public nint GetProcAddress(string proc, int? slot = null) => EglGetProcAddress(proc);

		public bool TryGetProcAddress(string proc, out nint addr, int? slot = null)
		{
			addr = EglGetProcAddress(proc);
			return addr != 0;
		}

		public void Dispose() { }
	}
}
