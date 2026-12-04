using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A unit's battle honours and its lineage (<c>docs/mechanics/wiki.md</c>, section 4, <i>Unit</i>): the battles its side
/// won that it fought in, named by place and year as a regiment's honours are, the ten in which its fire took most off the
/// enemy in bold; and its lineage in the terse form of a US Army lineage, each verb from one table of the record alone -
/// constituted (<c>unit_created</c>), assigned and relieved (<c>unit_parent</c>), redesignated (<c>unit_renamed</c>), passed
/// (<c>unit_owner</c>), and how it ended (<c>unit_removed</c>).
/// </summary>
public static class CWikiLineage
{
	/// <summary>How many honours are emblazoned at most - in bold - as a British regiment's colours carried ten of the war's.</summary>
	public const int Emblazoned = 10;

	private const long Week = 7 * CGameState.HoursPerDay;

	/// <summary>
	/// The headquarters a unit stood under at an hour: the last the record told it moved under by then - none where it was
	/// detached - else the one it was made under; 0 for none or for a unit not yet made.
	/// </summary>
	public static int ParentAt(CWikiRecord r, int unit, long hour)
	{
		CPlaythroughTable parents = r.T("unit_parent"), created = r.T("unit_created");
		int last = parents.Where(CWikiRecord.C(parents, "unit"), unit, 0, hour + 1).LastOrDefault(-1);
		if (last >= 0)
		{
			return parents[last, CWikiRecord.C(parents, "to")];
		}
		int made = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
		return made >= 0 && created.Hours[made] <= hour ? created[made, CWikiRecord.C(created, "parent")] : 0;
	}

	/// <summary>
	/// A unit's stays under each headquarters - made under it or moved under it, until moved away or gone (-1 still) - a
	/// stay of a week or more, a return to the same one within a week one stay, the AI's moves from day to day left out
	/// and the shaping of the record's first week too (<see cref="CWikiUnitPage.Passing"/>); in order.
	/// </summary>
	public static List<(int Headquarters, long From, long To)> Assignments(CWikiRecord r, int unit)
	{
		CPlaythroughTable parents = r.T("unit_parent"), created = r.T("unit_created"), removed = r.T("unit_removed");
		var raw = new List<(int Headquarters, long From, long To)>();
		int made = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
		int current = made >= 0 ? created[made, CWikiRecord.C(created, "parent")] : 0;
		long since = made >= 0 ? created.Hours[made] : 0;
		foreach (int row in parents.Where(CWikiRecord.C(parents, "unit"), unit))
		{
			int to = parents[row, CWikiRecord.C(parents, "to")];
			if (to == current)
			{
				continue;
			}
			if (current != 0)
			{
				raw.Add((current, since, parents.Hours[row]));
			}
			current = to;
			since = parents.Hours[row];
		}
		if (current != 0)
		{
			int gone = removed.Where(CWikiRecord.C(removed, "unit"), unit).FirstOrDefault(-1);
			raw.Add((current, since, gone >= 0 ? removed.Hours[gone] : -1));
		}
		// Back under the same within a week: one stay, the days between counted in it - whatever stood between was shorter
		// than a week, and is left out below. As a headquarters' subordinates are joined (CWikiUnitPage.Subordinates).
		var stays = new List<(int Headquarters, long From, long To)>();
		foreach (var group in raw.GroupBy(s => s.Headquarters))
		{
			var joined = new List<(int Headquarters, long From, long To)>();
			foreach (var stay in group)
			{
				if (joined.Count > 0 && joined[^1].To >= 0 && stay.From - joined[^1].To < Week)
				{
					joined[^1] = (stay.Headquarters, joined[^1].From, stay.To);
				}
				else
				{
					joined.Add(stay);
				}
			}
			stays.AddRange(joined.Where(s => (s.To < 0 || s.To - s.From >= Week) && !CWikiUnitPage.Passing(r, s.From, s.To)));
		}
		return stays.OrderBy(s => s.From).ThenBy(s => s.Headquarters).ToList();
	}

