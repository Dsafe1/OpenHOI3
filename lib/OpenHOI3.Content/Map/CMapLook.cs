namespace OpenHOI3.Content.Map;

/// <summary>
/// How a mod would have the map's surface drawn under this engine, <c>interface/openhoi/maplook.txt</c>
/// (<c>docs/mechanics/mapdraw.md</c>, section 9): in an enhanced game alone, over what <c>map/default.map</c> says for the
/// original - which reads that file too, and draws as it says.
/// </summary>
/// <param name="NearAtEveryHeight">
/// The near view's pictures, techniques and sea at every height, where <c>terrain_sheet_heights</c> has the original
/// take the far view's above its first height. The far view's other parts - the country names, the counters - go by
/// that height as before.
/// </param>
/// <param name="BorderCutoff">The height under which the land borders are drawn, in place of <c>border_cutoff</c>; null keeps it.</param>
public sealed record CMapLook(bool NearAtEveryHeight = false, float? BorderCutoff = null)
{
	/// <summary>Nothing declared: the map as <c>default.map</c> says.</summary>
	public static readonly CMapLook None = new();
}
