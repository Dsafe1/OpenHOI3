using OpenHOI3.Sim.Combat;
using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A battle's page (<c>docs/mechanics/pedia.md</c>, section 4): its infobox - when, where, the ground and the weather in
/// words, its sides, commanders, strength and losses - and its background, its course told engagement by engagement (a
/// long one at its start and end, its middle summed up) and its aftermath; in its statistics, the ground's and the
/// weather's figures, each engagement's losses, and each side's units with what each lost.
/// </summary>
public static class CPediaBattlePage
{
	public static CPediaPage? Build(CPediaRecord r, int battle)
	{
		if (!r.IsEngagement(battle))
		{
			return null;
		}
		battle = r.BattleOf(battle);
		CPediaWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit");
		IReadOnlyList<int> list = r.EngagementsOf(battle);
		var first = r.Eng(list[0]);
		long end = r.BattleEnd(battle);
		bool over = r.BattleOver(battle);
		int victor = r.Victor(battle);
		List<string> camp1 = r.CampCountries(battle, 1), camp2 = r.CampCountries(battle, 2);
		string Adj(List<string> camp) => camp.Count == 0 ? "" : camp.Count <= 2 ? string.Join(w.Text("OHP_LIST_AND", " and "), camp.Select(r.Adjective))
			: w.Text("OHP_ADJ_AND_ALLIED", "$ADJ$ and allied", ("ADJ", r.Adjective(camp[0])));
		string a = Adj(camp1), f = Adj(camp2);

		// Each camp's units over the engagements, their losses together; and each camp's commanders.
		var byUnit = new Dictionary<(int Camp, int Unit), (string Owner, long Lost, HashSet<int> In)>();
		foreach (int engagement in list)
		{
			foreach (int row in units.Where(CPediaRecord.C(units, "battle"), engagement))
			{
				var key = (r.Camp(engagement, units[row, CPediaRecord.C(units, "side")]), units[row, CPediaRecord.C(units, "unit")]);
				(string Owner, long Lost, HashSet<int> In) was = byUnit.GetValueOrDefault(key, (r.Text(units[row, CPediaRecord.C(units, "owner")]), 0L, new HashSet<int>()));
				was.In.Add(engagement);
				byUnit[key] = (was.Owner, was.Lost + units[row, CPediaRecord.C(units, "strength_lost")], was.In);
			}
		}
		// Losses in the battle's own terms: men on land, ships sunk at sea, air strength in the air - a fleet's or a wing's
		// strength is not men.
		bool land = first.Kind == ECombatKind.Land, naval = first.Kind == ECombatKind.Naval;
		CPlaythroughTable sunk = r.T("ship_sunk");
		var campOf = camp1.ToDictionary(tag => tag, _ => 1);
		foreach (string tag in camp2)
		{
			campOf.TryAdd(tag, 2);
		}
		long ShipsSunk(int engagement, int camp) => sunk.Where(CPediaRecord.C(sunk, "battle"), engagement)
			.Count(row => campOf.GetValueOrDefault(r.Text(sunk[row, CPediaRecord.C(sunk, "owner")])) == camp);
		long Raw(int engagement, int camp) => units.Where(CPediaRecord.C(units, "battle"), engagement)
			.Where(row => r.Camp(engagement, units[row, CPediaRecord.C(units, "side")]) == camp).Sum(row => (long)units[row, CPediaRecord.C(units, "strength_lost")]);
		long Figure(int engagement, int camp) => land ? CPediaRecord.Men(Raw(engagement, camp)) : naval ? ShipsSunk(engagement, camp) : Raw(engagement, camp) / 1000;
		long LostBy(int camp) => list.Sum(n => Figure(n, camp));
		string Losses(long figure) => land ? w.Text("OHP_N_MEN", "$N$ men", ("N", CPediaWords.Figure(figure)))
			: naval ? w.Counted(figure, "OHP_N_SHIPS", "ship", "ships", none: true)
			: w.Text("OHP_N_AIR_STRENGTH", "$N$ air strength", ("N", CPediaWords.Figure(figure)));
		string lossesHeader = land ? w.Text("OHP_COL_MEN_LOST", "Men lost") : naval ? w.Text("OHP_COL_SHIPS_SUNK", "Ships sunk") : w.Text("OHP_COL_AIR_LOST", "Air strength lost");
		List<int> Leaders(int camp) => list.Select(r.Eng).Select(e => r.Camp(e.Number, 1) == camp ? e.AttackerLeader : e.DefenderLeader).Where(l => l != 0)
			.GroupBy(l => l).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
		List<int> leaders1 = Leaders(1), leaders2 = Leaders(2);
		long strength1 = first.AttackerStrength / 10, strength2 = first.DefenderStrength / 10;
		var province = r.State.Province(first.Province);
		string terrain = province.Terrain is { } t ? w.Game(t.Name) : "";

		string kind = CPediaWarPage.KindName(w, first.Kind);
		var page = new CPediaPage(new CPediaAddress(EPediaKind.Battle, battle.ToString()), r.BattleName(battle))
		{
			Kind = w.Text("OHP_KIND_BATTLE", "Battle · $KIND$", ("KIND", kind)),
			From = first.War != 0 ? Join(Plain(w.Text("OHP_PART_OF", "Part of the ")), War(r, first.War)) : new(),
			InfoboxTitle = r.BattleName(battle),
			MapProvince = first.Province,
		};
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_DATE", "Date"),
			Value = Plain(over ? w.Span(first.Start, end) : w.Date(first.Start) + " – " + w.Text("OHP_ONGOING", "ongoing")) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_LOCATION", "Location"), Value = Province(r, first.Province) });
		if (terrain.Length > 0)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_TERRAIN", "Terrain"), Value = Plain(terrain) });
		}
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_WEATHER", "Weather"), Value = Plain(Sky(w, first.Weather, first.Night == 1)) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_RESULT", "Result"), Value = Plain(victor == 0
			? (over ? w.Text("OHP_INCONCLUSIVE", "Inconclusive") : w.Text("OHP_ONGOING_CAP", "Ongoing"))
			: w.Text("OHP_VICTORY", "$ADJ$ victory", ("ADJ", victor == 1 ? a : f))) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CPediaInfoRow { Left = Lines(r, camp1), Right = Lines(r, camp2) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CPediaRun> LeaderLines(List<int> l) => l.Count == 0 ? Plain("–") : l.Take(3).Select((x, i) => i == 0 ? Leader(r, x) : Join(Plain("\n"), Leader(r, x))).SelectMany(x => x).ToList();
		page.Infobox.Add(new CPediaInfoRow { Left = LeaderLines(leaders1), Right = LeaderLines(leaders2) });
		if (land)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_STRENGTH", "Strength"), Band = true });
			page.Infobox.Add(new CPediaInfoRow { Left = Plain(w.Text("OHP_N_MEN", "$N$ men", ("N", CPediaWords.Figure(strength1)))), Right = Plain(w.Text("OHP_N_MEN", "$N$ men", ("N", CPediaWords.Figure(strength2)))) });
		}
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_CASUALTIES", "Casualties and losses"), Band = true });
		page.Infobox.Add(new CPediaInfoRow { Left = Plain(Losses(LostBy(1))), Right = Plain(Losses(LostBy(2))) });

		string outcome = victor != 0 ? w.Text("OHP_IN_A_VICTORY", "in a $ADJ$ victory", ("ADJ", victor == 1 ? a : f))
			: over ? w.Text("OHP_WITH_NEITHER", "with neither side prevailing") : w.Text("OHP_STILL_UNDECIDED", "still undecided");
		page.Lead.AddRange(w.Runs("OHP_BATTLE_LEAD", "The $NAME$ was fought at $PLACE$, $DATES$, between $A$ and $B$$WAR$. It ended $OUTCOME$.",
			("NAME", Bold(r.BattleName(battle))), ("PLACE", Province(r, first.Province)),
			("DATES", Plain(over ? w.Span(first.Start, end) : w.Text("OHP_FROM_DATE", "from $DATE$", ("DATE", w.Date(first.Start))))),
			("A", List(w, camp1.Select(c => Country(r, c)))), ("B", List(w, camp2.Select(c => Country(r, c)))),
			("WAR", first.War != 0 ? Join(Plain(w.Text("OHP_COMMA_PART_OF", ", part of the ")), War(r, first.War)) : new()), ("OUTCOME", Plain(outcome))));

		// Background: the ground, the weather at the first attack, the forces.
		List<CPediaRun> Under(List<int> l) => l.Count == 0 ? new() : Join(Plain(w.Text("OHP_UNDER", " under ")), Leader(r, l[0]));
		var background = new CPediaSection(w.Text("OHP_SECTION_BACKGROUND", "Background"));
		background.Text(Join(
			terrain.Length > 0 ? Plain(w.Text("OHP_LIES_IN", "$PLACE$ lies in $TERRAIN$. ", ("PLACE", r.Province(first.Province)), ("TERRAIN", terrain.ToLowerInvariant()))) : new(),
			Plain(w.Text("OHP_FIRST_ATTACK_WEATHER", "The first attack went in $WHEN$ in $SEASON$, $SKY$, on $GROUND$ ground in $WARMTH$. ",
				("WHEN", first.Night == 1 ? w.Text("OHP_BY_NIGHT", "by night") : w.Text("OHP_BY_DAY", "by day")), ("SEASON", Season(w, first.Season)),
				("SKY", SkyPhrase(w, first.Weather)), ("GROUND", Ground(w, first.Frozen, first.Mud)), ("WARMTH", Warmth(w, first.Temperature / 1000.0)))),
			land
				? w.Runs("OHP_FORCES", "The $A$ attack opened with $N$ troops$UNDER1$; $M$ $B$ troops held the ground$UNDER2$.",
					("A", Plain(a)), ("N", Plain(CPediaWords.Figure(strength1))), ("UNDER1", Under(leaders1)), ("M", Plain(CPediaWords.Figure(strength2))),
					("B", Plain(f)), ("UNDER2", Under(leaders2)))
				: w.Runs("OHP_FORCES_OTHER", "The $A$ forces opened the fight$UNDER1$; the $B$ forces met it$UNDER2$.",
					("A", Plain(a)), ("UNDER1", Under(leaders1)), ("B", Plain(f)), ("UNDER2", Under(leaders2)))));
		page.Sections.Add(background);

		// The battle, engagement by engagement.
		long CampLost(int engagement, int camp) => Figure(engagement, camp);
		string Tell(int i)
		{
			var e = r.Eng(list[i]);
			bool firstCamp = r.Camp(e.Number, 1) == 1;
			string att = firstCamp ? a : f, def = firstCamp ? f : a;
			bool? won = e.Winner == 0 ? null : r.Camp(e.Number, e.Winner) == (firstCamp ? 1 : 2);
			bool againSame = i > 0 && r.Camp(list[i - 1], 1) == r.Camp(e.Number, 1);
			string verb = i == 0 ? w.Text("OHP_ENG_OPENED", "$ATT$ forces attacked the $DEF$ positions", ("ATT", att), ("DEF", def))
				: firstCamp ? (againSame ? w.Text("OHP_ENG_AGAIN", "$ATT$ forces attacked again", ("ATT", att)) : w.Text("OHP_ENG_RETURNED", "$ATT$ forces returned to the attack", ("ATT", att)))
				: w.Text("OHP_ENG_COUNTER", "$ATT$ forces counter-attacked", ("ATT", att));
			string result = won is null ? w.Text("OHP_ENG_NO_RESULT", "without result") : won.Value
				? (i == 0 ? w.Text("OHP_ENG_CARRIED", "and carried them") : w.Text("OHP_ENG_BROKE", "and broke through"))
				: (i == 0 ? w.Text("OHP_ENG_THROWN", "and were thrown back") : w.Text("OHP_ENG_BEATEN", "but were beaten off"));
			long lostAtt = CampLost(e.Number, firstCamp ? 1 : 2), lostDef = CampLost(e.Number, firstCamp ? 2 : 1);
			return w.Text("OHP_ENG_SENTENCE", "On $DATE$ $VERB$ $RESULT$; they lost $N$, the $DEF$ side $M$. ",
				("DATE", i == 0 ? w.Date(e.Start) : DayMonth(w, e.Start)), ("VERB", verb), ("RESULT", result), ("N", Losses(lostAtt)),
				("M", Losses(lostDef)), ("DEF", def));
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
			course = Tell(0) + Tell(1) + w.Text("OHP_ENG_MIDDLE", "Between $FROM$ and $TO$ $N$ more assaults followed, $FAILED$ of them beaten off. ",
				("FROM", w.Date(middle[0].Start)), ("TO", w.Date(middle[^1].End)), ("N", w.Count(middle.Count)), ("FAILED", w.Count(failed))) + Tell(list.Count - 1);
		}
		page.Sections.Add(new CPediaSection(w.Text("OHP_SECTION_BATTLE", "Battle")).Text(Plain(course.Trim())));

		var aftermath = new CPediaSection(w.Text("OHP_SECTION_AFTERMATH", "Aftermath"));
		aftermath.Text(Plain((over ? w.Text("OHP_AFTERMATH_ENDED", "The battle ended on $DATE$ $OUTCOME$, $N$ after it began. ",
				("DATE", w.Date(end)), ("OUTCOME", outcome), ("N", w.Counted((end - first.Start + 23) / 24, "OHP_N_DAYS", "day", "days"))) : w.Text("OHP_AFTERMATH_GOING", "The battle was still being fought. "))
			+ w.Text("OHP_AFTERMATH_LOSSES", "In all, $A$ forces lost $N$ and $B$ forces $M$.", ("A", a), ("N", Losses(LostBy(1))), ("B", f), ("M", Losses(LostBy(2))))));
		page.Sections.Add(aftermath);

		// Statistics.
		var ground = new CPediaSection(w.Text("OHP_STAT_GROUND", "Ground and weather"));
		ground.Text(Plain((province.Terrain is { } pt ? w.Text("OHP_STAT_TERRAIN", "$TERRAIN$: attackers $A$%, defenders $D$%. ", ("TERRAIN", terrain),
				("A", Signed(pt.Attack.Raw / 10)), ("D", Signed(pt.Defence.Raw / 10))) : "")
			+ (province.Points > 0 ? w.Text("OHP_STAT_VP", "$N$ victory points. ", ("N", province.Points.ToString())) : "")
			+ w.Text("OHP_STAT_WEATHER", "At the first attack $T$ °C; between $LOW$ and $HIGH$ °C over its engagements; $NIGHT$ at night, $SNOW$ in snow, $RAIN$ in rain.",
				("T", (first.Temperature / 1000).ToString()), ("LOW", (list.Min(n => r.Eng(n).Temperature) / 1000).ToString()),
				("HIGH", (list.Max(n => r.Eng(n).Temperature) / 1000).ToString()), ("NIGHT", w.CountNone(list.Count(n => r.Eng(n).Night == 1))),
				("SNOW", w.CountNone(list.Count(n => r.Eng(n).Weather is 6 or 7))), ("RAIN", w.CountNone(list.Count(n => r.Eng(n).Weather is 4 or 5))))));
		page.Statistics.Add(ground);
		if (list.Count > 1)
		{
			var engagements = new CPediaSection(w.Text("OHP_STAT_ENGAGEMENTS", "Engagements"));
			var table = new CPediaTable();
			table.Columns.AddRange(new[] { (w.Text("OHP_COL_DATES", "Dates"), false), (w.Text("OHP_COL_ATTACKED", "Attacked"), false), (w.Text("OHP_COL_WON", "Won"), false),
				(w.Text("OHP_COL_LOSSES_OF", "$ADJ$ losses", ("ADJ", a)) + (land ? "" : " (" + lossesHeader.ToLowerInvariant() + ")"), true),
				(w.Text("OHP_COL_LOSSES_OF", "$ADJ$ losses", ("ADJ", f)) + (land ? "" : " (" + lossesHeader.ToLowerInvariant() + ")"), true) });
			foreach (int n in list)
			{
				var e = r.Eng(n);
				table.Rows.Add((new List<List<CPediaRun>>
				{
					Plain(w.Span(e.Start, e.End)), Plain(r.Camp(n, 1) == 1 ? a : f), Plain(e.Winner == 0 ? "–" : r.Camp(n, e.Winner) == 1 ? a : f),
					Plain(CPediaWords.Figure(CampLost(n, 1))), Plain(CPediaWords.Figure(CampLost(n, 2))),
				}, false));
			}
			engagements.Blocks.Add(new CPediaBlock { Table = table });
			page.Statistics.Add(engagements);
		}
		var order = new CPediaSection(w.Text("OHP_STAT_ORDER", "Order of battle"));
		foreach ((int camp, string adj) in new[] { (1, a), (2, f) })
		{
			var table = new CPediaTable();
			// A unit's losses: men on land, its strength elsewhere - which ship of a fleet went down is not told by fleet.
			table.Columns.AddRange(new[] { (w.Text("OHP_COL_UNIT", "Unit"), false), (w.Text("OHP_COL_COUNTRY", "Country"), false),
				(land ? w.Text("OHP_COL_MEN_LOST", "Men lost") : w.Text("OHP_COL_STRENGTH_LOST", "Strength lost"), true), (w.Text("OHP_COL_ENGAGEMENTS", "Engagements"), true) });
			foreach (var pair in byUnit.Where(p => p.Key.Camp == camp).OrderByDescending(p => p.Value.Lost))
			{
				table.Rows.Add((new List<List<CPediaRun>> { Unit(r, pair.Key.Unit), Country(r, pair.Value.Owner),
					Plain(CPediaWords.Figure(land ? CPediaRecord.Men(pair.Value.Lost) : pair.Value.Lost / 1000)), Plain(pair.Value.In.Count.ToString()) }, false));
			}
			order.Blocks.Add(new CPediaBlock { Subheading = adj, Table = table });
		}
		page.Statistics.Add(order);
		return page;
	}

	private static string Signed(long percent) => percent >= 0 ? "+" + percent : "−" + Math.Abs(percent);

	private static string DayMonth(CPediaWords w, long hour)
	{
		var d = OpenHOI3.Sim.CDate.FromDayNumber((int)(hour / OpenHOI3.Sim.CGameState.HoursPerDay));
		return $"{d.Day} {w.Month(d.Month)}";
	}

	/// <summary>A weather picture (<c>EWeatherPicture</c>, 1 to 7) as the game names it, and night.</summary>
	public static string Sky(CPediaWords w, int picture, bool night)
	{
		string key = picture switch
		{
			7 => "WEATHER_SNOW_STORM", 6 => "WEATHER_SNOW", 5 => "WEATHER_STORM", 4 => "WEATHER_RAIN", 3 => "WEATHER_CLOUD", 2 => "WEATHER_PARTIAL_CLOUD", _ => "WEATHER_CLEAR_SKY",
		};
		string sky = w.Has(key) ? w.Game(key) : key;
		return night ? w.Text("OHP_SKY_AT_NIGHT", "$SKY$, night", ("SKY", sky)) : sky;
	}

	/// <summary>A weather picture as a sentence says it: the game's names are labels, not phrases.</summary>
	private static string SkyPhrase(CPediaWords w, int picture) => picture switch
	{
		2 => w.Text("OHP_SKY_2", "under scattered cloud"),
		3 => w.Text("OHP_SKY_3", "under overcast skies"),
		4 => w.Text("OHP_SKY_4", "in rain"),
		5 => w.Text("OHP_SKY_5", "in a storm"),
		6 => w.Text("OHP_SKY_6", "in snow"),
		7 => w.Text("OHP_SKY_7", "in a blizzard"),
		_ => w.Text("OHP_SKY_1", "under clear skies"),
	};

	private static string Ground(CPediaWords w, int frozen, int mud) => frozen > 0 ? w.Text("OHP_GROUND_FROZEN", "frozen")
		: mud > 0 ? w.Text("OHP_GROUND_MUDDY", "muddy") : w.Text("OHP_GROUND_DRY", "dry");

	/// <summary>A temperature in words: the bands are this fork's, judged on the game's figures (its cold attrition below -10).</summary>
	private static string Warmth(CPediaWords w, double c) => c < -10 ? w.Text("OHP_WARMTH_BITTER", "bitter cold") : c < -1 ? w.Text("OHP_WARMTH_COLD", "cold")
		: c < 10 ? w.Text("OHP_WARMTH_COOL", "cool weather") : c < 22 ? w.Text("OHP_WARMTH_MILD", "mild weather")
		: c < 30 ? w.Text("OHP_WARMTH_HEAT", "heat") : w.Text("OHP_WARMTH_SEARING", "searing heat");

	/// <summary>A season (<c>CProvince.Climate</c>, 1 to 5) in words.</summary>
	private static string Season(CPediaWords w, int season) => season switch
	{
		1 => w.Text("OHP_SEASON_1", "late winter"), 2 => w.Text("OHP_SEASON_2", "spring"), 3 => w.Text("OHP_SEASON_3", "summer"),
		4 => w.Text("OHP_SEASON_4", "autumn"), _ => w.Text("OHP_SEASON_5", "winter"),
	};
}
