namespace OpenHOI3.Content.MapCheck;

/// <summary>One thing the map check found.</summary>
/// <param name="Province">The province, or 0 for a fault of a file as a whole.</param>
/// <param name="Text">What is wrong, in a sentence or two for whoever paints the map.</param>
/// <param name="Place">Where to mend it.</param>
/// <param name="Detail">What tells it from another of the same kind and province: a building's name, a piece's place.</param>
public sealed record CMapFinding(EMapCheck Check, int Province, string Text, CFilePlace Place, string Detail = "")
{
	/// <summary>What two maps' findings are matched by: the same kind of thing of the same province.</summary>
	public (EMapCheck, int, string) Key => (Check, Province, Detail);
}
