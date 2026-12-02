using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A list of battles, a table its reader sorts by any heading (<c>docs/mechanics/wiki.md</c>, section 4): every battle of
/// a war (<c>wiki://battles/war-5</c>) or of a campaign (<c>wiki://battles/campaign-2206</c>) - when it began, how long it
/// lasted, its kind and place, its sides, its victor, the men lost on land and its engagements.
/// </summary>
public static class CWikiBattlesPage
{
	public static CWikiPage? Build(CWikiRecord r, string id)
	{
		CWikiWords w = r.Words;
		List<int> battles;
		string title;
		List<CWikiRun> from;
		if (id.StartsWith("war-", StringComparison.Ordinal) && int.TryParse(id[4..], out int war) && war >= 1 && war <= r.State.Wars.Count)
		{
			CPlaythroughTable ended = r.T("battle_ended");
			battles = ended.Where(CWikiRecord.C(ended, "war"), war).Select(row => r.BattleOf(ended[row, CWikiRecord.C(ended, "battle")])).Distinct().ToList();
			title = w.Text("WIKI_BATTLES_OF", "Battles of the $NAME$", ("NAME", r.WarName(war)));
			from = Join(Plain(w.Text("WIKI_LIST_PART_OF", "A list of the battles of the ")), War(r, war));
		}
		else if (id.StartsWith("campaign-", StringComparison.Ordinal) && int.TryParse(id[9..], out int campaign) && r.Campaign(campaign) is { } c)
		{
			battles = c.Battles;
			title = w.Text("WIKI_BATTLES_OF_CAMPAIGN", "Battles of the $NAME$", ("NAME", c.Display));
			from = Join(Plain(w.Text("WIKI_LIST_PART_OF", "A list of the battles of the ")), CampaignLink(r, c));
		}
		else
		{
			return null;
		}
		CPlaythroughTable units = r.T("battle_unit");
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Battles, id), title)
		{
			Kind = w.Text("WIKI_KIND_LIST", "List"),
			From = from,
			InfoboxTitle = title,
		};
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = Plain(CWikiWords.Figure(battles.Count)) });
		foreach (var kind in battles.GroupBy(b => r.Eng(b).Kind).OrderByDescending(g => g.Count()))
		{
			page.Infobox.Add(new CWikiInfoRow { Label = CWikiWords.Capital(CWikiWarPage.KindName(w, kind.Key)), Value = Plain(CWikiWords.Figure(kind.Count())) });
		}
		page.Lead.AddRange(Plain(w.Text("WIKI_BATTLES_LEAD", "Every battle of it. Engagements at one place no more than a week apart - a month at a city - count as one battle.")));

		var table = new CWikiTable { Sortable = true };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_BEGAN", "Began"), false), (w.Text("WIKI_COL_DAYS", "Days"), true),
			(w.Text("WIKI_COL_KIND", "Kind"), false), (w.Text("WIKI_COL_ATTACKERS", "Attackers"), false), (w.Text("WIKI_COL_DEFENDERS", "Defenders"), false),
			(w.Text("WIKI_COL_VICTOR", "Victor"), false), (w.Text("WIKI_COL_MEN_LOST", "Men lost"), true), (w.Text("WIKI_COL_ENGAGEMENTS", "Engagements"), true) });
		foreach (int battle in battles.OrderBy(b => r.Eng(b).Start))
		{
			var list = r.EngagementsOf(battle);
			var first = r.Eng(list[0]);
			long end = r.BattleEnd(battle);
			long days = (end - first.Start + 23) / 24;
			int victor = r.Victor(battle);
			string attackers = r.CampCountries(battle, 1).FirstOrDefault() ?? "", defenders = r.CampCountries(battle, 2).FirstOrDefault() ?? "";
			long men = first.Kind == ECombatKind.Land
				? list.Sum(n => units.Where(CWikiRecord.C(units, "battle"), n).Sum(row => CWikiRecord.Men(units[row, CWikiRecord.C(units, "strength_lost")]))) : 0;
			string victorName = victor == 1 ? r.Adjective(attackers) : victor == 2 ? r.Adjective(defenders) : "–";
			table.Rows.Add((new List<List<CWikiRun>>
			{
				Battle(r, battle), Plain(w.Date(first.Start)), Plain(days.ToString()), Plain(CWikiWarPage.KindName(w, first.Kind)),
				Country(r, attackers), Country(r, defenders), Plain(victorName), Plain(first.Kind == ECombatKind.Land ? CWikiWords.Figure(men) : "–"),
				Plain(list.Count.ToString()),
			}, false));
			table.Keys.Add(new IComparable[] { r.BattleName(battle), first.Start, days, CWikiWarPage.KindName(w, first.Kind), r.Country(attackers), r.Country(defenders),
				victorName, men, list.Count });
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
		section.Blocks.Add(new CWikiBlock { Table = table, Note = w.Text("WIKI_NOTE_MEN_LAND", "Men lost in land battles only: a point of a brigade's strength is a hundred men.") });
		page.Sections.Add(section);
		return page;
	}

	/// <summary>
	/// The bloodiest battles of a war or a campaign, a section of their body as both have it: each with its dates, its
	/// victor and the men lost, and a link to the list of every battle.
	/// </summary>
	public static CWikiSection MajorBattles(CWikiRecord r, IEnumerable<int> battles, CWikiAddress all, int count)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SECTION_MAJOR_BATTLES", "Major battles"));
		section.Text(Join(Plain(w.Text("WIKI_MAJOR_LEAD", "The bloodiest battles on land; ")),
			new List<CWikiRun> { new(w.Text("WIKI_ALL_BATTLES", "all $N$ battles", ("N", CWikiWords.Figure(count))), all) },
			Plain(w.Text("WIKI_IN_A_LIST", " are in a list of their own."))));
		var table = new CWikiTable();
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false),
			(w.Text("WIKI_COL_VICTOR", "Victor"), false), (w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) });
		foreach (int battle in battles.Where(b => r.Eng(b).Kind == ECombatKind.Land).OrderByDescending(r.LandMenLost).Take(10))
		{
			table.Rows.Add((new List<List<CWikiRun>> { Battle(r, battle), Plain(w.Span(r.Eng(battle).Start, r.BattleEnd(battle))),
				Plain(VictorName(r, battle)), Plain(CWikiWords.Figure(r.LandMenLost(battle))) }, false));
		}
		section.Blocks.Add(new CWikiBlock { Table = table });
		return section;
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
}
