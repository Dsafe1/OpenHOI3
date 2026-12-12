using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The Wiki's keyed collections (<c>docs/mechanics/wiki.md</c>, section 4): its <b>categories</b> - the pages that share a
/// fact the record answers, each with a key (<c>battles-1940</c>, <c>victories-ITA</c>, <c>divisions-GER</c>), a title and
/// its members, every member's page ending with a line of the categories it is in - and its <b>lists</b>, members ranked by
/// a figure (<c>bloodiest-battles</c>). A category's members and a page's categories come from one pass over the record a
/// kind of member at a time, made on first use and kept while the record does not grow, so the two always agree.
/// </summary>
public sealed class CWikiCategories
{
	/// <summary>The kinds of member a pass is made for: each pass fills the categories of its kind.</summary>
	private enum EGroup
	{
		Battles,
		Campaigns,
		Wars,
		Countries,
		Leaders,
		Units,
		Ships,
		Pockets,
		Events,
		Decisions,
	}

	/// <summary>The most members a category's or a list's table holds: its weightiest, the rest counted in its lead.</summary>
	public const int Most = 500;

	private readonly Dictionary<EGroup, (Dictionary<string, List<CWikiAddress>> Members, Dictionary<CWikiAddress, List<string>> Keys)> _groups = new();

	public CWikiCategories(CWikiRecord r)
	{
		Record = r;
	}

	public CWikiRecord Record { get; }

	// ---- Keys and titles --------------------------------------------------------------------------------------------

	/// <summary>The pass that fills a key's category, by its first words; null for a key of no category.</summary>
	private static EGroup? GroupOf(string key)
	{
		string head = key.Split('-')[0];
		return head switch
		{
			"battles" or "sieges" or "falls" or "defences" or "liberations" or "landings" or "captures" or "actions" or "victories" => EGroup.Battles,
			"campaigns" => EGroup.Campaigns,
			"wars" => EGroup.Wars,
			"belligerents" or "annexed" => EGroup.Countries,
			"commanders" or "left" or "traits" => EGroup.Leaders,
			"divisions" or "fleets" or "air" or "lost" => EGroup.Units,
			"ships" or "sunk" => EGroup.Ships,
			"pockets" => EGroup.Pockets,
			"events" => EGroup.Events,
			"decisions" => EGroup.Decisions,
			_ => null,
		};
	}

