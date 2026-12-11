using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A list of battles (<c>docs/mechanics/wiki.md</c>, section 4): every battle of a war (<c>wiki://battles/war-5</c>) or of a
/// campaign (<c>wiki://battles/campaign-2206</c>), a table for each kind its reader sorts by any heading - when it began,
/// how long it lasted, its sides, its victor and what it cost: men on land, ships at sea, air strength in the air.
/// </summary>
public static class CWikiBattlesPage
{
	/// <summary>How many rows of a kind's table are drawn before "Show all".</summary>
	private const int Shown = 25;

	public static CWikiPage? Build(CWikiRecord r, string id) => Build(r, id, null);

	public static CWikiPage? Build(CWikiRecord r, string id, CWikiAccess? access)
	{
		CWikiWords w = r.Words;
		List<int> battles;
		string title;
		List<CWikiRun> from, name;
		if (id.StartsWith("war-", StringComparison.Ordinal) && int.TryParse(id[4..], out int war) && war >= 1 && war <= r.State.Wars.Count && CWikiAsOf.WarBegun(r, war))
		{
			battles = r.EngagementsOfWar(war).Select(r.BattleOf).Distinct().ToList();
			title = w.Text("WIKI_BATTLES_OF", "Battles of the $NAME$", ("NAME", r.WarName(war)));
			from = Join(Plain(w.Text("WIKI_LIST_PART_OF", "A list of the battles of the ")), War(r, war));
			name = War(r, war);
		}
		else if (id.StartsWith("campaign-", StringComparison.Ordinal) && int.TryParse(id[9..], out int campaign) && r.CampaignAt(campaign) is { } c)
		{
			if (access is { FullAccess: false } && !access.IsCampaignVisible(c.Id))
			{
				return null;
			}
			// A campaign's id from before campaigns were grouped by place: the list of the campaign that holds that battle now.
			id = $"campaign-{c.Id}";
			battles = c.AllBattles.ToList();
			title = w.Text("WIKI_BATTLES_OF_CAMPAIGN", "Battles of the $NAME$", ("NAME", c.Display));
			from = Join(Plain(w.Text("WIKI_LIST_PART_OF", "A list of the battles of the ")), CampaignLink(r, c));
			name = CampaignLink(r, c);
		}
		else if (id.StartsWith("campaign-", StringComparison.Ordinal) && int.TryParse(id[9..], out int former) && CWikiFormerCampaigns.WarOf(r, former) is > 0 and int itsWar)
		{
			// One whose battle no listed campaign holds now: its war's list.
			return Build(r, $"war-{itsWar}", access);
		}
		else
		{
			return null;
		}
		if (access is { FullAccess: false })
		{
			battles = battles.Where(access.IsBattleVisible).ToList();
		}
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Battles, id), title)
		{
			Kind = w.Text("WIKI_KIND_LIST", "List"),
			From = from,
			InfoboxTitle = title,
		};
		var kinds = battles.GroupBy(b => r.Eng(b).Kind).OrderBy(g => g.Key == ECombatKind.Land ? 0 : g.Key == ECombatKind.Naval ? 1 : 2).ThenByDescending(g => g.Count()).ToList();
		int engagements = battles.Sum(b => r.EngagementsOf(b).Count);
		long men = CWikiRecord.Men(battles.Where(b => (access?.BattleAccess(b) ?? EWikiBattleAccess.Full) == EWikiBattleAccess.Full).Sum(r.LandStrengthLost));
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = Plain(kinds.Count == 1
			? w.Text("WIKI_N_ALL_KIND", "$N$ (all $KIND$)", ("N", CWikiWords.Figure(battles.Count)), ("KIND", KindPlace(w, kinds[0].Key)))
			: CWikiWords.Figure(battles.Count)) });
		if (kinds.Count > 1)
		{
			foreach (var kind in kinds)
			{
				page.Infobox.Add(new CWikiInfoRow { Label = KindHeading(w, kind.Key), Value = Plain(CWikiWords.Figure(kind.Count())) });
			}
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ENGAGEMENTS", "Engagements"), Value = Plain(CWikiWords.Figure(engagements)) });
		if (men > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_MEN_LOST_LAND", "Men lost on land"), Value = Plain(CWikiWords.Figure(men)) });
		}
		bool going = !battles.All(r.BattleOver);
		long first = battles.Count == 0 ? 0 : battles.Min(b => r.Eng(b).Start), last = battles.Count == 0 ? 0 : battles.Max(r.BattleEnd);
		// A war whose battles went to an earlier war says where they are counted, not that none was fought.
		List<CWikiRun> elsewhere = battles.Count == 0 && id.StartsWith("war-", StringComparison.Ordinal) && int.TryParse(id[4..], out int of)
			? CWikiWarPage.CountedElsewhere(r, of, none: true) : new List<CWikiRun>();
		page.Lead.AddRange(battles.Count == 0 && elsewhere.Count > 0 ? Join(elsewhere, Plain(" "))
			: battles.Count == 0
			? w.Runs("WIKI_BATTLES_LEAD_NONE", "No battle of the $NAME$ has been fought yet.", ("NAME", name))
			: w.Runs(going ? "WIKI_BATTLES_LEAD_GOING" : "WIKI_BATTLES_LEAD_EVERY", going ? "Every battle of the $NAME$, $N$ in all, since $FROM$." : "Every battle of the $NAME$, $N$ in all, from $FROM$ to $TO$.",
				("NAME", name), ("N", Plain(w.Count(battles.Count))), ("FROM", Plain(w.Date(first))), ("TO", Plain(w.Date(last)))));
		// How engagements are told apart as battles, a paragraph of its own under the lead: CWikiRecord's rule - one place and
		// one kind, the next begun no more than SameBattleHours after the last there ended, SameCityBattleHours at a city
		// (IsCity) on land within a battle's first LongBattleHours, and a land battle ended where its ground changed hands.
		if (battles.Count > 0)
		{
			var grouped = new CWikiSection("");
			grouped.Text(Plain(w.Text("WIKI_BATTLES_GROUPED",
				"Engagements are grouped together in one battle when they take place in one place and no more than one week apart (one month for cities, in a battle's first 90 days); a battle on land ends where its ground changes hands.")));
			page.Sections.Add(grouped);
		}

		// The ships each engagement sank, for the naval battles' column.
		CPlaythroughTable sunk = r.T("ship_sunk"), units = r.T("battle_unit");
		var sunkIn = new Dictionary<int, int>();
		for (int row = 0; row < sunk.Count; row++)
		{
			int n = sunk[row, CWikiRecord.C(sunk, "battle")];
			sunkIn[n] = sunkIn.GetValueOrDefault(n) + 1;
		}
		// What a battle cost, in its kind's terms: ships at sea, the troops' men under ground attack, air strength in the air.
		long Cost(int battle, ECombatKind kind)
		{
			IReadOnlyList<int> list = r.EngagementsOf(battle);
			switch (kind)
			{
				case ECombatKind.Land:
					return r.LandMenLost(battle);
				case ECombatKind.Naval or ECombatKind.NavalBombing:
					return list.Sum(n => (long)sunkIn.GetValueOrDefault(n));
			}
			var lost = list.SelectMany(n => units.Where(CWikiRecord.C(units, "battle"), n).Select(row => (Unit: units[row, CWikiRecord.C(units, "unit")], Lost: (long)units[row, CWikiRecord.C(units, "strength_lost")]))
				.Concat(r.OpenLosses(n).Select(o => (o.Unit, o.Lost))));
			return kind == ECombatKind.LandBombing
				? CWikiRecord.Men(lost.Where(x => r.UnitKind(x.Unit) is not (EUnitKind.Air or EUnitKind.Navy)).Sum(x => x.Lost))
				: lost.Where(x => r.UnitKind(x.Unit) == EUnitKind.Air).Sum(x => x.Lost) / 1000;
		}
		foreach (var kind in kinds)
		{
			var table = new CWikiTable { Sortable = true, Cap = Shown };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_BEGAN", "Began"), false), (w.Text("WIKI_COL_DAYS", "Days"), true),
				(w.Text("WIKI_COL_ATTACKER", "Attacker"), false), (w.Text("WIKI_COL_DEFENDER", "Defender"), false), (w.Text("WIKI_COL_VICTOR", "Victor"), false),
				(CostHeading(w, kind.Key), true) });
			foreach (int battle in kind.OrderBy(b => r.Eng(b).Start))
			{
				var start = r.Eng(battle).Start;
				long days = r.BattleDays(battle);
				string attacker = r.CampCountries(battle, 1).FirstOrDefault() ?? "", defender = r.CampCountries(battle, 2).FirstOrDefault() ?? "";
				int victor = r.Victor(battle);
				string won = victor == 0 ? VictorName(r, battle) : r.Country(victor == 1 ? attacker : defender);
				(long sortCost, string costText) = DisplayedCost(r, battle, Cost(battle, kind.Key), access);
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Battle(r, battle), Plain(w.ShortDate(start)), Plain(CWikiWords.Figure(days)), CWikiWarPage.FlagCell(r, attacker), CWikiWarPage.FlagCell(r, defender),
					victor == 0 ? Plain(won) : CWikiWarPage.FlagCell(r, victor == 1 ? attacker : defender), Plain(costText),
				}, false));
				table.Keys.Add(new IComparable[] { r.BattleName(battle), start, days, r.Country(attacker), r.Country(defender), won, sortCost });
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_KIND_COUNT", "$KIND$ ($N$)", ("KIND", KindHeading(w, kind.Key)), ("N", CWikiWords.Figure(kind.Count()))));
			section.Blocks.Add(new CWikiBlock { Table = table, Hint = kind.Key == ECombatKind.Land
				? w.Text("WIKI_NOTE_MEN_LAND", "Men lost in land battles only: a point of a brigade's strength is a hundred men.") : null });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>Battles of a kind, as a heading names them: "Land battles", "Ground attacks".</summary>
	public static string KindHeading(CWikiWords w, ECombatKind kind) => kind switch
	{
		ECombatKind.Land => w.Text("WIKI_KINDS_LAND", "Land battles"),
		ECombatKind.Naval => w.Text("WIKI_KINDS_NAVAL", "Naval battles"),
		ECombatKind.Air => w.Text("WIKI_KINDS_AIR", "Air battles"),
		ECombatKind.GroundBombing => w.Text("WIKI_KINDS_BOMBING", "Bombing raids"),
		ECombatKind.LandBombing => w.Text("WIKI_KINDS_GROUND_ATTACK", "Ground attacks"),
		_ => w.Text("WIKI_KINDS_NAVAL_BOMBING", "Attacks on shipping"),
	};

	/// <summary>Where battles of a kind were fought, after "all": "on land", "at sea", "in the air".</summary>
	private static string KindPlace(CWikiWords w, ECombatKind kind) => kind switch
	{
		ECombatKind.Land => w.Text("WIKI_ON_LAND", "on land"),
		ECombatKind.Naval => w.Text("WIKI_AT_SEA", "at sea"),
		_ => w.Text("WIKI_IN_THE_AIR", "in the air"),
	};

	/// <summary>What a kind of battle's cost is counted in, a column's heading.</summary>
	private static string CostHeading(CWikiWords w, ECombatKind kind) => kind switch
	{
		ECombatKind.Land or ECombatKind.LandBombing => w.Text("WIKI_COL_MEN_LOST", "Men lost"),
		ECombatKind.Naval or ECombatKind.NavalBombing => w.Text("WIKI_COL_SHIPS_SUNK", "Ships sunk"),
		_ => w.Text("WIKI_COL_AIR_LOST", "Air strength lost"),
	};

	/// <summary>
	/// The bloodiest battles of a war or a campaign, a section of their body as both have it: each with its dates, its
	/// victor and the men lost, and a link to the list of every battle. Null where no battle on land cost a man.
	/// </summary>
	public static CWikiSection? MajorBattles(CWikiRecord r, IEnumerable<int> battles, CWikiAddress all, int count, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		var visible = access is { FullAccess: false } ? battles.Where(access.IsBattleVisible) : battles;
		List<int> bloodiest = visible
			.Where(b => r.Eng(b).Kind == ECombatKind.Land)
			.Select(b => (Battle: b, Key: DisplayedCost(r, b, r.LandMenLost(b), access).SortKey, Mode: access?.BattleAccess(b) ?? EWikiBattleAccess.Full))
			.Where(x => x.Key > 0 || x.Mode == EWikiBattleAccess.PublicSummary)
			.OrderByDescending(x => x.Key)
			.ThenByDescending(x => r.EngagementsOf(x.Battle).Count)
			.Take(10)
			.Select(x => x.Battle)
			.ToList();
		if (bloodiest.Count == 0)
		{
			return null;
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_MAJOR_BATTLES", "Major battles"));
		section.Text(Join(Plain(w.Text("WIKI_MAJOR_LEAD", "The bloodiest battles on land; ")),
			new List<CWikiRun> { new(w.Text("WIKI_ALL_BATTLES", "all $N$ battles", ("N", CWikiWords.Figure(count))), all) },
			Plain(w.Text("WIKI_IN_A_LIST", " are in a list of their own."))));
		section.Blocks.Add(new CWikiBlock { Table = BattleTable(r, bloodiest, access) });
		return section;
	}

	/// <summary>Battles in a table as a war's major battles are: its name, dates, victor - flag and country - and men lost.</summary>
	public static CWikiTable BattleTable(CWikiRecord r, IEnumerable<int> battles, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		var table = new CWikiTable();
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false),
			(w.Text("WIKI_COL_VICTOR", "Victor"), false), (w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) });
		foreach (int battle in battles)
		{
			string costText = r.LossesOpen(battle) ? "–" : DisplayedCost(r, battle, r.LandMenLost(battle), access).Text;
			table.Rows.Add((new List<List<CWikiRun>> { Battle(r, battle), Plain(r.BattleDates(battle)), VictorCell(r, battle), Plain(costText) }, false));
		}
		return table;
	}

	/// <summary>A battle's displayed loss figure and sort key under <paramref name="access"/>.</summary>
	public static (long SortKey, string Text) DisplayedCost(CWikiRecord r, int battle, long trueCost, CWikiAccess? access)
	{
		EWikiBattleAccess mode = access?.BattleAccess(battle) ?? EWikiBattleAccess.Full;
		if (mode == EWikiBattleAccess.Full || access is null || access.FullAccess)
		{
			return (trueCost, trueCost == 0 ? "–" : CWikiWords.Figure(trueCost));
		}
		if (mode == EWikiBattleAccess.PublicSummary)
		{
			return (-1L, "?");
		}
		List<string> c1 = r.CampCountries(battle, 1), c2 = r.CampCountries(battle, 2);
		string enemyLead = c1.Any(access.IsAllied) ? (c2.FirstOrDefault() ?? "") : (c1.FirstOrDefault() ?? "");
		long? est = access.EstimatedFigure(enemyLead, trueCost, battle + 1000);
		return est is long v ? (v, "~" + CWikiWords.Figure(v)) : (-1L, "?");
	}

	/// <summary>A battle's victor as a table names it: the winning camp's adjective, else inconclusive or ongoing.</summary>
	public static string VictorName(CWikiRecord r, int battle)
	{
		int victor = r.Victor(battle);
		return victor != 0 ? r.Adjective(r.CampCountries(battle, victor).FirstOrDefault() ?? "")
			: r.BattleOver(battle) ? r.Words.Text("WIKI_INCONCLUSIVE", "Inconclusive") : r.Words.Text("WIKI_ONGOING_CAP", "Ongoing");
	}

	/// <summary>A link to a campaign's page.</summary>
	public static List<CWikiRun> CampaignLink(CWikiRecord r, CWikiCampaign c) =>
		new() { new CWikiRun(c.Display, new CWikiAddress(EWikiKind.Campaign, c.Id.ToString())) };

	/// <summary>
	/// A battle's victor in a table's cell: the winning camp's first country, its flag and name - where both camps are
	/// "Chinese", the adjective says nothing - else inconclusive or ongoing.
	/// </summary>
	public static List<CWikiRun> VictorCell(CWikiRecord r, int battle)
	{
		int victor = r.Victor(battle);
		return victor != 0 ? Country(r, r.CampCountries(battle, victor).FirstOrDefault() ?? "") : Plain(VictorName(r, battle));
	}
}
