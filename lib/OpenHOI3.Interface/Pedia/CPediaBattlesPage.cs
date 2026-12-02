using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A list of battles, a table its reader sorts by any heading (<c>docs/mechanics/pedia.md</c>, section 4): every battle of
/// a war (<c>ohp://battles/war-5</c>) or of a campaign (<c>ohp://battles/campaign-2206</c>) - when it began, how long it
/// lasted, its kind and place, its sides, its victor, the men lost on land and its engagements.
/// </summary>
public static class CPediaBattlesPage
{
	public static CPediaPage? Build(CPediaRecord r, string id)
	{
		CPediaWords w = r.Words;
		List<int> battles;
		string title;
		List<CPediaRun> from;
		if (id.StartsWith("war-", StringComparison.Ordinal) && int.TryParse(id[4..], out int war) && war >= 1 && war <= r.State.Wars.Count)
		{
			CPlaythroughTable ended = r.T("battle_ended");
			battles = ended.Where(CPediaRecord.C(ended, "war"), war).Select(row => r.BattleOf(ended[row, CPediaRecord.C(ended, "battle")])).Distinct().ToList();
			title = w.Text("OHP_BATTLES_OF", "Battles of the $NAME$", ("NAME", r.WarName(war)));
			from = Join(Plain(w.Text("OHP_LIST_PART_OF", "A list of the battles of the ")), War(r, war));
		}
		else if (id.StartsWith("campaign-", StringComparison.Ordinal) && int.TryParse(id[9..], out int campaign) && r.Campaign(campaign) is { } c)
		{
			battles = c.Battles;
			title = w.Text("OHP_BATTLES_OF_CAMPAIGN", "Battles of the $NAME$", ("NAME", c.Display));
			from = Join(Plain(w.Text("OHP_LIST_PART_OF", "A list of the battles of the ")), CampaignLink(r, c));
		}
		else
		{
			return null;
		}
		CPlaythroughTable units = r.T("battle_unit");
		var page = new CPediaPage(new CPediaAddress(EPediaKind.Battles, id), title)
		{
			Kind = w.Text("OHP_KIND_LIST", "List"),
			From = from,
			InfoboxTitle = title,
		};
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_BATTLES", "Battles"), Value = Plain(CPediaWords.Figure(battles.Count)) });
		foreach (var kind in battles.GroupBy(b => r.Eng(b).Kind).OrderByDescending(g => g.Count()))
		{
			page.Infobox.Add(new CPediaInfoRow { Label = CPediaWords.Capital(CPediaWarPage.KindName(w, kind.Key)), Value = Plain(CPediaWords.Figure(kind.Count())) });
		}
		page.Lead.AddRange(Plain(w.Text("OHP_BATTLES_LEAD", "Every battle of it. Engagements at one place no more than a week apart - a month at a city - count as one battle.")));

		var table = new CPediaTable { Sortable = true };
		table.Columns.AddRange(new[] { (w.Text("OHP_COL_BATTLE", "Battle"), false), (w.Text("OHP_COL_BEGAN", "Began"), false), (w.Text("OHP_COL_DAYS", "Days"), true),
			(w.Text("OHP_COL_KIND", "Kind"), false), (w.Text("OHP_COL_ATTACKERS", "Attackers"), false), (w.Text("OHP_COL_DEFENDERS", "Defenders"), false),
			(w.Text("OHP_COL_VICTOR", "Victor"), false), (w.Text("OHP_COL_MEN_LOST", "Men lost"), true), (w.Text("OHP_COL_ENGAGEMENTS", "Engagements"), true) });
		foreach (int battle in battles.OrderBy(b => r.Eng(b).Start))
		{
			var list = r.EngagementsOf(battle);
			var first = r.Eng(list[0]);
			long end = r.BattleEnd(battle);
			long days = (end - first.Start + 23) / 24;
			int victor = r.Victor(battle);
			string attackers = r.CampCountries(battle, 1).FirstOrDefault() ?? "", defenders = r.CampCountries(battle, 2).FirstOrDefault() ?? "";
			long men = first.Kind == ECombatKind.Land
				? list.Sum(n => units.Where(CPediaRecord.C(units, "battle"), n).Sum(row => CPediaRecord.Men(units[row, CPediaRecord.C(units, "strength_lost")]))) : 0;
			string victorName = victor == 1 ? r.Adjective(attackers) : victor == 2 ? r.Adjective(defenders) : "–";
			table.Rows.Add((new List<List<CPediaRun>>
			{
				Battle(r, battle), Plain(w.Date(first.Start)), Plain(days.ToString()), Plain(CPediaWarPage.KindName(w, first.Kind)),
				Country(r, attackers), Country(r, defenders), Plain(victorName), Plain(first.Kind == ECombatKind.Land ? CPediaWords.Figure(men) : "–"),
				Plain(list.Count.ToString()),
			}, false));
			table.Keys.Add(new IComparable[] { r.BattleName(battle), first.Start, days, CPediaWarPage.KindName(w, first.Kind), r.Country(attackers), r.Country(defenders),
				victorName, men, list.Count });
		}
		var section = new CPediaSection(w.Text("OHP_SECTION_BATTLES", "Battles"));
		section.Blocks.Add(new CPediaBlock { Table = table, Note = w.Text("OHP_NOTE_MEN_LAND", "Men lost in land battles only: a point of a brigade's strength is a hundred men.") });
		page.Sections.Add(section);
		return page;
	}

