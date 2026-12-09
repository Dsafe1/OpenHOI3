using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A war's campaign (<c>docs/mechanics/wiki.md</c>, section 2): its id - the number of its first battle, else, where that
/// battle's first engagement is of another war, of its first engagement of this war; no other campaign's - its war, the leaders of the war's two sides in it, its engagements in order, its name ("Polish
/// campaign", "Invasion of Poland") and the name it is shown by where two share one ("French campaign (1944–1945)"), and
/// the land it was fought on (<see cref="CWikiCampaignGrouping"/>).
/// </summary>
public sealed class CWikiCampaign
{
	public required int Id { get; init; }
	public required int War { get; init; }

	private System.Lazy<(string First, string Second)>? _leaders;

	/// <summary>
	/// How the leaders of the war's two sides in it are worked out, the first time either is asked: its page and its map
	/// ask, a list of the war's campaigns does not.
	/// </summary>
	public required System.Func<(string First, string Second)> Leaders { init => _leaders = new(value); }

	/// <summary>The war's attackers' leader in it: of their countries, the one in most of its battles.</summary>
	public string First => _leaders!.Value.First;

	/// <summary>The war's defenders' leader in it, as <see cref="First"/> is the attackers'.</summary>
	public string Second => _leaders!.Value.Second;

	public required List<CWikiRecord.CEngagement> Engagements { get; init; }
	public required string Name { get; init; }
	public required string Display { get; init; }

	/// <summary>The country whose land it was fought on as the war began - a civil war's two leaders joined by "+" - or "".</summary>
	public string Land { get; init; } = "";

	/// <summary>The continent of its land, by its key in <c>map/continent.txt</c>; "" for none.</summary>
	public string Continent { get; init; } = "";

	/// <summary>The country it invaded - whose land it was, and that surrendered as it was fought or soon after - or "".</summary>
	public string Invaded { get; init; } = "";

	/// <summary>The hour <see cref="Invaded"/> surrendered; -1 for none.</summary>
	public long Surrendered { get; init; } = -1;

	/// <summary>
	/// The battles of it, each by its number, in the order they began: a campaign on land's on land alone, a campaign at
	/// sea's at sea.
	/// </summary>
	public List<int> Battles { get; init; } = new();

	/// <summary>
	/// Whether it is a campaign at sea (<see cref="CWikiSeaCampaignGrouping"/>): its battles naval battles and air attacks on
	/// shipping, its <see cref="Engagements"/> theirs, and no land, continent or invasion of its own.
	/// </summary>
	public bool AtSea { get; init; }

	/// <summary>
	/// A campaign on land's battles at sea - naval battles and air attacks on shipping fought beside its land as it was
	/// amphibious (<see cref="CWikiSeaCampaignGrouping"/>) - each by its number, in the order they began; none for a campaign
	/// at sea, whose battles are its <see cref="Battles"/>. They are not in its <see cref="Battles"/> nor its
	/// <see cref="Engagements"/>, which every figure of its on land is made from.
	/// </summary>
	public List<int> SeaBattles { get; init; } = new();

	/// <summary>A campaign at sea's convoy raids, each a row of <c>convoy_raid</c>, in the order of the rows: counted in it, never grouping it.</summary>
	public List<int> Raids { get; init; } = new();

	/// <summary>The sea region a campaign at sea is named after, as the region map mode names it ("Mediterranean Sea"); "" for none.</summary>
	public string Sea { get; init; } = "";

	/// <summary>Its battles of every kind: those on land, then those at sea.</summary>
	public IEnumerable<int> AllBattles => SeaBattles.Count == 0 ? Battles : Battles.Concat(SeaBattles);
}
