using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A battle's page (<c>docs/mechanics/wiki.md</c>, section 4): its infobox - when, where, the ground and the weather in
/// words, its sides, commanders, strength and losses - and its background, its course told engagement by engagement (a
/// long one at its start and end, its middle summed up) and its aftermath; in its statistics, the ground's and the
/// weather's figures, each engagement's losses, and each side's units with what each lost.
/// </summary>
public static class CWikiBattlePage
{
	public static CWikiPage? Build(CWikiRecord r, int battle)
	{
		if (!r.IsEngagement(battle))
		{
			return null;
		}
		battle = r.BattleOf(battle);
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit"), sunk = r.T("ship_sunk");
		IReadOnlyList<int> list = r.EngagementsOf(battle);
		var first = r.Eng(list[0]);
		long end = r.BattleEnd(battle);
		bool over = r.BattleOver(battle);
		int victor = r.Victor(battle);
		bool land = first.Kind == ECombatKind.Land, naval = first.Kind == ECombatKind.Naval;
		List<string> camp1 = r.CampCountries(battle, 1), camp2 = r.CampCountries(battle, 2);
		string Adj(List<string> camp) => camp.Count == 0 ? "" : camp.Count <= 2 ? string.Join(w.Text("WIKI_LIST_AND", " and "), camp.Select(r.Adjective))
			: w.Text("WIKI_ADJ_AND_ALLIED", "$ADJ$ and allied", ("ADJ", r.Adjective(camp[0])));
		string a = Adj(camp1), f = Adj(camp2);
		var campOf = camp1.ToDictionary(tag => tag, _ => 1);
		foreach (string tag in camp2)
		{
			campOf.TryAdd(tag, 2);
		}

		// Each camp's units over the engagements - what each lost, men counted a row at a time as everywhere, and the record's
		// own count for an engagement still being fought.
		var byUnit = new Dictionary<(int Camp, int Unit), (string Owner, long Raw, long Men, HashSet<int> In)>();
		var lossRows = new List<(int Engagement, int Camp, int Unit, long Raw)>();
		void Add(int engagement, int camp, int unit, string owner, long lost)
		{
			var key = (camp, unit);
			(string Owner, long Raw, long Men, HashSet<int> In) was = byUnit.GetValueOrDefault(key, (owner, 0L, 0L, new HashSet<int>()));
			was.In.Add(engagement);
			byUnit[key] = (was.Owner, was.Raw + lost, was.Men + CWikiRecord.Men(lost), was.In);
			lossRows.Add((engagement, camp, unit, lost));
		}
		foreach (int engagement in list)
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), engagement))
			{
				Add(engagement, r.Camp(engagement, units[row, CWikiRecord.C(units, "side")]), units[row, CWikiRecord.C(units, "unit")],
					r.Text(units[row, CWikiRecord.C(units, "owner")]), units[row, CWikiRecord.C(units, "strength_lost")]);
			}
			foreach ((int unit, string owner, int side, long lost) in r.OpenLosses(engagement))
			{
				Add(engagement, r.Camp(engagement, side), unit, owner, lost);
			}
		}

		// Losses in their own terms, by what lost them: men for an army's units, air strength for wings, ships for fleets.
		bool IsAir(int unit) => r.UnitKind(unit) == EUnitKind.Air;
		bool IsFleet(int unit) => r.UnitKind(unit) == EUnitKind.Navy;
		string Losses(IEnumerable<int> engagements, int camp)
		{
			var set = new HashSet<int>(engagements);
			var rows = lossRows.Where(x => x.Camp == camp && set.Contains(x.Engagement)).ToList();
			long men = rows.Where(x => !IsAir(x.Unit) && !IsFleet(x.Unit)).Sum(x => CWikiRecord.Men(x.Raw));
			long air = rows.Where(x => IsAir(x.Unit)).Sum(x => x.Raw) / 1000;
			int ships = set.Sum(n => sunk.Where(CWikiRecord.C(sunk, "battle"), n).Count(row => campOf.GetValueOrDefault(r.Text(sunk[row, CWikiRecord.C(sunk, "owner")])) == camp));
			bool armyFought = land || rows.Any(x => !IsAir(x.Unit) && !IsFleet(x.Unit));
			bool airFought = rows.Any(x => IsAir(x.Unit)) || first.Kind == ECombatKind.Air;
			bool fleetFought = naval || rows.Any(x => IsFleet(x.Unit));
			var parts = new List<string>();
			if (armyFought)
			{
				parts.Add(w.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(men))));
			}
			if (fleetFought)
			{
				// A fleet that lost no ship may still have been hurt: its damage, in strength.
				long damage = rows.Where(x => IsFleet(x.Unit)).Sum(x => x.Raw) / 1000;
				string lost = w.Counted(ships, "WIKI_N_SHIPS", "ship", "ships", none: true);
				parts.Add(ships == 0 && damage > 0 ? w.Text("WIKI_SHIPS_DAMAGED", "$SHIPS$ ($N$ strength in damage)", ("SHIPS", lost), ("N", CWikiWords.Figure(damage))) : lost);
			}
			if (airFought)
			{
				parts.Add(w.Text("WIKI_N_AIR_STRENGTH", "$N$ air strength", ("N", CWikiWords.Figure(air))));
			}
			return parts.Count == 0 ? w.Text("WIKI_NOTHING", "nothing") : string.Join(w.Text("WIKI_LIST_AND", " and "), parts);
		}
		List<int> Leaders(int camp) => list.Select(r.Eng).Select(e => r.Camp(e.Number, 1) == camp ? e.AttackerLeader : e.DefenderLeader)
			.Where(l => l != 0 && r.LeaderFits(l, first.Kind)).GroupBy(l => l).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
		List<int> leaders1 = Leaders(1), leaders2 = Leaders(2);
		long strength1 = first.AttackerStrength / 10, strength2 = first.DefenderStrength / 10;
		var province = r.State.Province(first.Province);
		string terrain = province.Terrain is { } t ? w.Game(t.Name) : "";
		CWikiCampaign? campaign = r.CampaignOf(battle);
		var taken = land ? r.ControlOf(first.Province).Where(c => c.Hour >= first.Start && c.Hour <= end + 48 && camp1.Contains(c.To)).ToList() : new();

		string kind = CWikiWarPage.KindName(w, first.Kind);
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Battle, battle.ToString()), r.BattleName(battle))
		{
			Kind = w.Text("WIKI_KIND_BATTLE", "Battle · $KIND$", ("KIND", kind)),
			From = Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
			InfoboxTitle = r.BattleName(battle),
			MapProvince = first.Province,
		};
		// The infobox as an encyclopedia's: what it was part of, when, where, the result first; then the ground and the sky.
		if (first.War != 0)
		{
			page.Infobox.Add(new CWikiInfoRow
			{
				Left = campaign is not null
					? Join(Plain(w.Text("WIKI_PART_OF", "Part of the ")), CWikiBattlesPage.CampaignLink(r, campaign), Plain(w.Text("WIKI_OF_THE", " of the ")), War(r, first.War))
					: Join(Plain(w.Text("WIKI_PART_OF", "Part of the ")), War(r, first.War)),
				Right = new(),
			});
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"),
			Value = Plain(over ? w.Span(first.Start, end) : w.Date(first.Start) + " – " + w.Text("WIKI_ONGOING", "ongoing")) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_LOCATION", "Location"), Value = Province(r, first.Province) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RESULT", "Result"), Value = Plain(victor == 0
			? (over ? w.Text("WIKI_INCONCLUSIVE", "Inconclusive") : w.Text("WIKI_ONGOING_CAP", "Ongoing"))
			: w.Text("WIKI_VICTORY", "$ADJ$ victory", ("ADJ", victor == 1 ? a : f))) });
		if (taken.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TERRITORY", "Territorial changes"),
				Value = w.Runs("WIKI_TOOK", "$C$ took $PLACE$", ("C", Prose(r, taken[^1].To)), ("PLACE", Plain(r.Province(first.Province)))) });
		}
		if (land && terrain.Length > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TERRAIN", "Terrain"), Value = Plain(terrain) });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_WEATHER", "Weather"), Value = Plain(Sky(w, first.Weather, first.Night == 1)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = Lines(r, camp1), Right = Lines(r, camp2) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CWikiRun> LeaderLines(List<int> l) => l.Count == 0 ? Plain("–") : l.Take(3).Select((x, i) => i == 0 ? Leader(r, x) : Join(Plain("\n"), Leader(r, x))).SelectMany(x => x).ToList();
		page.Infobox.Add(new CWikiInfoRow { Left = LeaderLines(leaders1), Right = LeaderLines(leaders2) });
		if (land)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_STRENGTH", "Strength"), Band = true });
			page.Infobox.Add(new CWikiInfoRow { Left = Plain(w.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(strength1)))),
				Right = Plain(w.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(strength2)))) });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CASUALTIES", "Casualties and losses"), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = Plain(Losses(list, 1)), Right = Plain(Losses(list, 2)) });
		// The campaign's battles about this one, as an encyclopedia's campaign box: this one bold, the list behind a link.
		if (campaign is not null)
		{
			int at = campaign.Battles.IndexOf(battle);
			int from = Math.Max(0, at - 4), to = Math.Min(campaign.Battles.Count, at + 5);
			var box = new List<CWikiRun>();
			for (int i = from; i < to; i++)
			{
				box.AddRange(i == at ? Bold(r.BattleName(campaign.Battles[i])) : Battle(r, campaign.Battles[i]));
				box.Add(CWikiRun.Plain("\n"));
			}
			box.Add(new CWikiRun(w.Text("WIKI_ALL_BATTLES", "all $N$ battles", ("N", campaign.Battles.Count.ToString())),
				new CWikiAddress(EWikiKind.Battles, $"campaign-{campaign.Id}")));
			page.Infobox.Add(new CWikiInfoRow { Label = campaign.Display, Band = true });
			page.Infobox.Add(new CWikiInfoRow { Left = box, Right = new() });
		}

		string outcome = victor != 0 ? w.Text("WIKI_IN_A_VICTORY", "in a $ADJ$ victory", ("ADJ", victor == 1 ? a : f))
			: over ? w.Text("WIKI_WITH_NEITHER", "with neither side prevailing") : w.Text("WIKI_STILL_UNDECIDED", "still undecided");
		// One still being fought is told in the present: it has no end yet.
		bool sides = camp1.Count > 1 || camp2.Count > 1;
		page.Lead.AddRange(w.Runs(!over ? (sides ? "WIKI_BATTLE_LEAD_GOING_SIDES" : "WIKI_BATTLE_LEAD_GOING") : sides ? "WIKI_BATTLE_LEAD_SIDES" : "WIKI_BATTLE_LEAD",
			!over
				? (sides ? "The $NAME$ is being fought $AT$ $DATES$, between $A$ on one side and $B$ on the other$WAR$."
					: "The $NAME$ is being fought $AT$ $DATES$, between $A$ and $B$$WAR$.")
				: sides ? "The $NAME$ was fought $AT$, $DATES$, between $A$ on one side and $B$ on the other$WAR$. It ended $OUTCOME$."
				: "The $NAME$ was fought $AT$, $DATES$, between $A$ and $B$$WAR$. It ended $OUTCOME$.",
			("NAME", Bold(r.BattleName(battle))),
			("AT", province.IsSea ? Join(Plain(w.Text("WIKI_IN_THE", "in the ")), Province(r, first.Province)) : Join(Plain(w.Text("WIKI_AT", "at ")), Province(r, first.Province))),
			("DATES", Plain(over ? w.Span(first.Start, end) : w.Text("WIKI_SINCE_DATE", "since $DATE$", ("DATE", w.Date(first.Start))))),
			("A", List(w, camp1.Select(c => Prose(r, c)))), ("B", List(w, camp2.Select(c => Prose(r, c)))),
			("WAR", first.War != 0 ? Join(Plain(w.Text("WIKI_COMMA_PART_OF", ", part of the ")), War(r, first.War)) : new()), ("OUTCOME", Plain(over ? outcome : w.Text("WIKI_STILL_UNDECIDED", "still undecided")))));

		// Background: the ground on land, the sky and the season everywhere, the forces.
		List<CWikiRun> Under(List<int> l) => l.Count == 0 ? new() : Join(Plain(w.Text("WIKI_UNDER", " under ")), Leader(r, l[0]));
		string where = r.TerrainPhrase(first.Province);
		var background = new CWikiSection(w.Text("WIKI_SECTION_BACKGROUND", "Background"));
		background.Text(Join(
			land && where.Length > 0 ? Plain(w.Text("WIKI_LIES", "$PLACE$ lies $WHERE$. ", ("PLACE", r.Province(first.Province)), ("WHERE", where))) : new(),
			Plain(land
				? w.Text("WIKI_FIRST_ATTACK_WEATHER", "The first attack went in $WHEN$ in $SEASON$, $SKY$, on $GROUND$ ground in $WARMTH$. ",
					("WHEN", first.Night == 1 ? w.Text("WIKI_BY_NIGHT", "by night") : w.Text("WIKI_BY_DAY", "by day")), ("SEASON", Season(w, first.Season)),
					("SKY", SkyPhrase(w, first.Weather)), ("GROUND", Ground(w, first.Frozen, first.Mud)), ("WARMTH", Warmth(w, first.Temperature / 1000.0)))
				: w.Text("WIKI_FIRST_CLASH_WEATHER", "The first clash came $WHEN$ in $SEASON$, $SKY$. ",
					("WHEN", first.Night == 1 ? w.Text("WIKI_BY_NIGHT", "by night") : w.Text("WIKI_BY_DAY", "by day")), ("SEASON", Season(w, first.Season)),
					("SKY", SkyPhrase(w, first.Weather)))),
			land
				? w.Runs("WIKI_FORCES", "The $A$ attack opened with $N$ troops$UNDER1$; $M$ $B$ troops held the ground$UNDER2$.",
					("A", Plain(a)), ("N", Plain(CWikiWords.Figure(strength1))), ("UNDER1", Under(leaders1)), ("M", Plain(CWikiWords.Figure(strength2))),
					("B", Plain(f)), ("UNDER2", Under(leaders2)))
				: w.Runs("WIKI_FORCES_OTHER", "The $A$ forces opened the fight$UNDER1$; the $B$ forces met it$UNDER2$.",
					("A", Plain(a)), ("UNDER1", Under(leaders1)), ("B", Plain(f)), ("UNDER2", Under(leaders2)))));
		page.Sections.Add(background);

		// The battle, engagement by engagement, in words; the figures are in the statistics' table.
		string Tell(int i)
		{
			var e = r.Eng(list[i]);
			bool firstCamp = r.Camp(e.Number, 1) == 1;
			string att = firstCamp ? a : f, def = firstCamp ? f : a;
			bool? won = e.Winner == 0 ? null : r.Camp(e.Number, e.Winner) == (firstCamp ? 1 : 2);
			bool againSame = i > 0 && r.Camp(list[i - 1], 1) == r.Camp(e.Number, 1);
			string verb, result;
			switch (e.Kind)
			{
				case ECombatKind.Land:
					verb = i == 0 ? w.Text("WIKI_ENG_OPENED", "$ATT$ forces attacked the $DEF$ positions", ("ATT", att), ("DEF", def))
						: firstCamp ? (againSame ? w.Text("WIKI_ENG_AGAIN", "$ATT$ forces attacked again", ("ATT", att)) : w.Text("WIKI_ENG_RETURNED", "$ATT$ forces returned to the attack", ("ATT", att)))
						: w.Text("WIKI_ENG_COUNTER", "$ATT$ forces counter-attacked", ("ATT", att));
					result = won is null ? w.Text("WIKI_ENG_NO_RESULT", "without result") : won.Value
						? (i == 0 ? w.Text("WIKI_ENG_CARRIED", "and carried them") : w.Text("WIKI_ENG_BROKE", "and broke through"))
						: (i == 0 ? w.Text("WIKI_ENG_THROWN", "and were thrown back") : w.Text("WIKI_ENG_BEATEN", "but were beaten off"));
					break;
				case ECombatKind.Naval:
					verb = i == 0 ? w.Text("WIKI_NAV_OPENED", "$ATT$ ships engaged the $DEF$ fleet", ("ATT", att), ("DEF", def))
						: w.Text("WIKI_NAV_AGAIN", "$ATT$ ships engaged again", ("ATT", att));
					result = won is null ? w.Text("WIKI_ENG_NO_RESULT", "without result") : won.Value
						? w.Text("WIKI_NAV_WON", "and had the better of it") : w.Text("WIKI_NAV_LOST", "but were driven off");
					break;
				case ECombatKind.Air:
					verb = i == 0 ? w.Text("WIKI_AIR_OPENED", "$ATT$ aircraft engaged $DEF$ aircraft", ("ATT", att), ("DEF", def))
						: w.Text("WIKI_AIR_AGAIN", "$ATT$ aircraft engaged again", ("ATT", att));
					result = won is null ? w.Text("WIKI_ENG_NO_RESULT", "without result") : won.Value
						? w.Text("WIKI_AIR_WON", "and had the better of it") : w.Text("WIKI_AIR_LOST", "but were beaten off");
					break;
				default:
					verb = e.Kind switch
					{
						ECombatKind.GroundBombing => w.Text("WIKI_BOMB_GROUND", "$ATT$ aircraft bombed the installations", ("ATT", att)),
						ECombatKind.NavalBombing => w.Text("WIKI_BOMB_SHIPS", "$ATT$ aircraft attacked $DEF$ shipping", ("ATT", att), ("DEF", def)),
						_ => w.Text("WIKI_BOMB_TROOPS", "$ATT$ aircraft attacked $DEF$ troops", ("ATT", att), ("DEF", def)),
					};
					result = "";
					break;
			}
			return w.Text("WIKI_ENG_SENTENCE", "On $DATE$ $VERB$$RESULT$. ", ("DATE", i == 0 ? w.Date(e.Start) : DayMonth(w, e.Start)), ("VERB", verb),
				("RESULT", result.Length > 0 ? " " + result : ""));
		}
		string course;
		if (list.Count <= 6)
		{
			course = string.Concat(Enumerable.Range(0, list.Count).Select(Tell));
		}
		else
		{
			var middle = list.Skip(2).Take(list.Count - 3).Select(r.Eng).ToList();
			int failed = middle.Count(e => e.Winner != 0 && r.Camp(e.Number, e.Winner) != r.Camp(e.Number, 1));
			course = Tell(0) + Tell(1) + w.Text("WIKI_ENG_MIDDLE", "Between $FROM$ and $TO$ $N$ more assaults followed, $FAILED$ of them beaten off. ",
				("FROM", w.Date(middle[0].Start)), ("TO", w.Date(middle[^1].End)), ("N", w.Count(middle.Count)), ("FAILED", w.CountNone(failed))) + Tell(list.Count - 1);
		}
		if (list.Count > 1 && over)
		{
			course += w.Text("WIKI_BATTLE_ENDED", "The battle ended on $DATE$, $N$ after it began.", ("DATE", w.Date(end)),
				("N", w.Counted((end - first.Start + 23) / 24, "WIKI_N_DAYS", "day", "days")));
		}
		page.Sections.Add(new CWikiSection(w.Text("WIKI_SECTION_BATTLE", "Battle")).Text(Plain(course.Trim())));

		// Aftermath: what followed - who held the ground, the next fight there, the next battle of its campaign.
		var after = new List<CWikiRun>();
		if (land && over)
		{
			var changes = r.ControlOf(first.Province);
			string? holder = changes.LastOrDefault(c => c.Hour <= end + 48).To ?? changes.FirstOrDefault(c => c.Hour > end + 48).From;
			holder ??= province.Controller?.Value;
			if (!string.IsNullOrEmpty(holder))
			{
				after.AddRange(w.Runs("WIKI_AFTER_HELD", "After the battle $PLACE$ was held by $C$. ", ("PLACE", Plain(r.Province(first.Province))), ("C", Prose(r, holder))));
			}
		}
		int next = r.AllBattles().Where(b => b != battle && r.Eng(b).Province == first.Province && r.Eng(b).Kind == first.Kind && r.Eng(b).Start > first.Start)
			.OrderBy(b => r.Eng(b).Start).FirstOrDefault();
		if (next != 0)
		{
			after.AddRange(w.Runs("WIKI_AFTER_NEXT_THERE", "The next battle there was the $B$, on $DATE$. ", ("B", Battle(r, next)), ("DATE", Plain(w.Date(r.Eng(next).Start)))));
		}
		if (campaign is not null && campaign.Battles.IndexOf(battle) is int index && index >= 0 && index + 1 < campaign.Battles.Count)
		{
			int then = campaign.Battles[index + 1];
			after.AddRange(w.Runs("WIKI_AFTER_NEXT_CAMPAIGN", "The $CAMPAIGN$ went on with the $B$ on $DATE$.",
				("CAMPAIGN", CWikiBattlesPage.CampaignLink(r, campaign)), ("B", Battle(r, then)), ("DATE", Plain(w.Date(r.Eng(then).Start)))));
		}
		if (after.Count > 0)
		{
			page.Sections.Add(new CWikiSection(w.Text("WIKI_SECTION_AFTERMATH", "Aftermath")).Text(after));
		}

		// Statistics.
		var ground = new CWikiSection(w.Text("WIKI_STAT_GROUND", "Ground and weather"));
		long low = list.Min(n => r.Eng(n).Temperature) / 1000, high = list.Max(n => r.Eng(n).Temperature) / 1000;
		ground.Text(Plain((land && province.Terrain is { } pt ? w.Text("WIKI_STAT_TERRAIN", "$TERRAIN$: attackers $A$%, defenders $D$%. ", ("TERRAIN", terrain),
				("A", Signed(pt.Attack.Raw / 10)), ("D", Signed(pt.Defence.Raw / 10))) : "")
			+ (province.Points > 0 ? w.Text("WIKI_STAT_VP", "$N$ victory points. ", ("N", province.Points.ToString())) : "")
			+ w.Text("WIKI_STAT_FIRST_TEMP", "At the first attack $T$ °C", ("T", (first.Temperature / 1000).ToString()))
			+ (low == high ? w.Text("WIKI_STAT_TEMP_SAME", " throughout") : w.Text("WIKI_STAT_TEMP_RANGE", "; between $LOW$ and $HIGH$ °C over its engagements",
				("LOW", low.ToString()), ("HIGH", high.ToString())))
			+ w.Text("WIKI_STAT_WEATHER_COUNTS", "; $NIGHT$ at night, $SNOW$ in snow, $RAIN$ in rain.",
				("NIGHT", w.CountNone(list.Count(n => r.Eng(n).Night == 1))), ("SNOW", w.CountNone(list.Count(n => r.Eng(n).Weather is 6 or 7))),
				("RAIN", w.CountNone(list.Count(n => r.Eng(n).Weather is 4 or 5))))));
		page.Statistics.Add(ground);
		var engagements = new CWikiSection(w.Text("WIKI_STAT_ENGAGEMENTS", "Engagements"));
		var table = new CWikiTable();
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_ATTACKED", "Attacked"), false), (w.Text("WIKI_COL_WON", "Won"), false),
			(w.Text("WIKI_COL_LOSSES_OF", "$ADJ$ losses", ("ADJ", a)), true), (w.Text("WIKI_COL_LOSSES_OF", "$ADJ$ losses", ("ADJ", f)), true) });
		foreach (int n in list)
		{
			var e = r.Eng(n);
			table.Rows.Add((new List<List<CWikiRun>>
			{
				Plain(e.Ongoing ? w.Date(e.Start) + " –" : w.Span(e.Start, e.End)), Plain(r.Camp(n, 1) == 1 ? a : f),
				Plain(e.Winner == 0 ? (e.Ongoing ? w.Text("WIKI_ONGOING_CAP", "Ongoing") : w.Text("WIKI_INCONCLUSIVE", "Inconclusive")) : r.Camp(n, e.Winner) == 1 ? a : f),
				Plain(Losses(new[] { n }, 1)), Plain(Losses(new[] { n }, 2)),
			}, false));
		}
		engagements.Blocks.Add(new CWikiBlock { Table = table });
		page.Statistics.Add(engagements);
		var order = new CWikiSection(w.Text("WIKI_STAT_ORDER", "Order of battle"));
		foreach ((int camp, string adj, List<string> countries) in new[] { (1, a, camp1), (2, f, camp2) })
		{
			// A side of one country names it in its heading: the column only for a coalition.
			bool coalition = countries.Count > 1;
			var oob = new CWikiTable();
			oob.Columns.Add((w.Text("WIKI_COL_UNIT", "Unit"), false));
			if (coalition)
			{
				oob.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
			}
			oob.Columns.Add((w.Text("WIKI_COL_LOSSES", "Losses"), true));
			oob.Columns.Add((w.Text("WIKI_COL_ENGAGEMENTS", "Engagements"), true));
			foreach (var pair in byUnit.Where(p => p.Key.Camp == camp).OrderByDescending(p => p.Value.Raw))
			{
				int unit = pair.Key.Unit;
				string lost = IsAir(unit) ? w.Text("WIKI_N_AIR_STRENGTH", "$N$ air strength", ("N", CWikiWords.Figure(pair.Value.Raw / 1000)))
					: IsFleet(unit) ? w.Text("WIKI_N_STRENGTH", "$N$ strength", ("N", CWikiWords.Figure(pair.Value.Raw / 1000)))
					: w.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(pair.Value.Men)));
				var cells = new List<List<CWikiRun>> { Unit(r, unit) };
				if (coalition)
				{
					cells.Add(Country(r, pair.Value.Owner));
				}
				cells.Add(Plain(lost));
				cells.Add(Plain(pair.Value.In.Count.ToString()));
				oob.Rows.Add((cells, false));
			}
			order.Blocks.Add(new CWikiBlock { Subheading = adj, Table = oob });
		}
		page.Statistics.Add(order);
		return page;
	}

	private static string Signed(long percent) => percent >= 0 ? "+" + percent : "−" + Math.Abs(percent);

	private static string DayMonth(CWikiWords w, long hour)
	{
		var d = OpenHOI3.Sim.CDate.FromDayNumber((int)(hour / OpenHOI3.Sim.CGameState.HoursPerDay));
		return $"{d.Day} {w.Month(d.Month)}";
	}

	/// <summary>A weather picture (<c>EWeatherPicture</c>, 1 to 7) as the game names it, and night.</summary>
	public static string Sky(CWikiWords w, int picture, bool night)
	{
		string key = picture switch
		{
			7 => "WEATHER_SNOW_STORM", 6 => "WEATHER_SNOW", 5 => "WEATHER_STORM", 4 => "WEATHER_RAIN", 3 => "WEATHER_CLOUD", 2 => "WEATHER_PARTIAL_CLOUD", _ => "WEATHER_CLEAR_SKY",
		};
		// The game's label in sentence case: "Clear Sky" is a label, "Clear sky" a value in an infobox.
		string sky = w.Has(key) ? w.Game(key) : key;
		sky = sky.Length > 0 ? char.ToUpperInvariant(sky[0]) + sky[1..].ToLowerInvariant() : sky;
		return night ? w.Text("WIKI_SKY_AT_NIGHT", "$SKY$, at night", ("SKY", sky)) : sky;
	}

	/// <summary>A weather picture as a sentence says it: the game's names are labels, not phrases.</summary>
	private static string SkyPhrase(CWikiWords w, int picture) => picture switch
	{
		2 => w.Text("WIKI_SKY_2", "under scattered cloud"),
		3 => w.Text("WIKI_SKY_3", "under overcast skies"),
		4 => w.Text("WIKI_SKY_4", "in rain"),
		5 => w.Text("WIKI_SKY_5", "in a storm"),
		6 => w.Text("WIKI_SKY_6", "in snow"),
		7 => w.Text("WIKI_SKY_7", "in a blizzard"),
		_ => w.Text("WIKI_SKY_1", "under clear skies"),
	};

	private static string Ground(CWikiWords w, int frozen, int mud) => frozen > 0 ? w.Text("WIKI_GROUND_FROZEN", "frozen")
		: mud > 0 ? w.Text("WIKI_GROUND_MUDDY", "muddy") : w.Text("WIKI_GROUND_DRY", "dry");

	/// <summary>A temperature in words: the bands are this fork's, judged on the game's figures (its cold attrition below -10).</summary>
	private static string Warmth(CWikiWords w, double c) => c < -10 ? w.Text("WIKI_WARMTH_BITTER", "bitter cold") : c < -1 ? w.Text("WIKI_WARMTH_COLD", "cold")
		: c < 10 ? w.Text("WIKI_WARMTH_COOL", "cool weather") : c < 22 ? w.Text("WIKI_WARMTH_MILD", "mild weather")
		: c < 30 ? w.Text("WIKI_WARMTH_HEAT", "heat") : w.Text("WIKI_WARMTH_SEARING", "searing heat");

	/// <summary>A season (<c>CProvince.Climate</c>, 1 to 5) in words.</summary>
	private static string Season(CWikiWords w, int season) => season switch
	{
		1 => w.Text("WIKI_SEASON_1", "late winter"), 2 => w.Text("WIKI_SEASON_2", "spring"), 3 => w.Text("WIKI_SEASON_3", "summer"),
		4 => w.Text("WIKI_SEASON_4", "autumn"), _ => w.Text("WIKI_SEASON_5", "winter"),
	};
}