	/// <summary>
	/// The bloodiest battles of a war or a campaign, a section of their body as both have it: each with its dates, its
	/// victor and the men lost, and a link to the list of every battle.
	/// </summary>
	public static CPediaSection MajorBattles(CPediaRecord r, IEnumerable<int> battles, CPediaAddress all, int count)
	{
		CPediaWords w = r.Words;
		var section = new CPediaSection(w.Text("OHP_SECTION_MAJOR_BATTLES", "Major battles"));
		section.Text(Join(Plain(w.Text("OHP_MAJOR_LEAD", "The bloodiest battles on land; ")),
			new List<CPediaRun> { new(w.Text("OHP_ALL_BATTLES", "all $N$ battles", ("N", CPediaWords.Figure(count))), all) },
			Plain(w.Text("OHP_IN_A_LIST", " are in a list of their own."))));
		var table = new CPediaTable();
		table.Columns.AddRange(new[] { (w.Text("OHP_COL_BATTLE", "Battle"), false), (w.Text("OHP_COL_DATES", "Dates"), false),
			(w.Text("OHP_COL_VICTOR", "Victor"), false), (w.Text("OHP_COL_MEN_LOST", "Men lost"), true) });
		foreach (int battle in battles.Where(b => r.Eng(b).Kind == ECombatKind.Land).OrderByDescending(r.LandMenLost).Take(10))
		{
			table.Rows.Add((new List<List<CPediaRun>> { Battle(r, battle), Plain(w.Span(r.Eng(battle).Start, r.BattleEnd(battle))),
				Plain(VictorName(r, battle)), Plain(CPediaWords.Figure(r.LandMenLost(battle))) }, false));
		}
		section.Blocks.Add(new CPediaBlock { Table = table });
		return section;
	}

	/// <summary>A battle's victor as a table names it: the winning camp's adjective, else inconclusive or ongoing.</summary>
	public static string VictorName(CPediaRecord r, int battle)
	{
		int victor = r.Victor(battle);
		return victor != 0 ? r.Adjective(r.CampCountries(battle, victor).FirstOrDefault() ?? "")
			: r.BattleOver(battle) ? r.Words.Text("OHP_INCONCLUSIVE", "Inconclusive") : r.Words.Text("OHP_ONGOING_CAP", "Ongoing");
	}

	/// <summary>A link to a campaign's page.</summary>
	public static List<CPediaRun> CampaignLink(CPediaRecord r, CPediaCampaign c) =>
		new() { new CPediaRun(c.Display, new CPediaAddress(EPediaKind.Campaign, c.Id.ToString())) };
}
