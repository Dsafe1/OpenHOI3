using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A leader's trait, <c>wiki://trait/desert_fox</c> (<c>docs/mechanics/wiki.md</c>, section 4): its name as the game
/// names it, the services it is meant for, what it does in the words of the trait's tooltip in the window a leader is
/// chosen in, how a battle earns it where one does, the commanders who have it now, and when each earned it in this
/// playthrough (<c>leader_trait</c>).
/// </summary>
public static class CWikiTraitPage
{
	public static CWikiAddress Address(string key) => new(EWikiKind.Trait, key);

	/// <summary>The trait of a key, written exactly or else case aside; null where the game has none.</summary>
	public static CTrait? Of(CGameState state, string key) =>
		state.Traits.FirstOrDefault(t => t.Key == key) ?? state.Traits.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase));

	/// <summary>The services it is meant for, lower case, in the game's order: "army", "navy", "air force".</summary>
	public static List<string> Services(CWikiWords w, CTrait trait) =>
		new[] { ELeaderType.Land, ELeaderType.Sea, ELeaderType.Air }.Where(trait.IsAllowed).Select(type => CWikiWarPage.Service(w, type)).ToList();

	/// <summary>The definitions of <c>common/gainable_traits.txt</c> that earn it, in the file's order.</summary>
	public static List<CGainableTrait> Gainable(CGameState state, CTrait trait) =>
		state.GainableTraits.All.Where(g => g.Trait.Key == trait.Key).ToList();

	/// <summary>The rows of <c>leader_trait</c> that tell it earned, in their order.</summary>
	public static List<int> Earned(CWikiRecord r, string key)
	{
		CPlaythroughTable table = r.T("leader_trait");
		int column = CWikiRecord.C(table, "trait");
		var rows = new List<int>();
		for (int row = 0; row < table.Count; row++)
		{
			if (r.Text(table[row, column]) == key)
			{
				rows.Add(row);
			}
		}
		return rows;
	}

	/// <summary>The category of the commanders who have it now (<see cref="CWikiCategories"/>).</summary>
	public static string CategoryKey(string key) => "traits-" + key;

	/// <summary>
	/// The first hour each commander earned the trait <paramref name="key"/> in play (<c>leader_trait</c>), by his id; one his
	/// history gave it to is not in it.
	/// </summary>
	public static Dictionary<int, long> EarnedAt(CWikiRecord r, string key)
	{
		CPlaythroughTable table = r.T("leader_trait");
		int leader = CWikiRecord.C(table, "leader");
		var when = new Dictionary<int, long>();
		foreach (int row in Earned(r, key))
		{
			when.TryAdd(table[row, leader], table.Hours[row]);
		}
		return when;
	}

	/// <summary>
	/// Whether the reader may know that commander <paramref name="leader"/> earned a trait at <paramref name="hour"/>
	/// (<c>wiki.md</c>, section 10): always under full access, else only of a commander it may see
	/// (<see cref="CWikiAccess.IsLeaderVisible"/>) and only once the hour is within what is known of his country
	/// (<see cref="CWikiAccess.KnownUpToHour"/>). A commander no longer in the game is known only under full access.
	/// </summary>
	public static bool EarningKnown(CWikiRecord r, CWikiAccess access, int leader, long hour) =>
		access.FullAccess || (access.IsLeaderVisible(leader) && hour <= access.KnownUpToHour(CWikiAsOf.LeaderCountry(r, leader)));

	/// <summary>
	/// Whether the reader may know that commander <paramref name="leader"/> holds a trait he first earned in play at
	/// <paramref name="earnedAt"/>, or -1 for one his history gave him: a commander it may see, and a trait earned in play
	/// only as <see cref="EarningKnown"/>.
	/// </summary>
	public static bool HolderKnown(CWikiRecord r, CWikiAccess access, CLeader leader, long earnedAt) =>
		access.FullAccess || (earnedAt < 0 ? access.IsLeaderVisible(leader.Id) : EarningKnown(r, access, leader.Id, earnedAt));

	public static CWikiPage? Build(CWikiRecord r, string key, CWikiAccess access)
	{
		if (Of(r.State, key) is not { } trait)
		{
			return null;
		}
		CWikiWords w = r.Words;
		string name = w.TraitName(trait.Key);
		List<string> services = Services(w, trait);
		List<CGainableTrait> gainable = Gainable(r.State, trait);
		// Of foreign commanders only those the reader may see, and a trait earned in play only once that is known (section 10).
		Dictionary<int, long> earnedAt = EarnedAt(r, trait.Key);
		List<CLeader> holders = r.State.Leaders.Values.Where(l => l.Traits.Any(t => t.Key == trait.Key)
			&& HolderKnown(r, access, l, earnedAt.GetValueOrDefault(l.Id, -1))).ToList();
		CPlaythroughTable earning = r.T("leader_trait");
		List<int> earned = Earned(r, trait.Key)
			.Where(row => EarningKnown(r, access, earning[row, CWikiRecord.C(earning, "leader")], earning.Hours[row])).ToList();

		var page = new CWikiPage(Address(trait.Key), name)
		{
			Kind = w.Text("WIKI_KIND_TRAIT", "Trait of commanders"),			InfoboxTitle = name,
		};
		page.Hatnotes.Add(w.Runs("WIKI_TRAIT_HATNOTE", "For every trait, see $LINK$.", ("LINK", new List<CWikiRun> { new(CWikiTraitsPage.Title(w), CWikiTraitsPage.Address) })));

		if (services.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SERVICES", "Services"), Value = Plain(CWikiWords.Capital(string.Join(", ", services))) });
		}
		page.Infobox.Add(new CWikiInfoRow
		{
			Label = w.Text("WIKI_INFO_EARNED_IN_BATTLE", "Earned in battle"),
			Value = Plain(gainable.Count > 0 ? string.Join("\n", gainable.Select(g => CWikiTraitEarning.Short(w, g))) : w.Text("WIKI_NO", "No")),
		});
		if (holders.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow
			{
				Label = w.Text("WIKI_INFO_HELD_BY", "Commanders with it"),
				Value = new() { new CWikiRun(CWikiWords.Figure(holders.Count), new CWikiAddress(EWikiKind.Category, CategoryKey(trait.Key))) },
			});
		}
		if (earned.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_EARNED_IN_PLAY", "Earned in play"), Value = Plain(CWikiWords.Figure(earned.Count)) });
		}

		AddLead(r, page, trait, services, gainable, holders.Count, earned.Count);
		AddEffects(r, page, trait);
		AddEarning(r, page, gainable);
		AddHolders(r, page, trait, holders, earned);
		AddEarned(r, page, earned);
		return page;
	}

	/// <summary>
	/// "Desert Fox is a trait of army commanders. A commander earns it in land battles. Three commanders have it now, and
	/// it has been earned twice in this playthrough."
	/// </summary>
	private static void AddLead(CWikiRecord r, CWikiPage page, CTrait trait, List<string> services, List<CGainableTrait> gainable, int holders, int earned)
	{
		CWikiWords w = r.Words;
		string who = services.Count switch
		{
			0 => w.Text("WIKI_TRAIT_WHO_NONE", "commanders"),
			3 => w.Text("WIKI_TRAIT_WHO_ALL", "commanders of every service"),
			_ => w.Text("WIKI_TRAIT_WHO", "$SERVICES$ commanders", ("SERVICES", string.Concat(List(w, services.Select(Plain)).Select(x => x.Text)))),
		};
		page.Lead.AddRange(w.Runs("WIKI_TRAIT_IS", "$NAME$ is a trait of $WHO$. ", ("NAME", Bold(page.Title)), ("WHO", Plain(who))));
		List<string> kinds = gainable.Select(g => CWikiTraitEarning.Battles(w, g.Combat)).Distinct().ToList();
		string inKinds = kinds.Count <= 1 ? string.Concat(kinds) : string.Join(", ", kinds.Take(kinds.Count - 1)) + w.Text("WIKI_LIST_OR", " or ") + kinds[^1];
		page.Lead.AddRange(Plain(gainable.Count > 0
			? w.Text("WIKI_TRAIT_EARNED_LEAD", "A commander earns it in $KINDS$. ", ("KINDS", inKinds))
			: w.Text("WIKI_TRAIT_NOT_EARNED_LEAD", "No battle earns it: commanders have it as their history gives it. ")));
		string have = holders switch
		{
			0 => w.Text("WIKI_TRAIT_HELD_NONE", "No commander has it now"),
			1 => w.Text("WIKI_TRAIT_HELD_ONE", "One commander has it now"),
			_ => w.Text("WIKI_TRAIT_HELD", "$N$ have it now", ("N", CWikiWords.Capital(w.Counted(holders, "WIKI_N_COMMANDERS", "commander", "commanders")))),
		};
		page.Lead.AddRange(Plain(earned > 0
			? w.Text("WIKI_TRAIT_HELD_EARNED_SINCE", "$HAVE$, and it has been earned $TIMES$ since $START$.", ("HAVE", have), ("TIMES", w.Times(earned)), ("START", w.Date(r.Began)))
			: have + "."));
	}

	/// <summary>What it does, a bullet an effect, as the trait's tooltip words it; a figure the game leaves unlabelled named here.</summary>
	private static void AddEffects(CWikiRecord r, CWikiPage page, CTrait trait)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SECTION_EFFECTS", "Effects"));
		if (trait.Effects.Count == 0)
		{
			section.Text(Plain(w.Text("WIKI_TRAIT_NO_EFFECTS", "It has no effects.")));
			page.Sections.Add(section);
			return;
		}
		var list = new CWikiList();
		list.Items.AddRange(Effects(w, trait).Select(Plain));
		section.Blocks.Add(new CWikiBlock { List = list });
		page.Sections.Add(section);
	}

	/// <summary>
	/// What it does, a line an effect, as the trait's tooltip in the window a leader is chosen in words it, without its
	/// colours: "Attack bonus in terrain Desert +10%". A figure the game leaves unlabelled - paradrop mission, terrain
	/// defence - is labelled here.
	/// </summary>
	public static List<string> Effects(CWikiWords w, CTrait trait)
	{
		var lines = new List<string>();
		foreach (CTraitEffect effect in trait.Effects)
		{
			string line = CWikiRecord.Clean(CLeaderWindowTooltips.Effect(w.Game, effect, out bool labelled));
			if (!labelled)
			{
				string label = effect.Kind == ETraitEffect.TerrainDefence
					? w.Text("WIKI_TRAIT_TERRAIN_DEFENCE", "Defence bonus in terrain $TYPE$", ("TYPE", w.Game(effect.Terrain)))
					: w.Text("WIKI_TRAIT_PARADROP_MISSION", "Paradrop mission");
				line = label + " " + line;
			}
			lines.Add(line);
		}
		return lines;
	}

	/// <summary>How a battle earns it: each definition a sentence, and how the hours are counted (<c>leaders.md</c>, section 11).</summary>
	private static void AddEarning(CWikiRecord r, CWikiPage page, List<CGainableTrait> gainable)
	{
		if (gainable.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SECTION_EARNED_IN_BATTLE", "Earned in battle"));
		if (gainable.Count == 1)
		{
			section.Text(CWikiTraitEarning.Says(r, gainable[0]));
		}
		else
		{
			var list = new CWikiList();
			list.Items.AddRange(gainable.Select(g => CWikiTraitEarning.Says(r, g)));
			section.Blocks.Add(new CWikiBlock { List = list });
		}
		section.Explain(w.Text("WIKI_NOTE_TRAIT_EARNING",
			"Each hour a commander's units fight in such a battle is banked. When a unit leaves the battle, or the battle ends, his hours count towards the trait where the condition then holds - as a share of the hours wanted - and are spent either way. A commander given another unit loses the hours banked. Only commanders of its services earn it."));
		page.Sections.Add(section);
	}

	/// <summary>The commanders who have it now: a sortable table, the most skilled first.</summary>
	private static void AddHolders(CWikiRecord r, CWikiPage page, CTrait trait, List<CLeader> holders, List<int> earned)
	{
		if (holders.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable table = r.T("leader_trait");
		var when = new Dictionary<int, long>();
		foreach (int row in earned)
		{
			when.TryAdd(table[row, CWikiRecord.C(table, "leader")], table.Hours[row]);
		}
		// When each earned it, only where one of them did in this playthrough.
		bool dated = holders.Any(l => when.ContainsKey(l.Id));
		// The service, only where they are of more than one.
		bool services = holders.Select(l => l.Type).Distinct().Count() > 1;
		var grid = new CWikiTable { Sortable = true, Cap = 15 };
		grid.Columns.AddRange(new[] { (w.Text("WIKI_COL_COMMANDER", "Commander"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false) });
		if (services)
		{
			grid.Columns.Add((w.Text("WIKI_COL_SERVICE", "Service"), false));
		}
		grid.Columns.AddRange(new[] { (w.Text("WIKI_COL_RANK", "Rank"), false), (w.Text("WIKI_COL_SKILL", "Skill"), true) });
		if (dated)
		{
			grid.Columns.Add((w.Text("WIKI_COL_EARNED", "Earned"), false));
		}
		// The most skilled first, then the highest ranked, then by name.
		foreach (CLeader leader in holders.OrderByDescending(l => l.Skill).ThenByDescending(l => l.Rank).ThenBy(l => r.Leader(l.Id), StringComparer.InvariantCulture))
		{
			string tag = CWikiAsOf.LeaderCountry(r, leader);
			string service = CWikiWords.Capital(CWikiWarPage.Service(w, leader.Type));
			var cells = new List<List<CWikiRun>> { Leader(r, leader.Id), Country(r, tag) };
			var keys = new List<IComparable> { r.Leader(leader.Id), tag.Length > 0 ? r.Country(tag) : "" };
			if (services)
			{
				cells.Add(Plain(service));
				keys.Add(service);
			}
			cells.AddRange(new[] { Plain(CLeaderTooltip.RankName(w.Game, leader)), Plain(leader.Skill.ToString(System.Globalization.CultureInfo.InvariantCulture)) });
			keys.AddRange(new IComparable[] { leader.Rank, leader.Skill });
			if (dated)
			{
				bool his = when.TryGetValue(leader.Id, out long hour);
				cells.Add(his ? Plain(w.ShortDate(hour)) : new() { new CWikiRun("–", Muted: true) });
				keys.Add(his ? hour : long.MaxValue);
			}
			grid.Rows.Add((cells, false));
			grid.Keys.Add(keys.ToArray());
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_TRAIT_HOLDERS", "Commanders with it"));
		section.Blocks.Add(new CWikiBlock { Table = grid });
		page.Sections.Add(section);
	}

	/// <summary>When it was earned in this playthrough, a timeline under each year: the commander's country and name.</summary>
	private static void AddEarned(CWikiRecord r, CWikiPage page, List<int> earned)
	{
		if (earned.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable table = r.T("leader_trait");
		var section = new CWikiSection(w.Text("WIKI_SECTION_TRAIT_EARNED_SINCE", "Earned since $START$", ("START", w.Date(r.Began))));
		var years = earned.GroupBy(row => CWikiRecord.DateOf(table.Hours[row]).Year).ToList();
		foreach (var year in years)
		{
			var timeline = new CWikiTimeline();
			foreach (int row in year)
			{
				int leader = table[row, CWikiRecord.C(table, "leader")];
				string tag = CWikiAsOf.LeaderCountry(r, leader);
				// The battle it was earned in, where the record ties it to one (CWikiTraitBattle).
				var how = CWikiTraitBattle.In(r, leader, r.Text(table[row, CWikiRecord.C(table, "trait")]), table.Hours[row]);
				timeline.Entries.Add(new CWikiEntry(CWikiWords.DayMonth(w, table.Hours[row]), tag.Length > 0 ? Join(Country(r, tag), Plain(": "), Leader(r, leader), how) : Join(Leader(r, leader), how)));
			}
			var fold = new CWikiFold
			{
				Label = year.Key.ToString(System.Globalization.CultureInfo.InvariantCulture),
				Count = w.Counted(timeline.Entries.Count, "WIKI_N_ENTRIES", "entry", "entries"),
				Open = earned.Count <= AllOpen || year == years[^1],
				Link = CWikiAddress.OfYear(year.Key),
			};
			fold.Blocks.Add(new CWikiBlock { Timeline = timeline });
			section.Blocks.Add(new CWikiBlock { Fold = fold });
		}
		page.Sections.Add(section);
	}

	/// <summary>The most entries told with every year open; more, and only the last year is.</summary>
	private const int AllOpen = 80;
}