	/// <summary>
	/// A year of the playthrough's, from the record's first to today's or its last row's: no category - and no dead link to
	/// a year's page - for 9999.
	/// </summary>
	private bool IsYear(string text, out int year)
	{
		if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out year) || text.Length != 4)
		{
			return false;
		}
		(int first, int last) = CWikiYearPage.Years(Record);
		long latest = Record.Record.Tables.Where(t => t.Count > 0).Select(t => (long)t.Hours[t.Count - 1]).DefaultIfEmpty(0).Max();
		return year >= first && year <= Math.Max(last, CWikiRecord.DateOf(latest).Year);
	}

	/// <summary>The war a key's last word numbers, <c>battles-war-5</c>; 0 where it names none.</summary>
	private int WarOf(string key)
	{
		int at = key.IndexOf("-war-", StringComparison.Ordinal);
		return at >= 0 && int.TryParse(key[(at + 5)..], NumberStyles.None, CultureInfo.InvariantCulture, out int war) && war >= 1 && war <= Record.State.Wars.Count ? war : 0;
	}

	/// <summary>A country's name after "of" or "by": "the United Kingdom", "Germany".</summary>
	private string Named(string tag) => CWikiWarPage.NameText(Record, tag);

	/// <summary>A category's title - "Battles in 1940", "Italian victories" - or null for a key of no category.</summary>
	public string? Title(string key)
	{
		CWikiWords w = Record.Words;
		string[] part = key.Split('-');
		int war = WarOf(key);
		string last = part[^1];
		bool year = IsYear(last, out _);
		return (part[0], part.Length) switch
		{
			("battles", 3) when war > 0 => w.Text("WIKI_BATTLES_OF", "Battles of the $NAME$", ("NAME", Record.WarName(war))),
			("battles", 2) when year => w.Text("WIKI_CAT_BATTLES_IN", "Battles in $YEAR$", ("YEAR", last)),
			("sieges", 1) => w.Text("WIKI_CAT_SIEGES", "Sieges"),
			("falls", 1) => w.Text("WIKI_CAT_FALLS", "Falls of cities"),
			("defences", 1) => w.Text("WIKI_CAT_DEFENCES", "Defences"),
			("liberations", 1) => w.Text("WIKI_CAT_LIBERATIONS", "Liberations"),
			("landings", 1) => w.Text("WIKI_CAT_LANDINGS", "Landings"),
			("captures", 1) => w.Text("WIKI_CAT_CAPTURES", "Captures of towns"),
			("actions", 1) => w.Text("WIKI_CAT_ACTIONS", "Naval actions"),
			("victories", 2) => w.Text("WIKI_CAT_VICTORIES", "$ADJ$ victories", ("ADJ", Record.Adjective(last))),
			("campaigns", 3) when war > 0 => w.Text("WIKI_CAT_CAMPAIGNS_OF", "Campaigns of the $NAME$", ("NAME", Record.WarName(war))),
			("wars", 2) when year => w.Text("WIKI_CAT_WARS_BEGUN", "Wars begun in $YEAR$", ("YEAR", last)),
			("wars", 2) => w.Text("WIKI_CAT_WARS_LED", "Wars led by $C$", ("C", Named(last))),
			("belligerents", 3) when war > 0 => w.Text("WIKI_CAT_BELLIGERENTS", "Belligerents of the $NAME$", ("NAME", Record.WarName(war))),
			("annexed", 2) when year => w.Text("WIKI_CAT_ANNEXED", "Countries annexed in $YEAR$", ("YEAR", last)),
			("commanders", 3) when Service(last) is { } service => w.Text("WIKI_CAT_COMMANDERS", "Commanders of the $ADJ$ $SERVICE$",
				("ADJ", Record.Adjective(part[1])), ("SERVICE", CWikiWarPage.Service(w, service))),
			("left", 2) when year => w.Text("WIKI_CAT_LEFT", "Commanders who left service in $YEAR$", ("YEAR", last)),
			("divisions", 2) => w.Text("WIKI_CAT_DIVISIONS", "Divisions of $C$", ("C", Named(last))),
			("fleets", 2) => w.Text("WIKI_CAT_FLEETS", "Fleets of $C$", ("C", Named(last))),
			("air", 2) => w.Text("WIKI_CAT_AIR", "Air wings of $C$", ("C", Named(last))),
			("lost", 2) when year => w.Text("WIKI_CAT_LOST", "Divisions lost in $YEAR$", ("YEAR", last)),
			("ships", 2) => w.Text("WIKI_CAT_SHIPS", "Ships of $C$", ("C", Named(last))),
			("sunk", 2) when year => w.Text("WIKI_CAT_SUNK", "Ships sunk in $YEAR$", ("YEAR", last)),
			("pockets", 3) when war > 0 => w.Text("WIKI_CAT_POCKETS", "Encirclements of the $NAME$", ("NAME", Record.WarName(war))),
			("traits", _) when TraitOf(key) is { } trait => w.Text("WIKI_CAT_TRAITS", "Commanders with $TRAIT$", ("TRAIT", w.TraitName(trait.Key))),
			("events", 2) when year => w.Text("WIKI_CAT_EVENTS_IN", "Events of $YEAR$", ("YEAR", last)),
			("events", 2) when Record.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(last)) is not null => w.Text("WIKI_CAT_EVENTS_OF", "Events of $C$", ("C", Named(last))),
			("decisions", 2) when year => w.Text("WIKI_CAT_DECISIONS_IN", "Decisions of $YEAR$", ("YEAR", last)),
			("decisions", 2) when Record.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(last)) is not null => w.Text("WIKI_CAT_DECISIONS_OF", "Decisions of $C$", ("C", Named(last))),
			_ => null,
		};
	}

	/// <summary>
	/// What a category holds, as its page's lead says it before the count: "Every battle begun in 1940." Null for a key of
	/// no category.
	/// </summary>
	public List<CWikiRun>? Says(string key)
	{
		CWikiRecord r = Record;
		CWikiWords w = r.Words;
		string[] part = key.Split('-');
		int war = WarOf(key);
		string last = part[^1];
		List<CWikiRun> Year() => new() { new CWikiRun(last, IsYear(last, out int y) ? CWikiAddress.OfYear(y) : null) };
		List<CWikiRun> Country(string tag) => CWikiLinks.Prose(r, tag);
		if (Title(key) is null)
		{
			return null;
		}
		return (part[0], part.Length) switch
		{
			("battles", 3) => w.Runs("WIKI_CAT_SAYS_BATTLES_OF", "Every battle of the $WAR$.", ("WAR", CWikiLinks.War(r, war))),
			("battles", _) => w.Runs("WIKI_CAT_SAYS_BATTLES_IN", "Every battle begun in $YEAR$.", ("YEAR", Year())),
			("sieges", _) => CWikiLinks.Plain(w.Text("WIKI_CAT_SAYS_SIEGES",
				"Battles named sieges: a city assaulted over 14 days or more, in three engagements or more, its attackers attacking in three of four.")),
			("falls", _) => CWikiLinks.Plain(w.Text("WIKI_CAT_SAYS_FALLS",
				"Battles in which a capital, or a city of ten victory points or more, fell to its attackers.")),
			("defences", _) => CWikiLinks.Plain(w.Text("WIKI_CAT_SAYS_DEFENCES",
				"Battles in which a place was held through five assaults or more, its defenders winning four in five of those decided.")),
			("liberations", _) => CWikiLinks.Plain(w.Text("WIKI_CAT_SAYS_LIBERATIONS",
				"Battles in which a place of victory points passed to a country with a core there from one without.")),
			("landings", _) => CWikiLinks.Plain(w.Text("WIKI_CAT_SAYS_LANDINGS",
				"Battles in which a fleet put troops ashore on enemy ground in their first three days.")),
			("captures", _) => CWikiLinks.Plain(w.Text("WIKI_CAT_SAYS_CAPTURES",
				"Battles in which the attackers took a town: a place of victory points, or a city.")),
			("actions", _) => CWikiLinks.Plain(w.Text("WIKI_CAT_SAYS_ACTIONS",
				"Small fights at sea: one engagement within a day, no capital ship sunk, eight ships or fewer on both sides as it began.")),
			("victories", _) => w.Runs("WIKI_CAT_SAYS_VICTORIES", "Battles won by a side $C$ fought on.", ("C", Country(last))),
			("campaigns", _) => w.Runs("WIKI_CAT_SAYS_CAMPAIGNS", "The campaigns of the $WAR$.", ("WAR", CWikiLinks.War(r, war))),
			("wars", _) when IsYear(last, out _) => w.Runs("WIKI_CAT_SAYS_WARS_BEGUN", "The wars that broke out in $YEAR$.", ("YEAR", Year())),
			("wars", _) => w.Runs("WIKI_CAT_SAYS_WARS_LED", "The wars in which $C$ led a side.", ("C", Country(last))),
			("belligerents", _) => w.Runs("WIKI_CAT_SAYS_BELLIGERENTS", "Every country that fought in the $WAR$, on either side.", ("WAR", CWikiLinks.War(r, war))),
			("annexed", _) => w.Runs("WIKI_CAT_SAYS_ANNEXED", "The countries annexed in $YEAR$.", ("YEAR", Year())),
			("commanders", _) => w.Runs("WIKI_CAT_SAYS_COMMANDERS", "Every commander of the $SERVICE$ of $C$ the game holds, those who led most battles first.",
				("SERVICE", CWikiLinks.Plain(CWikiWarPage.Service(w, Service(last)!.Value))), ("C", Country(part[1]))),
			("left", _) => w.Runs("WIKI_CAT_SAYS_LEFT", "The commanders who left service in $YEAR$.", ("YEAR", Year())),
			("divisions", _) => w.Runs("WIKI_CAT_SAYS_DIVISIONS", "Every division of $C$ the record saw, by its last owner.", ("C", Country(last))),
			("fleets", _) => w.Runs("WIKI_CAT_SAYS_FLEETS", "Every fleet of $C$ the record saw, by its last owner.", ("C", Country(last))),
			("air", _) => w.Runs("WIKI_CAT_SAYS_AIR", "Every air wing of $C$ the record saw, by its last owner.", ("C", Country(last))),
			("lost", _) => w.Runs("WIKI_CAT_SAYS_LOST", "The divisions destroyed, shattered, cut off or otherwise lost in $YEAR$ - not those merged or disbanded.", ("YEAR", Year())),
			("ships", _) => w.Runs("WIKI_CAT_SAYS_SHIPS", "Every ship of the fleets of $C$ the record saw.", ("C", Country(last))),
			("sunk", _) => w.Runs("WIKI_CAT_SAYS_SUNK", "The ships sunk in $YEAR$.", ("YEAR", Year())),
			("events", _) when IsYear(last, out _) => w.Runs("WIKI_CAT_SAYS_EVENTS_IN", "The events that first fired in $YEAR$, the first to fire first.", ("YEAR", Year())),
			("events", _) => w.Runs("WIKI_CAT_SAYS_EVENTS_OF", "The events that fired for $C$ and for no more than two other countries, the first to fire first.", ("C", Country(last))),
			("decisions", _) when IsYear(last, out _) => w.Runs("WIKI_CAT_SAYS_DECISIONS_IN", "The decisions first taken in $YEAR$, the first taken first.", ("YEAR", Year())),
			("decisions", _) => w.Runs("WIKI_CAT_SAYS_DECISIONS_OF", "The decisions taken by $C$ and by no more than two other countries, the first taken first.", ("C", Country(last))),
			("traits", _) => w.Runs("WIKI_CAT_SAYS_TRAITS", "Every commander the game holds who has the trait $TRAIT$, those who led most battles first.",
				("TRAIT", CWikiLinks.Trait(r, TraitOf(key)!.Key))),
			_ => w.Runs("WIKI_CAT_SAYS_POCKETS", "Every encirclement of the $WAR$.", ("WAR", CWikiLinks.War(r, war))),
		};
	}

	/// <summary>The trait a key of commanders with one names, <c>traits-desert_fox</c>; null where it names none the game has.</summary>
	private OpenHOI3.Sim.Leaders.CTrait? TraitOf(string key) =>
		key.StartsWith("traits-", StringComparison.Ordinal) ? CWikiTraitPage.Of(Record.State, key["traits-".Length..]) : null;

	private static ELeaderType? Service(string word) => word switch
	{
		"land" => ELeaderType.Land,
		"sea" => ELeaderType.Sea,
		"air" => ELeaderType.Air,
		_ => null,
	};

	private static string ServiceKey(ELeaderType type) => type switch
	{
		ELeaderType.Land => "land",
		ELeaderType.Sea => "sea",
		_ => "air",
	};

	// ---- Members ----------------------------------------------------------------------------------------------------

	/// <summary>A category's members, weightiest first (<see cref="Weight"/>); none for a key of no category or none held.</summary>
	public IReadOnlyList<CWikiAddress> Members(string key, CWikiAccess access)
	{
		// A trait's category typed in another case is the trait's own, which its members are kept under.
		CTrait? trait = TraitOf(key);
		if (trait is not null)
		{
			key = "traits-" + trait.Key;
		}
		IReadOnlyList<CWikiAddress> members = GroupOf(key) is { } group && Title(key) is not null && Built(group).Members.TryGetValue(key, out var list) ? list : Array.Empty<CWikiAddress>();
		if (access is null || access.FullAccess || members.Count == 0)
		{
			return members;
		}
		if (trait is not null)
		{
			// A commander the reader may see, and his trait only once it may know he earned it, as the trait's page lists him.
			Dictionary<int, long> earnedAt = CWikiTraitPage.EarnedAt(Record, trait.Key);
			return members.Where(m => int.TryParse(m.Id, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)
				&& Record.State.Leaders.TryGetValue(id, out CLeader? leader)
				&& CWikiTraitPage.HolderKnown(Record, access, leader, earnedAt.GetValueOrDefault(id, -1))).ToList();
		}
		return members.Where(access.IsAddressVisible).ToList();
	}

	/// <summary>The keys of the categories a page is in, in the order its line lists them: a view its filters make, the page's own.</summary>
	public IReadOnlyList<string> KeysOf(CWikiAddress page)
	{
		page = page.Identity;
		EGroup? group = page.Kind switch
		{
			EWikiKind.Battle => EGroup.Battles,
			EWikiKind.Campaign => EGroup.Campaigns,
			EWikiKind.War => EGroup.Wars,
			EWikiKind.Country => EGroup.Countries,
			EWikiKind.Leader => EGroup.Leaders,
			EWikiKind.Unit => EGroup.Units,
			EWikiKind.Ship => EGroup.Ships,
			EWikiKind.Pocket => EGroup.Pockets,
			EWikiKind.Event => EGroup.Events,
			EWikiKind.Decision => EGroup.Decisions,
			_ => null,
		};
		return group is { } g && Built(g).Keys.TryGetValue(page, out var keys) ? keys : Array.Empty<string>();
	}

	/// <summary>Every category that has a member, of every kind.</summary>
	public IEnumerable<string> AllKeys() => Enum.GetValues<EGroup>().SelectMany(g => Built(g).Members.Keys);

	/// <summary>
	/// Every key a category could have, members or none, without a pass over the record: what a search looks among by
	/// title, asking for members only of those it finds (<see cref="Members"/>).
	/// </summary>
	public IEnumerable<string> Candidates()
	{
		for (int war = 1; war <= Record.State.Wars.Count; war++)
		{
			foreach (string head in new[] { "battles", "campaigns", "belligerents", "pockets" })
			{
				yield return $"{head}-war-{war}";
			}
		}
		(int first, int last) = CWikiYearPage.Years(Record);
		for (int year = first; year <= last; year++)
		{
			foreach (string head in new[] { "battles", "wars", "annexed", "left", "lost", "sunk", "events", "decisions" })
			{
				yield return $"{head}-{year}";
			}
		}
		foreach (string key in new[] { "sieges", "falls", "defences", "liberations", "landings", "captures", "actions" })
		{
			yield return key;
		}
		foreach (var country in Record.State.Countries)
		{
			string tag = country.Tag.Value;
			foreach (string head in new[] { "victories", "wars", "divisions", "fleets", "air", "ships", "events", "decisions" })
			{
				yield return $"{head}-{tag}";
			}
			foreach (string service in new[] { "land", "sea", "air" })
			{
				yield return $"commanders-{tag}-{service}";
			}
		}
		foreach (string key in Record.State.Traits.Select(t => t.Key).Distinct())
		{
			yield return CWikiTraitPage.CategoryKey(key);
		}
	}

	/// <summary>The page's line of categories, each a link: what <see cref="CWikiPage.Categories"/> holds.</summary>
	public List<CWikiRun> Line(CWikiAddress page)
	{
		var runs = new List<CWikiRun>();
		foreach (string key in KeysOf(page))
		{
			if (runs.Count > 0)
			{
				runs.Add(CWikiRun.Plain(" · "));
			}
			runs.Add(new CWikiRun(Title(key)!, new CWikiAddress(EWikiKind.Category, key)));
		}
		return runs;
	}

	private (Dictionary<string, List<CWikiAddress>> Members, Dictionary<CWikiAddress, List<string>> Keys) Built(EGroup group)
	{
		if (_groups.TryGetValue(group, out var built))
		{
			return built;
		}
		built = (new Dictionary<string, List<CWikiAddress>>(), new Dictionary<CWikiAddress, List<string>>());
		var pairs = new List<(CWikiAddress Page, string Key)>();
		switch (group)
		{
			case EGroup.Battles: Battles(pairs); break;
			case EGroup.Campaigns: Campaigns(pairs); break;
			case EGroup.Wars: Wars(pairs); break;
			case EGroup.Countries: Countries(pairs); break;
			case EGroup.Leaders: Leaders(pairs); break;
			case EGroup.Units: Units(pairs); break;
			case EGroup.Ships: Ships(pairs); break;
			case EGroup.Events: Events(pairs); break;
			case EGroup.Decisions: Decisions(pairs); break;
			default: Pockets(pairs); break;
		}
		foreach ((CWikiAddress page, string key) in pairs)
		{
			if (!built.Members.TryGetValue(key, out var members))
			{
				built.Members[key] = members = new List<CWikiAddress>();
			}
			members.Add(page);
			if (!built.Keys.TryGetValue(page, out var keys))
			{
				built.Keys[page] = keys = new List<string>();
			}
			if (!keys.Contains(key))
			{
				keys.Add(key);
			}
		}
		foreach (var members in built.Members.Values)
		{
			var distinct = members.Distinct().OrderByDescending(Weight).ThenBy(m => m.Id, StringComparer.Ordinal).ToList();
			members.Clear();
			members.AddRange(distinct);
		}
		_groups[group] = built;
		return built;
	}

	private static string YearOf(long hour) => CWikiRecord.DateOf(hour).Year.ToString(CultureInfo.InvariantCulture);

	/// <summary>The category of the battles whose titles tell a form, "sieges"; null for a battle named by its kind and place.</summary>
	public static string? FormKey(EWikiBattleForm form) => form switch
	{
		EWikiBattleForm.Siege => "sieges",
		EWikiBattleForm.Fall => "falls",
		EWikiBattleForm.Defence => "defences",
		EWikiBattleForm.Liberation => "liberations",
		EWikiBattleForm.Landing => "landings",
		EWikiBattleForm.Capture => "captures",
		EWikiBattleForm.Action => "actions",
		_ => null,
	};

	private void Battles(List<(CWikiAddress, string)> pairs)
	{
		CWikiRecord r = Record;
		foreach (int battle in r.AllBattles())
		{
			var first = r.Eng(battle);
			var page = new CWikiAddress(EWikiKind.Battle, battle.ToString(CultureInfo.InvariantCulture));
			if (first.War != 0)
			{
				pairs.Add((page, $"battles-war-{first.War}"));
			}
			pairs.Add((page, "battles-" + YearOf(first.Start)));
			// The kind of fight its title tells: a Siege, a Fall, a Defence, a Liberation, a Landing, a Capture, an Action.
			if (FormKey(r.BattleForm(battle)) is { } form)
			{
				pairs.Add((page, form));
			}
			int victor = r.Victor(battle);
			if (victor != 0)
			{
				foreach (string tag in r.CampCountries(battle, victor))
				{
					pairs.Add((page, "victories-" + tag));
				}
			}
		}
	}

	private void Campaigns(List<(CWikiAddress, string)> pairs)
	{
		for (int war = 1; war <= Record.State.Wars.Count; war++)
		{
			foreach (CWikiCampaign c in Record.AllCampaigns(war))
			{
				pairs.Add((new CWikiAddress(EWikiKind.Campaign, c.Id.ToString(CultureInfo.InvariantCulture)), $"campaigns-war-{war}"));
			}
		}
	}

	/// <summary>A war's two leading countries, the first of each side, as its page names them.</summary>
	public (string Attacker, string Defender) Leads(int war)
	{
		var game = Record.State.Wars[war - 1];
		CPlaythroughTable sides = Record.T("war_side");
		string First(int side) => sides.Where(CWikiRecord.C(sides, "war"), war)
			.Where(row => (sides[row, CWikiRecord.C(sides, "attacking")] == 1 ? 1 : 2) == side && sides[row, CWikiRecord.C(sides, "joined")] == 1)
			.Select(row => Record.Text(sides[row, CWikiRecord.C(sides, "country")])).FirstOrDefault() ?? "";
		return (game.Attackers.Count > 0 ? game.Attackers[0].Value : First(1), game.Defenders.Count > 0 ? game.Defenders[0].Value : First(2));
	}

	/// <summary>The hour a war broke out, or -1 for one under way as the record began.</summary>
	public long WarBegun(int war)
	{
		CPlaythroughTable started = Record.T("war_started");
		int row = started.Where(CWikiRecord.C(started, "war"), war).FirstOrDefault(-1);
		return row < 0 ? -1 : started.Hours[row];
	}

	private void Wars(List<(CWikiAddress, string)> pairs)
	{
		for (int war = 1; war <= Record.State.Wars.Count; war++)
		{
			var page = new CWikiAddress(EWikiKind.War, war.ToString(CultureInfo.InvariantCulture));
			long begun = WarBegun(war);
			if (begun >= 0)
			{
				pairs.Add((page, "wars-" + YearOf(begun)));
			}
			(string a, string d) = Leads(war);
			foreach (string tag in new[] { a, d }.Where(t => t.Length > 0))
			{
				pairs.Add((page, "wars-" + tag));
			}
		}
	}

	private void Countries(List<(CWikiAddress, string)> pairs)
	{
		for (int war = 1; war <= Record.State.Wars.Count; war++)
		{
			foreach (string tag in Record.WarSides(war).Keys)
			{
				pairs.Add((new CWikiAddress(EWikiKind.Country, tag), $"belligerents-war-{war}"));
			}
		}
		CPlaythroughTable annexed = Record.T("annexed");
		for (int row = 0; row < annexed.Count; row++)
		{
			pairs.Add((new CWikiAddress(EWikiKind.Country, Record.Text(annexed[row, CWikiRecord.C(annexed, "country")])), "annexed-" + YearOf(annexed.Hours[row])));
		}
	}

	private void Leaders(List<(CWikiAddress, string)> pairs)
	{
		foreach (var leader in Record.State.Leaders.Values.OrderBy(l => l.Id))
		{
			// His country as of the record read: as it stands, or on a past day (leader_country).
			if (CWikiAsOf.LeaderCountry(Record, leader) is { Length: > 0 } tag)
			{
				pairs.Add((new CWikiAddress(EWikiKind.Leader, leader.Id.ToString(CultureInfo.InvariantCulture)), $"commanders-{tag}-{ServiceKey(leader.Type)}"));
			}
			// The traits he has now, each a category of the commanders with it; as of a past day, those he had then.
			foreach (var trait in Record.Past ? CWikiAsOf.Traits(Record, leader) : leader.Traits)
			{
				pairs.Add((new CWikiAddress(EWikiKind.Leader, leader.Id.ToString(CultureInfo.InvariantCulture)), CWikiTraitPage.CategoryKey(trait.Key)));
			}
		}
		CPlaythroughTable left = Record.T("leader_left");
		for (int row = 0; row < left.Count; row++)
		{
			pairs.Add((new CWikiAddress(EWikiKind.Leader, left[row, CWikiRecord.C(left, "leader")].ToString(CultureInfo.InvariantCulture)), "left-" + YearOf(left.Hours[row])));
		}
	}

	/// <summary>
	/// Whether a unit's or a brigade's removal is a loss: not merged, disbanded, rebuilt as another type, or gone without a
	/// reason - as a province's page counts them.
	/// </summary>
	public static bool IsLoss(EUnitRemoval reason) =>
		reason is not (EUnitRemoval.Merged or EUnitRemoval.Disbanded or EUnitRemoval.Unknown or EUnitRemoval.Upgraded);

	private Dictionary<int, string>? _owners;

	/// <summary>A unit's last owner as the record told it: made by one, passed to another (<c>unit_owner</c>).</summary>
	public string LastOwner(int unit)
	{
		if (_owners is null)
		{
			_owners = new();
			CPlaythroughTable created = Record.T("unit_created"), owners = Record.T("unit_owner");
			for (int row = 0; row < created.Count; row++)
			{
				_owners.TryAdd(created[row, CWikiRecord.C(created, "unit")], Record.Text(created[row, CWikiRecord.C(created, "owner")]));
			}
			for (int row = 0; row < owners.Count; row++)
			{
				_owners[owners[row, CWikiRecord.C(owners, "unit")]] = Record.Text(owners[row, CWikiRecord.C(owners, "to")]);
			}
		}
		return _owners.GetValueOrDefault(unit, "");
	}

	private void Units(List<(CWikiAddress, string)> pairs)
	{
		CWikiRecord r = Record;
		CPlaythroughTable created = r.T("unit_created"), removed = r.T("unit_removed");
		for (int row = 0; row < created.Count; row++)
		{
			int unit = created[row, CWikiRecord.C(created, "unit")];
			string head = (EUnitKind)created[row, CWikiRecord.C(created, "kind")] switch
			{
				EUnitKind.Division => "divisions",
				EUnitKind.Navy => "fleets",
				EUnitKind.Air => "air",
				_ => "",
			};
			string owner = LastOwner(unit);
			// A unit that never held a brigade, ship or group - the AI's, made and gone within the hour - is in none.
			if (head.Length > 0 && owner.Length > 0 && r.HeldAny(unit))
			{
				pairs.Add((new CWikiAddress(EWikiKind.Unit, unit.ToString(CultureInfo.InvariantCulture)), $"{head}-{owner}"));
			}
		}
		for (int row = 0; row < removed.Count; row++)
		{
			int unit = removed[row, CWikiRecord.C(removed, "unit")];
			if (r.IsDivision(unit) && IsLoss((EUnitRemoval)removed[row, CWikiRecord.C(removed, "reason")]))
			{
				pairs.Add((new CWikiAddress(EWikiKind.Unit, unit.ToString(CultureInfo.InvariantCulture)), "lost-" + YearOf(removed.Hours[row])));
			}
		}
	}

	private void Ships(List<(CWikiAddress, string)> pairs)
	{
		CWikiRecord r = Record;
		CPlaythroughTable brigades = r.T("brigade_created"), sunk = r.T("ship_sunk");
		for (int row = 0; row < brigades.Count; row++)
		{
			if (r.UnitKind(brigades[row, CWikiRecord.C(brigades, "unit")]) == EUnitKind.Navy)
			{
				pairs.Add((new CWikiAddress(EWikiKind.Ship, brigades[row, CWikiRecord.C(brigades, "brigade")].ToString(CultureInfo.InvariantCulture)),
					"ships-" + r.Text(brigades[row, CWikiRecord.C(brigades, "owner")])));
			}
		}
		for (int row = 0; row < sunk.Count; row++)
		{
			// A convoy's ship, made for a raid, is no ship of a fleet's and has no page: the raid tells it. One gone with its
			// fleet as its country was annexed, or by an event, was not sunk.
			if (!r.IsConvoyShip(sunk[row, CWikiRecord.C(sunk, "brigade")]) && r.ShipEnd(row) == EUnitRemoval.Sunk)
			{
				pairs.Add((new CWikiAddress(EWikiKind.Ship, sunk[row, CWikiRecord.C(sunk, "brigade")].ToString(CultureInfo.InvariantCulture)), "sunk-" + YearOf(sunk.Hours[row])));
			}
		}
	}

	/// <summary>
	/// The events with a page, in the year each first fired in, and of the countries they fired for where those are three at
	/// most: one that came to dozens of countries - a random event of every minor's - in none, or its foot would be a line
	/// of forty categories.
	/// </summary>
	private void Events(List<(CWikiAddress, string)> pairs)
	{
		foreach ((int id, var firings) in Record.EventFirings())
		{
			if (!CWikiEventPage.HasPage(Record, id))
			{
				continue;
			}
			var page = CWikiEventPage.Address(id);
			pairs.Add((page, CWikiEventPage.CategoryKey(YearOf(firings[0].Hour))));
			var countries = firings.Select(f => f.Country).Where(t => t.Length > 0).Distinct().ToList();
			if (countries.Count <= CWikiEventPage.CountryCategoriesAtMost)
			{
				foreach (string tag in countries)
				{
					pairs.Add((page, CWikiEventPage.CategoryKey(tag)));
				}
			}
		}
	}

	/// <summary>
	/// The decisions with a page, in the year each was first taken in, and of the countries that took them where those are
	/// three at most, as the events are.
	/// </summary>
	private void Decisions(List<(CWikiAddress, string)> pairs)
	{
		foreach ((string name, var takings) in CWikiDecisionPage.Paged(Record))
		{
			var page = CWikiDecisionPage.Address(name);
			pairs.Add((page, CWikiDecisionPage.CategoryKey(YearOf(takings[0].Hour))));
			List<string> countries = CWikiDecisionPage.Countries(takings);
			if (countries.Count <= CWikiDecisionPage.CountryCategoriesAtMost)
			{
				foreach (string tag in countries)
				{
					pairs.Add((page, CWikiDecisionPage.CategoryKey(tag)));
				}
			}
		}
	}

	private void Pockets(List<(CWikiAddress, string)> pairs)
	{
		CPlaythroughTable started = Record.T("pocket_started");
		for (int row = 0; row < started.Count; row++)
		{
			int war = started[row, CWikiRecord.C(started, "war")];
			if (war > 0)
			{
				pairs.Add((new CWikiAddress(EWikiKind.Pocket, started[row, CWikiRecord.C(started, "pocket")].ToString(CultureInfo.InvariantCulture)), $"pockets-war-{war}"));
			}
		}
	}

	// ---- Weights, what a member counts for ---------------------------------------------------------------------------

	/// <summary>
	/// What puts a member first in a category: a battle's men lost on land, then its engagements; a campaign's battles; a
	/// commander's battles led; a unit's engagements; a pocket's men; a country's industry; a war's or a ship's order.
	/// </summary>
	public long Weight(CWikiAddress member)
	{
		CWikiRecord r = Record;
		int.TryParse(member.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int id);
		return member.Kind switch
		{
			EWikiKind.Battle => r.LandMenLost(id) * 100 + r.EngagementsOf(id).Count,
			EWikiKind.Campaign => r.Campaign(id)?.Battles.Count ?? 0,
			EWikiKind.Leader => Led(id).Count,
			EWikiKind.Unit => Fought(id),
			EWikiKind.Pocket => PocketMen(id),
			EWikiKind.Country => r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(member.Id))?.TotalIc ?? 0,
			EWikiKind.Event => r.EventFirings().TryGetValue(id, out var fired) ? -fired[0].Hour : 0,
			EWikiKind.Decision => r.DecisionTakings().TryGetValue(member.Id, out var taken) ? -taken[0].Hour : 0,
			_ => -id,
		};
	}

	private Dictionary<int, List<(int Battle, int Camp)>>? _led;

	/// <summary>
	/// The battles a commander led a side in - named by the game as a side's leader, in a battle of his service - each with
	/// his camp; for the commanders' categories and the list of victories.
	/// </summary>
	public List<(int Battle, int Camp)> Led(int leader)
	{
		if (_led is null)
		{
			_led = new();
			CWikiRecord r = Record;
			foreach (int battle in r.AllBattles())
			{
				foreach (int n in r.EngagementsOf(battle))
				{
					var e = r.Eng(n);
					foreach ((int side, int l) in new[] { (1, e.AttackerLeader), (2, e.DefenderLeader) })
					{
						if (l != 0 && r.LeaderFits(l, e.Kind))
						{
							if (!_led.TryGetValue(l, out var list))
							{
								_led[l] = list = new();
							}
							int camp = r.Camp(n, side);
							// The battles come one at a time, so only this battle's own, at the list's end, can hold it already.
							bool held = false;
							for (int i = list.Count - 1; i >= 0 && list[i].Battle == battle && !held; i--)
							{
								held = list[i].Camp == camp;
							}
							if (!held)
							{
								list.Add((battle, camp));
							}
						}
					}
				}
			}
		}
		return _led.GetValueOrDefault(leader) ?? new();
	}

	private Dictionary<int, int>? _fought;

	/// <summary>How many engagements a unit fought in, its rows of <c>battle_unit</c>.</summary>
	public int Fought(int unit)
	{
		if (_fought is null)
		{
			_fought = new();
			CPlaythroughTable units = Record.T("battle_unit");
			for (int row = 0; row < units.Count; row++)
			{
				int u = units[row, CWikiRecord.C(units, "unit")];
				_fought[u] = _fought.GetValueOrDefault(u) + 1;
			}
		}
		return _fought.GetValueOrDefault(unit);
	}

	/// <summary>A pocket's men as it formed.</summary>
	public long PocketMen(int pocket)
	{
		CPlaythroughTable started = Record.T("pocket_started");
		int row = started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
		return row < 0 ? 0 : started[row, CWikiRecord.C(started, "men")];
	}

	// ---- Lists ------------------------------------------------------------------------------------------------------

	/// <summary>The list articles, in the order their index gives them.</summary>
	public static readonly string[] ListKeys =
	{
		"bloodiest-battles", "longest-battles", "largest-encirclements", "commanders-by-victories", "order-of-merit", "raiders-by-ships-sunk",
		"countries-by-men-lost",
	};

	/// <summary>A list's title, or null for a key of none.</summary>
	public string? ListTitle(string key)
	{
		CWikiWords w = Record.Words;
		return key switch
		{
			"bloodiest-battles" => w.Text("WIKI_LIST_BLOODIEST", "List of the bloodiest battles"),
			"longest-battles" => w.Text("WIKI_LIST_LONGEST", "List of the longest battles"),
			"largest-encirclements" => w.Text("WIKI_LIST_POCKETS", "List of the largest encirclements"),
			// Not the record book's "most battles won", which counts a commander's whole career: here only the battles in which
			// the game named him a side's leader.
			"commanders-by-victories" => w.Text("WIKI_LIST_VICTORIES_LEADING", "List of commanders by battles won leading a side"),
			"order-of-merit" => w.Text("WIKI_LIST_MERIT", "Order of merit"),
			"raiders-by-ships-sunk" => w.Text("WIKI_LIST_RAIDERS", "List of raiders by convoy ships sunk"),
			"countries-by-men-lost" => w.Text("WIKI_LIST_MEN_LOST", "List of countries by men lost"),
			_ => null,
		};
	}

	/// <summary>What a list ranks by, its figure column's heading.</summary>
	public string ListFigure(string key)
	{
		CWikiWords w = Record.Words;
		return key switch
		{
			"longest-battles" => w.Text("WIKI_COL_DAYS", "Days"),
			"largest-encirclements" => w.Text("WIKI_COL_MEN", "Men"),
			"commanders-by-victories" => w.Text("WIKI_COL_WON", "Won"),
			"order-of-merit" => w.Text("WIKI_COL_INFLICTED", "Enemy men inflicted"),
			"raiders-by-ships-sunk" => w.Text("WIKI_COL_CONVOY_SHIPS_SUNK", "Convoy ships sunk"),
			_ => w.Text("WIKI_COL_MEN_LOST", "Men lost"),
		};
	}

	/// <summary>What a list ranks, as its lead says it.</summary>
	public string ListSays(string key)
	{
		CWikiWords w = Record.Words;
		return key switch
		{
			"bloodiest-battles" => w.Text("WIKI_LIST_SAYS_BLOODIEST", "The battles on land that cost most men, both sides' losses together - a point of a brigade's strength a hundred men."),
			"longest-battles" => w.Text("WIKI_LIST_SAYS_LONGEST", "The battles fought longest, from their first engagement to their last, those still being fought counted to today."),
			"largest-encirclements" => w.Text("WIKI_LIST_SAYS_POCKETS", "The encirclements that trapped most men, counted as each formed."),
			"commanders-by-victories" => w.Text("WIKI_LIST_SAYS_VICTORIES_LEADING", "The commanders named as a side's leader in most battles won - battles of their own service, as the game names a side's leader, its highest-ranked. The record book counts a commander's battles won otherwise, with those his own units fought under another's lead."),
			"order-of-merit" => w.Text("WIKI_LIST_SAYS_MERIT", "The units that cost the enemy most men in land battles, by the strength their attacks and defence took off the units they fought."),
			"raiders-by-ships-sunk" => w.Text("WIKI_LIST_SAYS_RAIDERS", "The fleets and wings that sank most convoy ships - a convoy's escorts and transports together, which the game counts and does not name; warships sunk in battle are not in it."),
			_ => w.Text("WIKI_LIST_SAYS_MEN_LOST", "The countries that lost most men in battle, their divisions' losses in every engagement."),
		};
	}

	private readonly Dictionary<string, List<(CWikiAddress Member, long Figure)>> _lists = new();

	/// <summary>A list's members ranked, the greatest figure first, at most <see cref="Most"/>; none for a key of no list.</summary>
	public IReadOnlyList<(CWikiAddress Member, long Figure)> Ranked(string key)
	{
		if (_lists.TryGetValue(key, out var known))
		{
			return known;
		}
		CWikiRecord r = Record;
		var all = new List<(CWikiAddress Member, long Figure)>();
		CWikiAddress Battle(int b) => new(EWikiKind.Battle, b.ToString(CultureInfo.InvariantCulture));
		CWikiAddress Unit(int u) => new(EWikiKind.Unit, u.ToString(CultureInfo.InvariantCulture));
		switch (key)
		{
			case "bloodiest-battles":
				all.AddRange(r.AllBattles().Where(b => r.Eng(b).Kind == ECombatKind.Land).Select(b => (Battle(b), r.LandMenLost(b))));
				break;
			case "longest-battles":
				all.AddRange(r.AllBattles().Select(b => (Battle(b), r.BattleDays(b))));
				break;
			case "largest-encirclements":
			{
				CPlaythroughTable started = r.T("pocket_started");
				for (int row = 0; row < started.Count; row++)
				{
					all.Add((new CWikiAddress(EWikiKind.Pocket, started[row, CWikiRecord.C(started, "pocket")].ToString(CultureInfo.InvariantCulture)),
						started[row, CWikiRecord.C(started, "men")]));
				}
				break;
			}
			case "commanders-by-victories":
				foreach (var leader in r.State.Leaders.Keys)
				{
					long won = Led(leader).Count(x => r.Victor(x.Battle) == x.Camp);
					all.Add((new CWikiAddress(EWikiKind.Leader, leader.ToString(CultureInfo.InvariantCulture)), won));
				}
				break;
			case "order-of-merit":
			{
				CPlaythroughTable units = r.T("battle_unit");
				var dealt = new Dictionary<(int Unit, int Battle), long>();
				for (int row = 0; row < units.Count; row++)
				{
					int n = units[row, CWikiRecord.C(units, "battle")];
					if (r.IsEngagement(n) && r.Eng(n).Kind == ECombatKind.Land)
					{
						var pair = (units[row, CWikiRecord.C(units, "unit")], r.BattleOf(n));
						dealt[pair] = dealt.GetValueOrDefault(pair) + units[row, CWikiRecord.C(units, "strength_dealt")];
					}
				}
				// Dealt is kept a thousand times finer than taken: thousandths of strength again a battle at a time, then added and
				// made men once, as a unit's page totals it (2026-12-04), so that the two agree.
				var thousandths = new Dictionary<int, long>();
				foreach (((int u, int _), long figure) in dealt)
				{
					thousandths[u] = thousandths.GetValueOrDefault(u) + CWikiRecord.Dealt(figure);
				}
				all.AddRange(thousandths.Select(p => (Unit(p.Key), CWikiRecord.Men(p.Value))));
				break;
			}
			case "raiders-by-ships-sunk":
			{
				CPlaythroughTable raids = r.T("convoy_raid");
				var sank = new Dictionary<int, long>();
				for (int row = 0; row < raids.Count; row++)
				{
					int u = raids[row, CWikiRecord.C(raids, "unit")];
					sank[u] = sank.GetValueOrDefault(u) + raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")]
						+ raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")];
				}
				all.AddRange(sank.Select(p => (Unit(p.Key), p.Value)));
				break;
			}
			case "countries-by-men-lost":
			{
				CPlaythroughTable units = r.T("battle_unit");
				var men = new Dictionary<string, long>();
				for (int row = 0; row < units.Count; row++)
				{
					int u = units[row, CWikiRecord.C(units, "unit")];
					if (r.UnitKind(u) is not (EUnitKind.Air or EUnitKind.Navy))
					{
						string owner = r.Text(units[row, CWikiRecord.C(units, "owner")]);
						men[owner] = men.GetValueOrDefault(owner) + units[row, CWikiRecord.C(units, "strength_lost")];
					}
				}
				foreach (int battle in r.AllBattles().Where(b => !r.BattleOver(b)))
				{
					foreach (int n in r.EngagementsOf(battle))
					{
						foreach (var open in r.OpenLosses(n).Where(o => r.UnitKind(o.Unit) is not (EUnitKind.Air or EUnitKind.Navy)))
						{
							men[open.Owner] = men.GetValueOrDefault(open.Owner) + open.Lost;
						}
					}
				}
				// Strength in thousandths summed exact, made men once.
				all.AddRange(men.Where(p => p.Key.Length > 0).Select(p => (new CWikiAddress(EWikiKind.Country, p.Key), CWikiRecord.Men(p.Value))));
				break;
			}
			default:
				return Array.Empty<(CWikiAddress, long)>();
		}
		var ranked = all.Where(x => x.Figure > 0).OrderByDescending(x => x.Figure).ThenBy(x => x.Member.Id, StringComparer.Ordinal).Take(Most).ToList();
		_lists[key] = ranked;
		return ranked;
	}
}
