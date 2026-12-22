using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// What the engine marks on the map with a declared <c>marker</c> (<c>docs/mechanics/uilanguage.md</c>, section 11.7).
/// </summary>
public static class CUiMarkerKinds
{
	public static IReadOnlyList<CUiMarkerKind> All { get; } = new[]
	{
		new CUiMarkerKind("openhoi_battle_marker")
		{
			Fields = new[] { "attacker", "defender", "attacker_flag", "defender_flag", "share", "percent", "good", "even", "bad", "defends", "turn" },
			Doc = "a battle on land the player has a part in, half way between the two sides' first units: the sides' tags and their flags' files; "
				+ "the attacker's share, nought to one, and as the number written; which of `good`, `even`, `bad` it goes for the player; whether he "
				+ "defends; the way of the attack, in degrees clockwise from north",
		},
	};
}
