namespace OpenHOI3.Interface.Windows;

/// <summary>How a window of the drawing library's stands, by the buttons of its title bar (<see cref="CWindowFrame"/>).</summary>
public enum EWindowFrameState
{
	/// <summary>Where and as large as the player left it.</summary>
	Normal,

	/// <summary>Its title bar alone, where the window stood.</summary>
	Minimised,

	/// <summary>Over the whole screen.</summary>
	Full,
}
