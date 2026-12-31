namespace OpenHOI3.Interface.Tooltips;

/// <summary>Where a tooltip that keeps off its window's choices stands (<see cref="CTooltipBeside"/>).</summary>
public enum ETooltipSide
{
	Left,
	Right,

	/// <summary>Over the window, its foot above the choices or above the one pointed at.</summary>
	Above,

	/// <summary>Over the window or under it, below the choice pointed at.</summary>
	Below,
}
