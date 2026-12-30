namespace OpenHOI3.Sim.Plans;

/// <summary>A text sign of a battle plan. The original's has no colour of its own.</summary>
public sealed class CPlanText
{
	public string Text { get; set; } = "";

	/// <summary>
	/// Its place in the palette, given by an enhanced game's choice <c>coloured_plan_texts</c>; null where it has none, and
	/// is drawn as the original draws every sign.
	/// </summary>
	public int? Colour { get; set; }

	public float X { get; set; }

	public float Y { get; set; }

	public float OriginX { get; set; }

	public float OriginY { get; set; }

	public float Size { get; set; } = 2f;

	public float Rotation { get; set; }

	public bool IsSelected { get; set; }
}
