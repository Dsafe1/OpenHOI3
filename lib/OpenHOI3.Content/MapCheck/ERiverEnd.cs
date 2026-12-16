namespace OpenHOI3.Content.MapCheck;

/// <summary>What stops a river as it is followed from its source.</summary>
public enum ERiverEnd
{
	/// <summary>A pixel terrain.bmp paints as water.</summary>
	Water,

	/// <summary>A junction, which joins it to the river beyond.</summary>
	Junction,

	/// <summary>No pixel to go on to.</summary>
	Land,

	/// <summary>It comes back to where it was: the original would follow it for ever.</summary>
	Ring,
}
