namespace NyxGui;

/// <summary>
/// Platform services implemented by a mobile or desktop host (Android, iOS, or desktop simulator)
/// so UI code stays 100% platform-agnostic (Flutter-style platform channel).
/// </summary>
public interface INyxMobilePlatform
{
	/// <summary>Shows the OS on-screen keyboard when a text entry gains focus.</summary>
	void ShowSoftKeyboard();

	/// <summary>Hides the OS on-screen keyboard when text focus is cleared.</summary>
	void HideSoftKeyboard();

	/// <summary>Triggers subtle haptic feedback (milliseconds) if supported.</summary>
	void Vibrate(int durationMs = 12) { }
}

/// <summary>
/// Shared bridge between a mobile OS runner (Android / iOS) and <see cref="NyxGuiRootStack"/>.
/// Feeds multi-touch, safe-area display metrics, and soft-keyboard events into NyxGUI and
/// automatically opens/closes the OS soft keyboard as text inputs gain or lose focus.
/// </summary>
public sealed class NyxMobileHost
{
	private readonly NyxGuiRootStack _roots;
	private readonly INyxMobilePlatform? _platform;
	private bool _softKeyboardOpen;

	public NyxMobileHost(NyxGuiRootStack roots, INyxMobilePlatform? platform = null)
	{
		_roots = roots ?? throw new ArgumentNullException(nameof(roots));
		_platform = platform;
	}

	public NyxGuiRootStack Roots => _roots;

	public NyxDisplayMetrics DisplayMetrics => _roots.DisplayMetrics;

	/// <summary>Feeds OS multi-touch contacts and synchronizes soft-keyboard visibility.</summary>
	public bool FeedTouch(ReadOnlySpan<NyxTouchPoint> touches)
	{
		var consumed = _roots.ProcessTouch(touches);
		SyncSoftKeyboard();
		return consumed;
	}

	/// <summary>Feeds a key or character event from the OS soft keyboard into the focused text entry.</summary>
	public void FeedSoftKey(NyxGuiKey key, char? character = null)
	{
		_roots.ProcessKeyboard(key, character);
		if (key is NyxGuiKey.Enter or NyxGuiKey.Escape)
		{
			_roots.Focus.Clear();
			SyncSoftKeyboard();
		}
	}

	/// <summary>Updates viewport dimensions, DPI scale, and safe-area insets (notches / system bars).</summary>
	public void FeedDisplayMetrics(NyxDisplayMetrics metrics) =>
		_roots.UpdateDisplayMetrics(metrics);

	/// <summary>Manually synchronizes the OS soft keyboard with <see cref="NyxGuiRootStack.HasFocusedTextEntry"/>.</summary>
	public void SyncSoftKeyboard()
	{
		if (_platform is null)
			return;

		var wantsKeyboard = _roots.HasFocusedTextEntry();
		if (wantsKeyboard && !_softKeyboardOpen)
		{
			_softKeyboardOpen = true;
			_platform.ShowSoftKeyboard();
		}
		else if (!wantsKeyboard && _softKeyboardOpen)
		{
			_softKeyboardOpen = false;
			_platform.HideSoftKeyboard();
		}
	}
}
