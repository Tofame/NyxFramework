namespace NyxGui;

/// <summary>
/// Responsive container that automatically insets its content area by
/// <see cref="NyxDisplayMetrics.SafeArea"/> (notches, status bars, home gesture bars)
/// and raises <see cref="OrientationChanged"/> when portrait/landscape changes.
/// </summary>
public sealed class NyxSafeAreaContainer : NyxContainer
{
	private NyxDisplayMetrics _metrics = NyxDisplayMetrics.DesktopDefault;

	public NyxSafeAreaContainer(NyxRect bounds, uint internalId = 0) : base(bounds, internalId)
	{
		Phantom = true;
	}

	public NyxSafeAreaContainer(string? id = null) : base(NyxRect.Empty, 0)
	{
		Id = id;
		Phantom = true;
	}

	public NyxDisplayMetrics DisplayMetrics => _metrics;

	/// <summary>Effective safe inner rectangle inside <see cref="NyxElement.Bounds"/>.</summary>
	public NyxRect SafeBounds => _metrics.ApplySafeArea(Bounds);

	public event EventHandler<NyxScreenOrientation>? OrientationChanged;

	public void ApplyDisplayMetrics(NyxDisplayMetrics metrics)
	{
		var prevOrientation = _metrics.Orientation;
		_metrics = metrics;
		MarginPaddingFromSafeArea();
		InvalidateLayout();

		if (metrics.Orientation != prevOrientation)
			OrientationChanged?.Invoke(this, metrics.Orientation);
	}

	public override void Arrange(NyxRect finalRect)
	{
		base.Arrange(_metrics.ApplySafeArea(finalRect));
	}

	private void MarginPaddingFromSafeArea()
	{
		LayoutBox ??= new NyxLayoutBox();
		LayoutBox.Padding = _metrics.SafeArea;
	}
}
