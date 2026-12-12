namespace OpenHOI3.Sim.Settings;

/// <summary>
/// The names of the Wiki's rules on intelligence (<see cref="EWikiIntelRule"/>) as a developer switch writes them -
/// <c>--wiki-intel=open</c>, <c>fow</c>, <c>discovery</c> - the words a save keeps them by.
/// </summary>
public static class CWikiIntelRuleNames
{
	/// <summary>A rule's name: <c>open</c>, <c>fow</c> or <c>discovery</c>.</summary>
	public static string Name(EWikiIntelRule rule) => rule switch
	{
		EWikiIntelRule.FogOfWar => "fow",
		EWikiIntelRule.Discovery => "discovery",
		_ => "open",
	};

	/// <summary>
	/// A rule by its name, case aside - <c>open</c>, <c>fow</c> (or <c>fogofwar</c>) or <c>discovery</c> - or null for a
	/// name of none.
	/// </summary>
	public static EWikiIntelRule? Named(string name) => name.Trim().ToLowerInvariant() switch
	{
		"open" => EWikiIntelRule.Open,
		"fow" or "fogofwar" => EWikiIntelRule.FogOfWar,
		"discovery" => EWikiIntelRule.Discovery,
		_ => null,
	};
}
