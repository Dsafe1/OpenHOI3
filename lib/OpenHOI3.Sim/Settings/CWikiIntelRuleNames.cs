namespace OpenHOI3.Sim.Settings;

/// <summary>
/// The names of the Wiki's fog of war (<see cref="EWikiIntelRule"/>) as a developer switch and the savegame tool write
/// them - <c>--wiki-intel=on</c> or <c>off</c>.
/// </summary>
public static class CWikiIntelRuleNames
{
	/// <summary>A rule's name: <c>on</c> or <c>off</c>.</summary>
	public static string Name(EWikiIntelRule rule) => rule == EWikiIntelRule.FogOfWar ? "on" : "off";

	/// <summary>
	/// A rule by its name, case aside - <c>on</c> or <c>off</c>, and <c>yes</c> and <c>no</c> as the save writes them -
	/// or null for a name of none. The names of the three modes the rule had for a day on an unreleased branch are read
	/// too: <c>fow</c>, <c>fogofwar</c> and <c>discovery</c> as on, <c>open</c> as off.
	/// </summary>
	public static EWikiIntelRule? Named(string name) => name.Trim().ToLowerInvariant() switch
	{
		"on" or "yes" or "fow" or "fogofwar" or "discovery" => EWikiIntelRule.FogOfWar,
		"off" or "no" or "open" => EWikiIntelRule.Open,
		_ => null,
	};
}