	/// <summary>
	/// Its battle honours: every battle over, won by its camp, that it fought in - named by its place and year, a place and
	/// year once, as an honour names it - by the war each was fought in; the ten in which its fire took most strength off the
	/// enemy in bold, as the honours emblazoned on a regiment's colours. None where it won none.
	/// </summary>
	public static void Honours(CWikiRecord r, CWikiPage page, int id)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit");
		// Each battle it fought in: its camp, and what its fire took off the enemy there in thousandths of strength - a land
		// battle's dealt kept a thousand times finer (CWikiRecord.Dealt).
		var fought = new Dictionary<int, (int Camp, long Dealt)>();
		foreach (int row in units.Where(CWikiRecord.C(units, "unit"), id))
		{
			int engagement = units[row, CWikiRecord.C(units, "battle")];
			if (!r.IsEngagement(engagement))
			{
				continue;
			}
			int battle = r.BattleOf(engagement);
			long dealt = units[row, CWikiRecord.C(units, "strength_dealt")];
			dealt = r.Eng(engagement).Kind == ECombatKind.Land ? CWikiRecord.Dealt(dealt) : dealt;
			int camp = r.Camp(engagement, units[row, CWikiRecord.C(units, "side")]);
			(int Camp, long Dealt) was = fought.GetValueOrDefault(battle, (camp, 0L));
			fought[battle] = (was.Camp, was.Dealt + dealt);
		}
		var won = fought.Where(p => p.Value.Camp is 1 or 2 && r.BattleOver(p.Key) && r.Victor(p.Key) == p.Value.Camp)
			.OrderBy(p => r.Eng(p.Key).Start).ThenBy(p => p.Key).ToList();
		if (won.Count == 0)
		{
			return;
		}
		// An honour a place and its years: "Pinerolo 1939", "Tobruk 1941–42".
		string Years(int battle)
		{
			int from = CWikiRecord.DateOf(r.Eng(battle).Start).Year, to = CWikiRecord.DateOf(r.BattleEnd(battle)).Year;
			return from == to ? from.ToString(CultureInfo.InvariantCulture) : $"{from}–{to % 100:00}";
		}
		var honours = won.GroupBy(p => (Place: r.Eng(p.Key).Province, Years: Years(p.Key)))
			.Select(g => (Name: w.Text("WIKI_HONOUR", "$PLACE$ $YEARS$", ("PLACE", r.Province(g.Key.Place)), ("YEARS", g.Key.Years)),
				Battle: g.First().Key, War: r.Eng(g.First().Key).War, Dealt: g.Sum(p => p.Value.Dealt), First: r.Eng(g.First().Key).Start))
			.ToList();
		var bold = honours.Where(h => h.Dealt > 0).OrderByDescending(h => h.Dealt).ThenBy(h => h.First).Take(Emblazoned).Select(h => h.Battle).ToHashSet();
		var section = new CWikiSection(w.Text("WIKI_SECTION_HONOURS", "Battle honours"));
		bool gone = r.T("unit_removed").Where(CWikiRecord.C(r.T("unit_removed"), "unit"), id).Count > 0;
		string count = w.Counted(honours.Count, "WIKI_N_HONOURS", "battle honour", "battle honours");
		section.Text(Plain(w.Text(gone ? "WIKI_HONOURS_LEAD_WAS" : "WIKI_HONOURS_LEAD", gone ? "The $NAME$ won $N$." : "The $NAME$ has won $N$.",
				("NAME", r.UnitName(id)), ("N", count))
			+ (bold.Count > 0 ? " " + w.Text("WIKI_HONOURS_IN_BOLD", "Honours in bold are emblazoned.") : "")));
		foreach (var war in honours.GroupBy(h => h.War).OrderBy(g => g.Min(h => h.First)))
		{
			var line = war.Key > 0 ? Join(War(r, war.Key), Plain(": ")) : Plain(w.Text("WIKI_HONOURS_NO_WAR", "Outside any war") + ": ");
			bool firstOne = true;
			foreach (var honour in war)
			{
				if (!firstOne)
				{
					line.Add(CWikiRun.Plain(", "));
				}
				firstOne = false;
				line.Add(new CWikiRun(honour.Name, new CWikiAddress(EWikiKind.Battle, honour.Battle.ToString(CultureInfo.InvariantCulture)), Bold: bold.Contains(honour.Battle)));
			}
			line.Add(CWikiRun.Plain("."));
			section.Text(line);
		}
		section.Blocks.Add(new CWikiBlock { Note = w.Text("WIKI_NOTE_HONOURS",
			"An honour is a battle over that its side won and it fought in, named by the place and the year; battles of one place in one year are one honour, linked to the first. In bold, at most ten: those in which its fire took most strength off the enemy, in points of strength whatever it hit.") });
		page.Sections.Add(section);
	}

	/// <summary>
	/// Its lineage, a line a step in the order they came, as a US Army lineage gives a unit's: constituted (or in service at
	/// the start), assigned to and relieved from its headquarters - stays of a week or more (<see cref="Assignments"/>) -
	/// redesignated, passed from one country to another, and how it ended. Each verb from one table of the record alone.
	/// </summary>
	public static void Lineage(CWikiRecord r, CWikiPage page, int id)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable created = r.T("unit_created"), removed = r.T("unit_removed"), renamed = r.T("unit_renamed"), owners = r.T("unit_owner");
		int made = created.Where(CWikiRecord.C(created, "unit"), id).FirstOrDefault(-1);
		if (made < 0)
		{
			return;
		}
		long madeAt = created.Hours[made];
		var lines = new List<(long Hour, int Order, List<CWikiRun> Runs)>();
		string firstName = r.Text(created[made, CWikiRecord.C(created, "name")]);
		firstName = firstName.Contains('§') ? CWikiRecord.Clean(firstName) : firstName;
		if (firstName.Length == 0)
		{
			firstName = r.UnitName(id);
		}
		int madeUnder = created[made, CWikiRecord.C(created, "parent")];
		List<CWikiRun> under = madeUnder != 0 ? Join(Plain(w.Text("WIKI_LINEAGE_UNDER", ", under the ")), Unit(r, madeUnder)) : new();
		int place = created[made, CWikiRecord.C(created, "province")];
		lines.Add((madeAt, 0, r.AtStart(madeAt)
			? r.BeganLate
				? w.Runs("WIKI_LINEAGE_AT_START_LATE", "In service as the chronicle began, as the $NAME$, at $PLACE$$UNDER$",
					("NAME", Plain(firstName)), ("PLACE", Province(r, place)), ("UNDER", under))
				: w.Runs("WIKI_LINEAGE_AT_START", "In service at the start of the game as the $NAME$, at $PLACE$$UNDER$",
					("NAME", Plain(firstName)), ("PLACE", Province(r, place)), ("UNDER", under))
			: w.Runs("WIKI_LINEAGE_CONSTITUTED", "Constituted $DATE$ at $PLACE$ as the $NAME$$UNDER$",
				("DATE", Plain(w.Date(madeAt))), ("PLACE", Province(r, place)), ("NAME", Plain(firstName)), ("UNDER", under))));
		var stays = Assignments(r, id);
		for (int i = 0; i < stays.Count; i++)
		{
			var stay = stays[i];
			// The stay it was made in is the line it was constituted in.
			if (!(i == 0 && stay.From == madeAt && stay.Headquarters == madeUnder))
			{
				lines.Add((stay.From, 1, w.Runs("WIKI_LINEAGE_ASSIGNED", "Assigned $DATE$ to the $HQ$", ("DATE", Plain(w.Date(stay.From))), ("HQ", Unit(r, stay.Headquarters)))));
			}
			// Relieved where it left for none it stayed a week under, or for none at all; a unit gone is told by its end.
			bool goneThen = removed.Where(CWikiRecord.C(removed, "unit"), id).Any(row => removed.Hours[row] == stay.To);
			if (stay.To >= 0 && !goneThen && (i + 1 >= stays.Count || stays[i + 1].From != stay.To))
			{
				lines.Add((stay.To, 1, w.Runs("WIKI_LINEAGE_RELIEVED", "Relieved $DATE$ from assignment to the $HQ$", ("DATE", Plain(w.Date(stay.To))), ("HQ", Unit(r, stay.Headquarters)))));
			}
		}
		string current = firstName;
		foreach (int row in renamed.Where(CWikiRecord.C(renamed, "unit"), id))
		{
			string name = r.Text(renamed[row, CWikiRecord.C(renamed, "name")]);
			name = name.Contains('§') ? CWikiRecord.Clean(name) : name;
			if (name.Length > 0 && name != current)
			{
				lines.Add((renamed.Hours[row], 2, w.Runs("WIKI_LINEAGE_REDESIGNATED", "Redesignated $DATE$ as the $NAME$", ("DATE", Plain(w.Date(renamed.Hours[row]))), ("NAME", Plain(name)))));
				current = name;
			}
		}
		foreach (int row in owners.Where(CWikiRecord.C(owners, "unit"), id))
		{
			lines.Add((owners.Hours[row], 3, w.Runs("WIKI_LINEAGE_PASSED", "Passed $DATE$ from $FROM$ to $TO$", ("DATE", Plain(w.Date(owners.Hours[row]))),
				("FROM", Country(r, r.Text(owners[row, CWikiRecord.C(owners, "from")]))), ("TO", Country(r, r.Text(owners[row, CWikiRecord.C(owners, "to")]))))));
		}
		int gone = removed.Where(CWikiRecord.C(removed, "unit"), id).FirstOrDefault(-1);
		if (gone >= 0)
		{
			long at = removed.Hours[gone];
			var reason = (EUnitRemoval)removed[gone, CWikiRecord.C(removed, "reason")];
			int where = removed[gone, CWikiRecord.C(removed, "province")];
			lines.Add((at, 4, Ended(r, id, reason, where, at)));
		}
		var list = new CWikiList { Cap = 25 };
		foreach (var line in lines.OrderBy(l => l.Hour).ThenBy(l => l.Order))
		{
			list.Items.Add(line.Runs);
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_LINEAGE", "Lineage"));
		section.Blocks.Add(new CWikiBlock { List = list });
		if (stays.Count > 0 || lines.Count > 1)
		{
			section.Blocks.Add(new CWikiBlock { Note = w.Text("WIKI_NOTE_LINEAGE",
				"Each line from one table of the record. Assignments of a week or more; a return to the same headquarters within a week is one assignment.") });
		}
		page.Sections.Add(section);
	}

	/// <summary>
	/// How a unit's lineage ends, from <c>unit_removed</c> alone - its reason, where, and the pocket it was lost in
	/// (<c>pocket_unit</c>) or the unit it was merged into (the brigades that went in the hour it went): "Destroyed 3 February
	/// 1943 in the Stalingrad pocket", "Consolidated 2 May 1941 with the 55th Division".
	/// </summary>
	private static List<CWikiRun> Ended(CWikiRecord r, int id, EUnitRemoval reason, int where, long at)
	{
		CWikiWords w = r.Words;
		string date = w.Date(at);
		if (reason == EUnitRemoval.Merged)
		{
			int into = r.MergedInto(id, at);
			return into != 0
				? w.Runs("WIKI_LINEAGE_CONSOLIDATED", "Consolidated $DATE$ with the $UNIT$", ("DATE", Plain(date)), ("UNIT", Unit(r, into)))
				: w.Runs("WIKI_LINEAGE_MERGED", "Merged $DATE$ into another unit", ("DATE", Plain(date)));
		}
		string verb = reason switch
		{
			EUnitRemoval.Disbanded => w.Text("WIKI_LINEAGE_DISBANDED", "Disbanded"),
			EUnitRemoval.NoRetreat => w.Text("WIKI_LINEAGE_DESTROYED", "Destroyed"),
			EUnitRemoval.Shattered => w.Text("WIKI_LINEAGE_SHATTERED", "Shattered"),
			EUnitRemoval.Sunk => w.Text("WIKI_LINEAGE_SUNK", "Sunk"),
			EUnitRemoval.CutOff => w.Text("WIKI_LINEAGE_CUT_OFF", "Cut off and lost"),
			EUnitRemoval.Annexed => w.Text("WIKI_LINEAGE_ANNEXED", "Lost on its country's annexation"),
			EUnitRemoval.Exiled => w.Text("WIKI_LINEAGE_EXILED", "Lost on its government's exile"),
			EUnitRemoval.Stranded => w.Text("WIKI_LINEAGE_STRANDED", "Lost stranded at sea"),
			EUnitRemoval.PassengerLost => w.Text("WIKI_LINEAGE_PASSENGER", "Lost with its carrier"),
			EUnitRemoval.Landless => w.Text("WIKI_LINEAGE_LANDLESS", "Lost for want of ground"),
			EUnitRemoval.BaseLost => w.Text("WIKI_LINEAGE_BASE_LOST", "Lost with its base"),
			EUnitRemoval.AirLostAwayFromBase => w.Text("WIKI_LINEAGE_AWAY", "Lost away from any base"),
			EUnitRemoval.RebelsGone => w.Text("WIKI_LINEAGE_REBELS", "Dispersed"),
			EUnitRemoval.Script => w.Text("WIKI_LINEAGE_SCRIPT", "Removed by an event"),
			_ => w.Text("WIKI_LINEAGE_OTHER", "Removed from service"),
		};
		if (CWikiCategories.IsLoss(reason) && Pocket(r, id) is (int pocket, int row))
		{
			return w.Runs("WIKI_LINEAGE_END_IN_POCKET", "$VERB$ $DATE$ in the $POCKET$", ("VERB", Plain(verb)), ("DATE", Plain(date)),
				("POCKET", new List<CWikiRun> { new(CWikiPocketPage.Name(r, row), new CWikiAddress(EWikiKind.Pocket, pocket.ToString(CultureInfo.InvariantCulture))) }));
		}
		return where > 0
			? w.Runs("WIKI_LINEAGE_END_AT", "$VERB$ $DATE$ at $PLACE$", ("VERB", Plain(verb)), ("DATE", Plain(date)), ("PLACE", Province(r, where)))
			: w.Runs("WIKI_LINEAGE_END", "$VERB$ $DATE$", ("VERB", Plain(verb)), ("DATE", Plain(date)));
	}

	/// <summary>The pocket a unit was lost in and its row of <c>pocket_started</c>, or null.</summary>
	public static (int Pocket, int Row)? Pocket(CWikiRecord r, int unit)
	{
		CPlaythroughTable lost = r.T("pocket_unit"), started = r.T("pocket_started");
		int pocket = lost.Where(CWikiRecord.C(lost, "unit"), unit).Select(row => lost[row, CWikiRecord.C(lost, "pocket")]).FirstOrDefault();
		int row = pocket == 0 ? -1 : started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
		return row >= 0 ? (pocket, row) : null;
	}
}
