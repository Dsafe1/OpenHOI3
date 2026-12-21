using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// What the engine marks on the map with a declared <c>marker</c> (<c>docs/mechanics/uilanguage.md</c>, section 11.7).
/// The battle's fields are taken to be what its scene is handed today; their names are still open (section 24).
/// </summary>
public static class CUiMarkerKinds
{
	public static IReadOnlyList<CUiMarkerKind> All { get; } = new[]
	{
		new CUiMarkerKind("openhoi_battle_marker")
		{
			Fields = new[] { "attacker_flag", "defender_flag", "share", "going", "player_in" },
			Doc = "a battle, over its province",
			Since = Schema.CUiVersion.Later,
		},
	};
}
