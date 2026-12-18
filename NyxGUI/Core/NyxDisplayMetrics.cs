namespace NyxGui;

public enum NyxScreenOrientation
{
	Landscape = 0,
	Portrait = 1,
}

/// <summary>Flutter / Material 3 responsive width breakpoints (in density-independent pixels).</summary>
public enum NyxBreakpoint
{
	/// <summary>Phones (&lt; 600 dp wide).</summary>
	Compact = 0,
	/// <summary>Tablets &amp; foldables (600–839 dp wide).</summary>
	Medium = 1,
	/// <summary>Desktops &amp; large tablets (&gt;= 840 dp wide).</summary>
	Expanded = 2,
}

/// <summary>
/// Viewport scaling, safe-area insets (notches, camera cutouts, home indicators),
/// and touch capability flags for responsive desktop + mobile layouts.
/// </summary>
public readonly struct NyxDisplayMetrics : IEquatable<NyxDisplayMetrics>
{
	public static NyxDisplayMetrics DesktopDefault { get; } = new(
		scaleFactor: 1f,
		safeArea: NyxThickness.Zero,
		isTouchDevice: false,
		minTouchTargetPx: 32,
		viewportWidth: 1280,
		viewportHeight: 720);

	public NyxDisplayMetrics(
		float scaleFactor = 1f,
		NyxThickness safeArea = default,
		bool isTouchDevice = false,
		int minTouchTargetPx = 44,
		int viewportWidth = 0,
		int viewportHeight = 0)
	{
		ScaleFactor = Math.Max(0.5f, scaleFactor);
		SafeArea = safeArea;
		IsTouchDevice = isTouchDevice;
		MinTouchTargetPx = Math.Max(16, minTouchTargetPx);
		ViewportWidth = Math.Max(0, viewportWidth);
		ViewportHeight = Math.Max(0, viewportHeight);
	}

	/// <summary>Logical-to-physical pixel ratio (e.g. 2.0 or 3.0 on high-DPI phones).</summary>
	public float ScaleFactor { get; }

	/// <summary>Insets around the screen edges obstructed by notches, status bars, or gesture bars.</summary>
	public NyxThickness SafeArea { get; }

	/// <summary>True on phones, tablets, and touch-first hosts.</summary>
	public bool IsTouchDevice { get; }

	/// <summary>Recommended minimum interactive hit target in pixels (44–48dp on mobile).</summary>
	public int MinTouchTargetPx { get; }

	public int ViewportWidth { get; }
	public int ViewportHeight { get; }

	public NyxScreenOrientation Orientation =>
		ViewportHeight > ViewportWidth ? NyxScreenOrientation.Portrait : NyxScreenOrientation.Landscape;

	/// <summary>Viewport width in density-independent pixels (dp).</summary>
	public float LogicalWidth => ViewportWidth / ScaleFactor;

	/// <summary>Viewport height in density-independent pixels (dp).</summary>
	public float LogicalHeight => ViewportHeight / ScaleFactor;

	/// <summary>Responsive breakpoint matching Material 3 / Flutter (<600dp Compact, <840dp Medium, else Expanded).</summary>
	public NyxBreakpoint Breakpoint => LogicalWidth switch
	{
		< 600f => NyxBreakpoint.Compact,
		< 840f => NyxBreakpoint.Medium,
		_ => NyxBreakpoint.Expanded,
	};

	/// <summary>Converts density-independent pixels (dp) to screen pixels.</summary>
	public int DpToPx(float dp) => (int)MathF.Round(dp * ScaleFactor);

	/// <summary>Converts screen pixels to density-independent pixels (dp).</summary>
	public float PxToDp(int px) => px / ScaleFactor;

	/// <summary>Returns <paramref name="bounds"/> shrunk by <see cref="SafeArea"/>.</summary>
	public NyxRect ApplySafeArea(NyxRect bounds) =>
		bounds.Inset(SafeArea.Left, SafeArea.Top, SafeArea.Right, SafeArea.Bottom);

	public bool Equals(NyxDisplayMetrics other) =>
		Math.Abs(ScaleFactor - other.ScaleFactor) < 0.001f &&
		SafeArea.Equals(other.SafeArea) &&
		IsTouchDevice == other.IsTouchDevice &&
		MinTouchTargetPx == other.MinTouchTargetPx &&
		ViewportWidth == other.ViewportWidth &&
		ViewportHeight == other.ViewportHeight;

	public override bool Equals(object? obj) => obj is NyxDisplayMetrics m && Equals(m);

	public override int GetHashCode() =>
		HashCode.Combine(ScaleFactor, SafeArea, IsTouchDevice, MinTouchTargetPx, ViewportWidth, ViewportHeight);
}
