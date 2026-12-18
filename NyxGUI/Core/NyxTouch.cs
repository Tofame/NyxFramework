namespace NyxGui;

/// <summary>Lifecycle phase of a single touch finger/pointer.</summary>
public enum NyxTouchPhase
{
	Began = 0,
	Moved = 1,
	Ended = 2,
	Cancelled = 3,
}

/// <summary>Single touch contact passed from a mobile/touch host to <see cref="NyxGuiRootStack.ProcessTouch"/>.</summary>
public readonly record struct NyxTouchPoint(int PointerId, int X, int Y, NyxTouchPhase Phase);

/// <summary>8-way directional output shared by <see cref="NyxVirtualJoystick"/> and <see cref="NyxDPad"/>.</summary>
public enum NyxDirection8
{
	None = 0,
	North = 1,
	NorthEast = 2,
	East = 3,
	SouthEast = 4,
	South = 5,
	SouthWest = 6,
	West = 7,
	NorthWest = 8,
}
