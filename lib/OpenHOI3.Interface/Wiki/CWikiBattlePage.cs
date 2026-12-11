using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A battle's page (<c>docs/mechanics/wiki.md</c>, section 4): its infobox - when, where, the ground and the weather in
/// words and figures, its sides, commanders, strength and losses - and its background, its course told engagement by
/// engagement (runs of one side's attacks to one end a sentence, a long one's middle summed up) and its aftermath; in its
/// statistics, each engagement's conditions and losses, and each side's units with what each lost.
/// </summary>
public static class CWikiBattlePage
{
	/// <summary>
	/// A side's cell of an infobox's strength row: "7,012 men at the start", and below it, where it was larger, "29,214 men
	/// at most" - a battle's - or, given the hour of that most, "29,214 men at most (1 Jul 1950)", a campaign's. A side of
	/// nobody at the start - a campaign's invader still at sea - has no start line, only its most.
	/// </summary>
	public static List<CWikiRun> Strength(CWikiWords w, long start, long greatest, long? on = null)
	{
		List<CWikiRun> runs = start > 0
			? Plain(w.Text("WIKI_N_MEN_AT_START", "$N$ men at the start", ("N", CWikiWords.Figure(start))))
			: new List<CWikiRun>();
		if (greatest > start)
		{
			if (runs.Count > 0)
			{
				runs.AddRange(Plain("\n"));
			}
			runs.AddRange(Plain(on is long hour
				? w.Text("WIKI_N_MEN_AT_MOST_ON", "$N$ men at most ($DATE$)", ("N", CWikiWords.Figure(greatest)), ("DATE", w.ShortDate(hour)))
				: w.Text("WIKI_N_MEN_AT_MOST", "$N$ men at most", ("N", CWikiWords.Figure(greatest)))));
		}
		return runs;
	}

	public static CWikiPage? Build(CWikiRecord r, int battle) => Build(r, battle, null);

	public static CWikiPage? Build(CWikiRecord r, int battle, CWikiAccess? access)
	{
		if (!r.IsEngagement(battle))
		{
			return null;
		}
		battle = r.BattleOf(battle);
		EWikiBattleAccess mode = access?.BattleAccess(battle) ?? EWikiBattleAccess.Full;
		if (mode == EWikiBattleAccess.Hidden)
		{
			return null;
		}
		bool restricted = access is { FullAccess: false } && mode != EWikiBattleAccess.Full;
		bool publicSummary = restricted && mode == EWikiBattleAccess.PublicSummary;
		bool participantLive = restricted && mode == EWikiBattleAccess.ParticipantLive;
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit"), sunk = r.T("ship_sunk");
		IReadOnlyList<int> list = r.EngagementsOf(battle);
		var first = r.Eng(list[0]);
		long end = r.BattleEnd(battle);
		bool over = r.BattleOver(battle);
		int victor = r.Victor(battle);
		bool land = first.Kind == ECombatKind.Land, naval = first.Kind == ECombatKind.Naval;
		List<string> camp1 = r.CampCountries(battle, 1), camp2 = r.CampCountries(battle, 2);
		bool camp1Exact = !restricted || (participantLive && camp1.Any(access!.IsAllied));
		bool camp2Exact = !restricted || (participantLive && camp2.Any(access!.IsAllied));
		bool CampExact(int camp) => camp == 1 ? camp1Exact : camp2Exact;
		string CampLead(int camp) => (camp == 1 ? camp1 : camp2).FirstOrDefault() ?? "";
		int provIntel = access?.ProvinceIntel(first.Province) ?? OpenHOI3.Sim.Intelligence.CProvinceIntel.Most;
		bool CanSeeCampCommanders(int camp) => !restricted || (participantLive && (CampExact(camp) || over || provIntel >= 5));
		bool CanSeeExactStrength(int camp) => !restricted || (participantLive && (CampExact(camp) || provIntel >= 7));
		string EstShort(string lead, long trueValue, int salt)
		{
			long? est = access!.EstimatedFigure(lead, trueValue, salt);
			return est is long v ? "~" + CWikiWords.Figure(v) : "?";
		}
		// Each camp by its countries' adjectives, each once ("Chinese", not "Chinese and Chinese"), or by the faction all of
		// them were in as it began ("Axis"); where both camps are named alike - a civil war's - by their countries' names.
		// Where a camp is a faction with no adjective, the page's sentences are phrased around the camps' names (`nouns`).
		(CWikiCamp a, CWikiCamp f) = CWikiCampName.OfBattle(r, battle);
		bool nouns = CWikiCamp.Nouns(a, f);
		var campOf = camp1.ToDictionary(tag => tag, _ => 1);
		foreach (string tag in camp2)
		{
			campOf.TryAdd(tag, 2);
		}

		// Each camp's units over the engagements - what each lost, its strength summed exact and made men once as everywhere,
		// and the record's own count for an engagement still being fought.
		var byUnit = new Dictionary<(int Camp, int Unit), (string Owner, long Raw, long Men, HashSet<int> In)>();
		var lossRows = new List<(int Engagement, int Camp, int Unit, long Raw)>();
		void Add(int engagement, int camp, int unit, string owner, long lost)
		{
			var key = (camp, unit);
			(string Owner, long Raw, long Men, HashSet<int> In) was = byUnit.GetValueOrDefault(key, (owner, 0L, 0L, new HashSet<int>()));
			was.In.Add(engagement);
			byUnit[key] = (was.Owner, was.Raw + lost, CWikiRecord.Men(was.Raw + lost), was.In);
			lossRows.Add((engagement, camp, unit, lost));
		}
		foreach (int engagement in list)
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), engagement))
			{
				Add(engagement, r.UnitCamp(units, row), units[row, CWikiRecord.C(units, "unit")],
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
		List<CWikiRun> Losses(IEnumerable<int> engagements, int camp)
		{
			var set = new HashSet<int>(engagements);
			var rows = lossRows.Where(x => x.Camp == camp && set.Contains(x.Engagement)).ToList();
			long men = CWikiRecord.Men(rows.Where(x => !IsAir(x.Unit) && !IsFleet(x.Unit)).Sum(x => x.Raw));
			long air = rows.Where(x => IsAir(x.Unit)).Sum(x => x.Raw) / 1000;
			// The camp's ships sunk, in the order they went: a few named, as an encyclopedia's infobox lists its losses.
			var lostShips = set.OrderBy(n => n).SelectMany(n => sunk.Where(CWikiRecord.C(sunk, "battle"), n))
				.Where(row => campOf.GetValueOrDefault(r.Text(sunk[row, CWikiRecord.C(sunk, "owner")])) == camp).OrderBy(row => row).ToList();
			int ships = lostShips.Count;
			bool armyFought = land || rows.Any(x => !IsAir(x.Unit) && !IsFleet(x.Unit));
			bool airFought = rows.Any(x => IsAir(x.Unit)) || first.Kind == ECombatKind.Air;
			bool fleetFought = naval || rows.Any(x => IsFleet(x.Unit));
			var parts = new List<List<CWikiRun>>();
			if (armyFought)
			{
				parts.Add(Plain(CWikiWarPage.MenText(w, men)));
			}
			if (fleetFought)
			{
				// A fleet that lost no ship may still have been hurt: its damage, in strength.
				long damage = rows.Where(x => IsFleet(x.Unit)).Sum(x => x.Raw) / 1000;
				string lost = w.Counted(ships, "WIKI_N_SHIPS", "ship", "ships", none: true);
				parts.Add(Plain(ships == 0 && damage > 0 ? w.Text("WIKI_SHIPS_DAMAGED", "$SHIPS$ ($N$ strength in damage)", ("SHIPS", lost), ("N", CWikiWords.Figure(damage))) : lost));
			}
			if (airFought)
			{
				parts.Add(Plain(w.Text("WIKI_N_AIR_STRENGTH", "$N$ air strength", ("N", CWikiWords.Figure(air)))));
			}
			var said = parts.Count == 0 ? Plain(w.Text("WIKI_NOTHING", "nothing")) : List(w, parts);
			// The ships themselves on a line below, a few: a convoy's, which has no page, by its name alone.
			if (fleetFought && ships > 0 && ships <= CWikiShipwrecksPage.NamedAtMost)
			{
				said.AddRange(Plain("\n"));
				said.AddRange(List(w, lostShips.Select(row => sunk[row, CWikiRecord.C(sunk, "brigade")])
					.Select(ship => r.IsConvoyShip(ship) ? Plain(r.ShipName(ship)) : Ship(r, ship))));
			}
			return said;
		}
		// What a camp's losses tell, for the band over them: whether they give its men, and whether it lost ships, ship
		// strength or air strength - or gives them alone, with no men.
		(bool Men, bool Materiel) Tells(IEnumerable<int> engagements, int camp)
		{
			var set = new HashSet<int>(engagements);
			var rows = lossRows.Where(x => x.Camp == camp && set.Contains(x.Engagement)).ToList();
			bool army = land || rows.Any(x => !IsAir(x.Unit) && !IsFleet(x.Unit));
			bool sunkAny = set.Any(n => sunk.Where(CWikiRecord.C(sunk, "battle"), n).Any(row => campOf.GetValueOrDefault(r.Text(sunk[row, CWikiRecord.C(sunk, "owner")])) == camp));
			bool other = naval || rows.Any(x => IsFleet(x.Unit)) || rows.Any(x => IsAir(x.Unit)) || first.Kind == ECombatKind.Air;
			// As the box shows them: air strength and a fleet's damage in whole points.
			bool hurt = rows.Where(x => IsAir(x.Unit)).Sum(x => x.Raw) / 1000 > 0 || rows.Where(x => IsFleet(x.Unit)).Sum(x => x.Raw) / 1000 > 0;
			return (army, sunkAny || hurt || (!army && other));
		}
		// A camp's losses as one figure, in the battle's own terms: men on land and under ground attack, ships sunk at sea and
		// in attacks on shipping, air strength in the air.
		long Measure(IEnumerable<int> engagements, int camp)
		{
			var set = new HashSet<int>(engagements);
			var rows = lossRows.Where(x => x.Camp == camp && set.Contains(x.Engagement)).ToList();
			return first.Kind switch
			{
				ECombatKind.Land or ECombatKind.LandBombing => CWikiRecord.Men(rows.Where(x => !IsAir(x.Unit) && !IsFleet(x.Unit)).Sum(x => x.Raw)),
				ECombatKind.Naval or ECombatKind.NavalBombing => set.Sum(n => sunk.Where(CWikiRecord.C(sunk, "battle"), n)
					.Count(row => campOf.GetValueOrDefault(r.Text(sunk[row, CWikiRecord.C(sunk, "owner")])) == camp)),
				_ => rows.Where(x => IsAir(x.Unit)).Sum(x => x.Raw) / 1000,
			};
		}
		// Each camp's commanders, the most involved over all its engagements first (CWikiBattleCommanders).
		List<int> leaders1 = CWikiBattleCommanders.Ranked(r, list, 1), leaders2 = CWikiBattleCommanders.Ranked(r, list, 2);
		long strength1 = first.AttackerStrength / 10, strength2 = first.DefenderStrength / 10;
		// The most each camp had at the start of a day of fighting, where every engagement's days are known.
		long[]? most = land ? CWikiBattleStrength.Most(r, list) : null;
		long most1 = most is null ? 0 : most[0] / 10, most2 = most is null ? 0 : most[1] / 10;
		var province = r.State.Province(first.Province);
		string terrain = province.Terrain is { } t ? w.Game(t.Name) : "";
		CWikiCampaign? campaign = r.CampaignOf(battle);
		if (campaign is not null && access is { FullAccess: false } && !access.IsCampaignVisible(campaign.Id))
		{
			campaign = null;
		}
		var taken = land ? r.ControlOf(first.Province).Where(c => c.Hour >= first.Start && c.Hour <= end + 48 && camp1.Contains(c.To)).ToList() : new();

		string kind = CWikiWarPage.KindName(w, first.Kind);
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Battle, battle.ToString()), r.BattleName(battle))
		{
			Kind = w.Text("WIKI_KIND_BATTLE", "Battle · $KIND$", ("KIND", kind)),
			InfoboxTitle = r.BattleName(battle),
			MapProvince = first.Province,
			InfoboxMap = publicSummary ? null : CWikiBattleMap.Scene(r, battle),
		};
		if (publicSummary)
		{
			page.Hatnotes.Add(Plain(w.Text("WIKI_BATTLE_INTEL_SUMMARY_HATNOTE",
				"Detailed commanders, units and casualty figures for this foreign battle have not yet been confirmed by intelligence.")));
		}
		else if (participantLive)
		{
			page.Hatnotes.Add(Plain(w.Text("WIKI_BATTLE_INTEL_LIVE_HATNOTE",
				"Enemy strength, commanders and casualty figures for this battle are combat and espionage estimates until intelligence confirms them.")));
		}
		if (CWikiHatnotes.OtherBattles(r, battle) is { } namesakes && !publicSummary)
		{
			page.Hatnotes.Add(namesakes);
		}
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
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"), Value = Plain(over ? w.Span(first.Start, end) : w.OpenSpan(first.Start)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_LOCATION", "Location"), Value = Province(r, first.Province) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RESULT", "Result"), Value = Plain(victor == 0
			? (over ? w.Text("WIKI_INCONCLUSIVE", "Inconclusive") : w.Text("WIKI_ONGOING_CAP", "Ongoing"))
			: CWikiBattleGrade.Result(r, battle, victor == 1 ? a : f)) });
		if (taken.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TERRITORY", "Territorial changes"),
				Value = w.Runs("WIKI_TOOK", "$C$ took $PLACE$", ("C", CWikiWarPage.Named(r, taken[^1].To, capital: true)), ("PLACE", Plain(r.Province(first.Province)))) });
		}
		// The ground and the sky as an encyclopedia's infobox names them: the terrain by its name alone, its effect on the
		// fighting being the analysis's to tell; the place's worth; the cold or heat.
		if (land && terrain.Length > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TERRAIN", "Terrain"), Value = Plain(terrain) });
		}
		if (province.Points > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_VP", "Victory points"), Value = Plain(CWikiWords.Figure(province.Points)) });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_WEATHER", "Weather"), Value = Plain(Sky(w, first.Weather, first.Night == 1)) });
		long low = list.Min(n => r.Eng(n).Temperature) / 1000, high = list.Max(n => r.Eng(n).Temperature) / 1000;
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TEMPERATURE", "Temperature"), Value = Plain(low == high
			? w.Text("WIKI_CELSIUS", "$T$ °C", ("T", Celsius(first.Temperature / 1000)))
			: w.Text("WIKI_CELSIUS_RANGE", "$T$ °C ($RANGE$)", ("T", Celsius(first.Temperature / 1000)),
				("RANGE", low >= 0 ? $"{low}–{high}" : w.Text("WIKI_LOW_TO_HIGH", "$LOW$ to $HIGH$", ("LOW", Celsius(low)), ("HIGH", Celsius(high)))))) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = Lines(r, camp1), Right = Lines(r, camp2) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CWikiRun> LeaderLines(List<int> l, int camp) => !CanSeeCampCommanders(camp) ? Plain("?")
			: l.Count == 0 ? Plain("–") : l.Take(3).Select((x, i) => i == 0 ? Leader(r, x) : Join(Plain("\n"), Leader(r, x))).SelectMany(x => x).ToList();
		page.Infobox.Add(new CWikiInfoRow { Left = LeaderLines(leaders1, 1), Right = LeaderLines(leaders2, 2) });
		if (land)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_STRENGTH", "Strength"), Band = true });
			List<CWikiRun> StrengthCell(int camp, long startVal, long mostVal)
			{
				if (publicSummary)
				{
					return Plain("?");
				}
				if (CanSeeExactStrength(camp))
				{
					return Strength(w, startVal, mostVal);
				}
				long? estStart = access!.EstimatedFigure(CampLead(camp), startVal, battle);
				return estStart is long v
					? Plain(w.Text("WIKI_EST_MEN_AT_START", "~$N$ men (est.)", ("N", CWikiWords.Figure(v))))
					: Plain("?");
			}
			// Men as the first engagement began; below, where it was larger, the most at the start of any day of fighting.
			page.Infobox.Add(new CWikiInfoRow { Left = StrengthCell(1, strength1, most1), Right = StrengthCell(2, strength2, most2) });
		}
		// Headed by what it tells: a land battle's men alone "Casualties", a naval battle's ships alone "Losses".
		(bool Men, bool Materiel) tells1 = Tells(list, 1), tells2 = Tells(list, 2);
		page.Infobox.Add(new CWikiInfoRow { Label = CWikiLossesHeading.Text(w, tells1.Men || tells2.Men, tells1.Materiel || tells2.Materiel), Band = true });
		List<CWikiRun> LossCell(int camp)
		{
			if (publicSummary)
			{
				return Plain("?");
			}
			if (CampExact(camp))
			{
				return Losses(list, camp);
			}
			string lead = CampLead(camp);
			var set = new HashSet<int>(list);
			var rows = lossRows.Where(x => x.Camp == camp && set.Contains(x.Engagement)).ToList();
			long men = CWikiRecord.Men(rows.Where(x => !IsAir(x.Unit) && !IsFleet(x.Unit)).Sum(x => x.Raw));
			long air = rows.Where(x => IsAir(x.Unit)).Sum(x => x.Raw) / 1000;
			bool armyFought = land || rows.Any(x => !IsAir(x.Unit) && !IsFleet(x.Unit));
			bool airFought = rows.Any(x => IsAir(x.Unit)) || first.Kind == ECombatKind.Air;
			bool fleetFought = naval || rows.Any(x => IsFleet(x.Unit));
			var parts = new List<List<CWikiRun>>();
			if (armyFought)
			{
				long? estMen = access!.EstimatedFigure(lead, men, battle + 1000);
				parts.Add(Plain(estMen is long v ? w.Text("WIKI_EST_MEN", "~$N$ men (est.)", ("N", CWikiWords.Figure(v))) : "?"));
			}
			if (fleetFought)
			{
				var lostShips = set.OrderBy(n => n).SelectMany(n => sunk.Where(CWikiRecord.C(sunk, "battle"), n))
					.Where(row => campOf.GetValueOrDefault(r.Text(sunk[row, CWikiRecord.C(sunk, "owner")])) == camp
						&& access!.IsShipKnown(sunk[row, CWikiRecord.C(sunk, "brigade")])).OrderBy(row => row).ToList();
				parts.Add(Plain(w.Counted(lostShips.Count, "WIKI_N_SHIPS", "ship", "ships", none: true)));
			}
			if (airFought)
			{
				long? estAir = access!.EstimatedFigure(lead, air, battle + 1001);
				parts.Add(Plain(estAir is long v ? w.Text("WIKI_EST_AIR", "~$N$ air strength (est.)", ("N", CWikiWords.Figure(v))) : "?"));
			}
			return parts.Count == 0 ? Plain("?") : List(w, parts);
		}
		page.Infobox.Add(r.LossesOpen(battle) ? new CWikiInfoRow { Left = Plain("–"), Right = Plain("–") }
			: new CWikiInfoRow { Left = LossCell(1), Right = LossCell(2) });
		// The campaign's battles about this one, as an encyclopedia's campaign box: this one bold, the list behind a link.
		// A battle at sea of a campaign on land among its battles at sea, as the campaign's box lists them apart.
		List<int>? its = campaign is null ? null : (campaign.Battles.Contains(battle) ? campaign.Battles : campaign.SeaBattles)
			.Where(b => access?.IsBattleVisible(b) ?? true).ToList();
		if (campaign is not null && its is not null && its.Count > 0)
		{
			int at = its.IndexOf(battle);
			if (at >= 0)
			{
				int from = Math.Max(0, at - 2), to = Math.Min(its.Count, at + 3);
				var box = new List<CWikiRun>();
				for (int i = from; i < to; i++)
				{
					box.AddRange(i == at ? Bold(r.BattleName(its[i])) : Battle(r, its[i]));
					box.Add(CWikiRun.Plain("\n"));
				}
				int visCount = access is { FullAccess: false }
					? campaign.AllBattles.Count(access.IsBattleVisible)
					: campaign.Battles.Count + campaign.SeaBattles.Count;
				box.Add(new CWikiRun(w.Text("WIKI_ALL_BATTLES", "all $N$ battles", ("N", visCount.ToString())),
					new CWikiAddress(EWikiKind.Battles, $"campaign-{campaign.Id}")));
				page.Infobox.Add(new CWikiInfoRow { Label = campaign.Display, Band = true });
				page.Infobox.Add(new CWikiInfoRow { Left = box, Right = new() });
			}
		}

		// The victory graded as the infobox grades it: "in a decisive Axis victory".
		string won = victor != 0 ? CWikiBattleGrade.Phrase(r, battle, victor == 1 ? a : f) : "";
		string outcome = victor != 0 ? w.Text("WIKI_IN_RESULT", "in $A$ $RESULT$", ("A", w.A(won)), ("RESULT", won))
			: over ? w.Text("WIKI_WITH_NEITHER", "with neither side prevailing") : w.Text("WIKI_STILL_UNDECIDED", "still undecided");
		// One still being fought is told in the present perfect: it has no end yet.
		bool sides = camp1.Count > 1 || camp2.Count > 1;
		page.Lead.AddRange(w.Runs(!over ? (sides ? "WIKI_BATTLE_LEAD_GOING_SIDES" : "WIKI_BATTLE_LEAD_GOING") : sides ? "WIKI_BATTLE_LEAD_SIDES" : "WIKI_BATTLE_LEAD",
			!over
				? (sides ? "The $NAME$ has been fought $AT$ $DATES$, between $A$ on one side and $B$ on the other$WAR$."
					: "The $NAME$ has been fought $AT$ $DATES$, between $A$ and $B$$WAR$.")
				: sides ? "The $NAME$ was fought $AT$, $DATES$, between $A$ on one side and $B$ on the other$WAR$. It ended $OUTCOME$."
				: "The $NAME$ was fought $AT$, $DATES$, between $A$ and $B$$WAR$. It ended $OUTCOME$.",
			("NAME", Bold(r.BattleName(battle))),
			("AT", province.IsSea ? Join(Plain(w.Text("WIKI_IN_THE", "in the ")), Province(r, first.Province)) : Join(Plain(w.Text("WIKI_AT", "at ")), Province(r, first.Province))),
			("DATES", Plain(over ? w.Span(first.Start, end) : w.Text("WIKI_SINCE_DATE", "since $DATE$", ("DATE", w.Date(first.Start))))),
			("A", List(w, camp1.Select(c => Prose(r, c)))), ("B", List(w, camp2.Select(c => Prose(r, c)))),
			// The campaign it was fought in, as the infobox names it: ", part of the Polish campaign of the War of ...".
			("WAR", first.War == 0 ? new()
				: campaign is not null ? Join(Plain(w.Text("WIKI_COMMA_PART_OF", ", part of the ")), CWikiBattlesPage.CampaignLink(r, campaign), Plain(w.Text("WIKI_OF_THE", " of the ")), War(r, first.War))
				: Join(Plain(w.Text("WIKI_COMMA_PART_OF", ", part of the ")), War(r, first.War))), ("OUTCOME", Plain(over ? outcome : w.Text("WIKI_STILL_UNDECIDED", "still undecided")))));

		// For PublicSummary, return after the public lead + public aftermath (no commanders, strength, casualties, units, or analysis).
		if (publicSummary)
		{
			var summaryAfter = new List<CWikiRun>();
			if (land && over)
			{
				var changes = r.ControlOf(first.Province);
				List<string>? victors = victor == 1 ? camp1 : victor == 2 ? camp2 : null;
				string? holder = victors is null ? null : changes.FirstOrDefault(c => c.Hour >= end && c.Hour <= end + 48 && victors.Contains(c.To)).To;
				holder ??= changes.LastOrDefault(c => c.Hour <= end).To ?? changes.FirstOrDefault(c => c.Hour > end).From;
				holder ??= r.FirstHolder(first.Province);
				if (!string.IsNullOrEmpty(holder))
				{
					summaryAfter.AddRange(w.Runs("WIKI_AFTER_HELD", "After the battle $PLACE$ was held by $C$. ", ("PLACE", Plain(r.Province(first.Province))), ("C", Prose(r, holder))));
				}
			}
			int nextVis = r.AllBattles().Where(b => b != battle && r.Eng(b).Province == first.Province && r.Eng(b).Kind == first.Kind && r.Eng(b).Start > first.Start
				&& access!.IsBattleVisible(b)).OrderBy(b => r.Eng(b).Start).FirstOrDefault();
			if (nextVis != 0)
			{
				summaryAfter.AddRange(w.Runs("WIKI_AFTER_NEXT_THERE", "The next battle there was the $B$, on $DATE$. ", ("B", Battle(r, nextVis)), ("DATE", Plain(w.Date(r.Eng(nextVis).Start)))));
			}
			if (summaryAfter.Count > 0)
			{
				page.Sections.Add(new CWikiSection(w.Text("WIKI_SECTION_AFTERMATH", "Aftermath")).Text(summaryAfter));
			}
			CWikiNavbox.AddBattle(r, page, battle);
			return page;
		}

		// Background: the ground on land, the sky and the season everywhere, the forces.
		// The opening's forces under the commander each side had in its first engagement, the battle's first, by the infobox's
		// rule over that engagement alone: none named where none of its units there had a leader - not the one most involved
		// over the battle, who may have come later.
		List<CWikiRun> Under(int camp)
		{
			if (!CanSeeCampCommanders(camp))
			{
				return new();
			}
			int leader = CWikiBattleCommanders.Ranked(r, new[] { first.Number }, camp).FirstOrDefault();
			return leader == 0 ? new() : Join(Plain(w.Text("WIKI_UNDER", " under ")), Leader(r, leader));
		}
		string StrengthWord(int camp, long val) => CanSeeExactStrength(camp) ? CWikiWords.Figure(val) : EstShort(CampLead(camp), val, battle);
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
				? CWikiCamp.Runs(w, nouns, "WIKI_FORCES", "The $A$ attack opened with $N$ troops$UNDER1$; $M$ $B$ troops held the ground$UNDER2$.",
					"The attack by $A$ opened with $N$ troops$UNDER1$; $M$ troops of $B$ held the ground$UNDER2$.",
					("A", Plain(a.Word(nouns))), ("N", Plain(StrengthWord(1, strength1))), ("UNDER1", Under(1)), ("M", Plain(StrengthWord(2, strength2))),
					("B", Plain(f.Word(nouns))), ("UNDER2", Under(2)))
					.Concat(!participantLive && (most1 > strength1 || most2 > strength2)
						? Plain(CWikiCamp.Text(w, nouns, "WIKI_FORCES_MOST", " At the start of a day of fighting, the $A$ troops numbered at most $N$, the $B$ $M$.",
							" At the start of a day of fighting, the troops of $A$ numbered at most $N$, those of $B$ $M$.",
							("A", a.Word(nouns)), ("N", CWikiWords.Figure(Math.Max(most1, strength1))), ("B", f.Word(nouns)), ("M", CWikiWords.Figure(Math.Max(most2, strength2)))))
						: new()).ToList()
				: CWikiCamp.Runs(w, nouns, "WIKI_FORCES_OTHER", "The $A$ forces opened the fight$UNDER1$; the $B$ forces met it$UNDER2$.",
					"The forces of $A$ opened the fight$UNDER1$; those of $B$ met it$UNDER2$.",
					("A", Plain(a.Word(nouns))), ("UNDER1", Under(1)), ("B", Plain(f.Word(nouns))), ("UNDER2", Under(2)))));
		page.Sections.Add(background);
		if (!participantLive)
		{
			CWikiOpposingForces.Add(r, page, battle);
		}

		// The battle in words, engagement by engagement - its figures are in the statistics' table. After the first sentence the
		// side that attacked before is "they"; a run of engagements in which the same side attacked to the same end is one
		// sentence: "On 30 October, 15 and 25 November they attacked again and broke through each time."
		var told = list.Select(n => r.Eng(n)).Select(e => (E: e, Att: r.Camp(e.Number, 1), Won: e.Winner == 0 ? (bool?)null : r.Camp(e.Number, e.Winner) == r.Camp(e.Number, 1))).ToList();
		var groups = new List<List<int>>();
		for (int i = 0; i < told.Count; i++)
		{
			if (i >= 2 && groups[^1][0] != 0 && told[i].Att == told[i - 1].Att && told[i].Won == told[i - 1].Won && told[i].E.Kind == told[i - 1].E.Kind)
			{
				groups[^1].Add(i);
			}
			else
			{
				groups.Add(new List<int> { i });
			}
		}
		int toldYear = -1;
		// Days in a list, a month named once and a year where it is not the one last told: "30 October, 15 and 25 November";
		// three days or more one after another as a span: "19 November – 7 December, 9–19 and 21–31 December", where every
		// day had been named - forty of them for a long air attack.
		string Days(IEnumerable<long> hours)
		{
			var days = hours.Select(CWikiRecord.DateOf).Distinct().OrderBy(d => d.DayNumber).ToList();
			// More than ten of them, in more than ten runs, are counted between their first and last: "95 days from 10 October 1940
			// to 28 December 1941" - a long bombing's every few days would fill a paragraph.
			int scattered = 0;
			for (int k = 1; k < days.Count; k++)
			{
				scattered += days[k].DayNumber == days[k - 1].DayNumber + 1 ? 0 : 1;
			}
			if (days.Count > 10 && scattered >= 10)
			{
				toldYear = days[^1].Year;
				return w.Text("WIKI_ENG_MANY_DAYS", "$N$ days from $FROM$ to $TO$", ("N", w.Count(days.Count)), ("FROM", w.Date(days[0])), ("TO", w.Date(days[^1])));
			}
			var spans = new List<(CDate From, CDate To)>();
			for (int k = 0; k < days.Count;)
			{
				int end = k;
				while (end + 1 < days.Count && days[end + 1].DayNumber == days[end].DayNumber + 1)
				{
					end++;
				}
				if (end - k >= 2)
				{
					spans.Add((days[k], days[end]));
				}
				else
				{
					for (int j = k; j <= end; j++)
					{
						spans.Add((days[j], days[j]));
					}
				}
				k = end + 1;
			}
			var items = new List<string>();
			for (int k = 0; k < spans.Count; k++)
			{
				(CDate from, CDate to) = spans[k];
				bool monthEnds = k == spans.Count - 1 || spans[k + 1].From.Month != to.Month || spans[k + 1].From.Year != to.Year;
				string item;
				if (from.DayNumber == to.DayNumber)
				{
					item = to.Day.ToString();
				}
				else if (from.Month == to.Month && from.Year == to.Year)
				{
					item = from.Day + "–" + to.Day;
				}
				else
				{
					// A span across months names both its months, whatever follows it - "28 September – 3 October, 5 and 7
					// October" - and its first year where it ends in another, its last where that is not the one last told.
					item = from.Day + " " + w.Month(from.Month) + (from.Year != to.Year && from.Year != toldYear ? " " + from.Year : "")
						+ " – " + to.Day + " " + w.Month(to.Month);
					toldYear = from.Year != to.Year ? from.Year : toldYear;
					if (to.Year != toldYear)
					{
						item += " " + to.Year;
						toldYear = to.Year;
					}
					items.Add(item);
					continue;
				}
				if (monthEnds)
				{
					item += " " + w.Month(to.Month);
					if (to.Year != toldYear)
					{
						item += " " + to.Year;
						toldYear = to.Year;
					}
				}
				items.Add(item);
			}
			return w.And(items);
		}
		// A group's sentence; "they" where the side attacking is the one the sentence before told of.
		string Tell(List<int> group, bool they)
		{
			var (e, att, won) = told[group[0]];
			bool opening = group[0] == 0, many = group.Count > 1;
			string attacker = (att == 1 ? a : f).Word(nouns), defender = (att == 1 ? f : a).Word(nouns);
			string verb, result;
			switch (e.Kind)
			{
				case ECombatKind.Land:
					verb = opening ? CWikiCamp.Text(w, nouns, "WIKI_ENG_OPENED", "$ATT$ forces attacked the $DEF$ positions", "the forces of $ATT$ attacked the positions of $DEF$", ("ATT", attacker), ("DEF", defender))
						: att == 1 ? (they ? w.Text("WIKI_ENG_AGAIN_THEY", "they attacked again") : CWikiCamp.Text(w, nouns, "WIKI_ENG_RETURNED", "$ATT$ forces returned to the attack", "the forces of $ATT$ returned to the attack", ("ATT", attacker)))
						: they ? w.Text("WIKI_ENG_COUNTER_THEY", "they counter-attacked again") : CWikiCamp.Text(w, nouns, "WIKI_ENG_COUNTER", "$ATT$ forces counter-attacked", "the forces of $ATT$ counter-attacked", ("ATT", attacker));
					result = won is null ? w.Text("WIKI_ENG_NO_RESULT", "without result") : won.Value
						// Won, and no more: an engagement won need not take the ground - the province may stay the defender's.
						? (opening ? w.Text("WIKI_ENG_CARRIED", "and had the better of it") : w.Text("WIKI_ENG_BROKE", "and prevailed"))
						: (opening ? w.Text("WIKI_ENG_THROWN", "and were thrown back") : w.Text("WIKI_ENG_BEATEN", "but were beaten off"));
					break;
				case ECombatKind.Naval:
					verb = opening || !they ? CWikiCamp.Text(w, nouns, "WIKI_NAV_OPENED", "$ATT$ ships engaged the $DEF$ fleet", "ships of $ATT$ engaged the fleet of $DEF$", ("ATT", attacker), ("DEF", defender))
						: w.Text("WIKI_ENG_ENGAGED_THEY", "they engaged again");
					result = won is null ? w.Text("WIKI_ENG_NO_RESULT", "without result") : won.Value
						? w.Text("WIKI_NAV_WON", "and had the better of it") : w.Text("WIKI_NAV_LOST", "but were driven off");
					break;
				case ECombatKind.Air:
					verb = opening || !they ? CWikiCamp.Text(w, nouns, "WIKI_AIR_OPENED", "$ATT$ aircraft engaged $DEF$ aircraft", "aircraft of $ATT$ engaged those of $DEF$", ("ATT", attacker), ("DEF", defender))
						: w.Text("WIKI_ENG_ENGAGED_THEY", "they engaged again");
					result = won is null ? w.Text("WIKI_ENG_NO_RESULT", "without result") : won.Value
						? w.Text("WIKI_AIR_WON", "and had the better of it") : w.Text("WIKI_AIR_LOST", "but were beaten off");
					break;
				default:
					verb = !opening && they ? w.Text("WIKI_BOMB_THEY", "they struck again") : e.Kind switch
					{
						ECombatKind.GroundBombing => CWikiCamp.Text(w, nouns, "WIKI_BOMB_GROUND", "$ATT$ aircraft bombed the installations", "aircraft of $ATT$ bombed the installations", ("ATT", attacker)),
						ECombatKind.NavalBombing => CWikiCamp.Text(w, nouns, "WIKI_BOMB_SHIPS", "$ATT$ aircraft attacked $DEF$ shipping", "aircraft of $ATT$ attacked the shipping of $DEF$", ("ATT", attacker), ("DEF", defender)),
						_ => CWikiCamp.Text(w, nouns, "WIKI_BOMB_TROOPS", "$ATT$ aircraft attacked $DEF$ troops", "aircraft of $ATT$ attacked the troops of $DEF$", ("ATT", attacker), ("DEF", defender)),
					};
					result = "";
					break;
			}
			if (many && result.Length > 0)
			{
				result += w.Text("WIKI_ENG_EACH_TIME", " each time");
			}
			return w.Text("WIKI_ENG_SENTENCE", "On $DATE$ $VERB$$RESULT$. ", ("DATE", Days(group.Select(i => told[i].E.Start))), ("VERB", verb),
				("RESULT", result.Length > 0 ? " " + result : ""));
		}
		// Each group told; a long battle's middle summed up.
		var sentences = new System.Text.StringBuilder();
		int lastAtt = 0;
		void Say(List<int> group)
		{
			sentences.Append(Tell(group, told[group[0]].Att == lastAtt));
			lastAtt = told[group[^1]].Att;
		}
		if (groups.Count <= 6)
		{
			groups.ForEach(Say);
		}
		else
		{
			Say(groups[0]);
			Say(groups[1]);
			var middle = groups.Skip(2).Take(groups.Count - 3).SelectMany(g => g).Select(i => told[i]).ToList();
			int failed = middle.Count(x => x.Won == false);
			sentences.Append(w.Text("WIKI_ENG_MIDDLE", "Between $FROM$ and $TO$ $N$ more assaults followed, $FAILED$ of them beaten off. ",
				("FROM", w.Date(middle[0].E.Start)), ("TO", w.Date(middle[^1].E.End)), ("N", w.Count(middle.Count)), ("FAILED", w.CountNone(failed))));
			toldYear = CWikiRecord.DateOf(middle[^1].E.End).Year;
			lastAtt = 0;
			Say(groups[^1]);
		}
		string course = sentences.ToString();
		if (list.Count > 1 && over)
		{
			course += w.Text("WIKI_BATTLE_ENDED", "The battle ended on $DATE$, after $N$.", ("DATE", w.Date(end)),
				("N", w.Counted(r.BattleDays(battle), "WIKI_N_DAYS", "day", "days")));
		}
		page.Sections.Add(new CWikiSection(w.Text("WIKI_SECTION_BATTLE", "Battle")).Text(Plain(course.Trim())));

		// Aftermath: what followed - who held the ground, the next fight there, the next battle of its campaign.
		var after = new List<CWikiRun>();
		if (land && over)
		{
			// The victors' where they took it in the two days after - though it may have been lost again within them - else
			// whoever held it as the battle ended.
			var changes = r.ControlOf(first.Province);
			List<string>? victors = victor == 1 ? camp1 : victor == 2 ? camp2 : null;
			string? holder = victors is null ? null : changes.FirstOrDefault(c => c.Hour >= end && c.Hour <= end + 48 && victors.Contains(c.To)).To;
			holder ??= changes.LastOrDefault(c => c.Hour <= end).To ?? changes.FirstOrDefault(c => c.Hour > end).From;
			holder ??= r.FirstHolder(first.Province);
			if (!string.IsNullOrEmpty(holder))
			{
				after.AddRange(w.Runs("WIKI_AFTER_HELD", "After the battle $PLACE$ was held by $C$. ", ("PLACE", Plain(r.Province(first.Province))), ("C", Prose(r, holder))));
			}
		}
		int next = r.AllBattles().Where(b => b != battle && r.Eng(b).Province == first.Province && r.Eng(b).Kind == first.Kind && r.Eng(b).Start > first.Start
			&& (access?.IsBattleVisible(b) ?? true))
			.OrderBy(b => r.Eng(b).Start).FirstOrDefault();
		if (next != 0)
		{
			after.AddRange(w.Runs("WIKI_AFTER_NEXT_THERE", "The next battle there was the $B$, on $DATE$. ", ("B", Battle(r, next)), ("DATE", Plain(w.Date(r.Eng(next).Start)))));
		}
		// The campaign's next battle: the first begun after this one ended, else - the campaign having gone on while this one
		// was fought - the next begun at all.
		if (campaign is not null && its is not null && its.IndexOf(battle) is int index && index >= 0 && index + 1 < its.Count)
		{
			var later = its.Skip(index + 1).ToList();
			int then = later.FirstOrDefault(b => r.Eng(b).Start > end);
			after.AddRange(then != 0
				? w.Runs("WIKI_AFTER_NEXT_CAMPAIGN", "The $CAMPAIGN$ went on with the $B$ on $DATE$.",
					("CAMPAIGN", CWikiBattlesPage.CampaignLink(r, campaign)), ("B", Battle(r, then)), ("DATE", Plain(w.Date(r.Eng(then).Start))))
				: w.Runs("WIKI_AFTER_MEANWHILE", "Meanwhile the $CAMPAIGN$ went on with the $B$, begun on $DATE$.",
					("CAMPAIGN", CWikiBattlesPage.CampaignLink(r, campaign)), ("B", Battle(r, later[0])), ("DATE", Plain(w.Date(r.Eng(later[0]).Start)))));
		}
		if (after.Count > 0)
		{
			page.Sections.Add(new CWikiSection(w.Text("WIKI_SECTION_AFTERMATH", "Aftermath")).Text(after));
		}
		if (!participantLive)
		{
			CWikiBattleAnalysis.Add(r, page, list, a, f);
		}

		// Statistics: each engagement - a battle of more than one - and each side's order of battle. The ground and the
		// weather are the infobox's.
		string Figure(long value) => value == 0 ? "–" : CWikiWords.Figure(value);
		// As of a past day, an engagement still being fought: what it had cost by then is not whole, and is not given.
		bool Open(int n) => r.Past && r.Eng(n).Ongoing;
		string LossesOf(CWikiCamp camp) => CWikiCamp.Text(w, nouns, "WIKI_COL_LOSSES_OF", "$ADJ$ losses", "Losses of $ADJ$", ("ADJ", camp.Word(nouns)));
		if (list.Count > 1)
		{
			var engagements = new CWikiSection(w.Text("WIKI_STAT_ENGAGEMENTS", "Engagements"));
			var table = new CWikiTable();
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_ATTACKER", "Attacker"), false),
				(w.Text("WIKI_COL_VICTOR", "Victor"), false), (w.Text("WIKI_COL_CONDITIONS", "Conditions"), false),
				(LossesOf(a), true), (LossesOf(f), true) });
			string EngLoss(int n, int camp)
			{
				if (Open(n))
				{
					return "–";
				}
				long val = Measure(new[] { n }, camp);
				return CampExact(camp) ? Figure(val) : EstShort(CampLead(camp), val, n + 1000);
			}
			foreach (int n in list)
			{
				var e = r.Eng(n);
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Plain(e.Ongoing ? w.OpenSpan(e.Start, cell: true) : w.ShortSpan(e.Start, e.End)), Plain((r.Camp(n, 1) == 1 ? a : f).Label(nouns)),
					Plain(e.Winner == 0 ? (e.Ongoing ? w.Text("WIKI_ONGOING_CAP", "Ongoing") : w.Text("WIKI_INCONCLUSIVE", "Inconclusive")) : (r.Camp(n, e.Winner) == 1 ? a : f).Label(nouns)),
					Plain(Conditions(w, e)), Plain(EngLoss(n, 1)), Plain(EngLoss(n, 2)),
				}, false));
			}
			engagements.Blocks.Add(new CWikiBlock { Table = table, Hint = first.Kind switch
			{
				ECombatKind.Land or ECombatKind.LandBombing => w.Text("WIKI_NOTE_LOSSES_MEN", "Losses in men: a point of a brigade's strength is a hundred men. A unit refitted and sent in again counts its losses each time."),
				ECombatKind.Naval or ECombatKind.NavalBombing => w.Text("WIKI_NOTE_LOSSES_SHIPS", "Losses in ships sunk."),
				_ => w.Text("WIKI_NOTE_LOSSES_AIR", "Losses in air strength."),
			} });
			page.Statistics.Add(engagements);
		}
		var order = new CWikiSection(w.Text("WIKI_STAT_ORDER", "Order of battle"));
		bool openUnits = false;
		// A battle at sea's order of battle is its ships, as an encyclopedia lists a naval battle's: each with its damage and fate.
		List<CWikiBattleShip> ships = naval ? CWikiBattleShips.Of(r, list) : new();
		foreach ((int camp, string adj, List<string> countries) in new[] { (1, a.Label(nouns), camp1), (2, f.Label(nouns), camp2) })
		{
			bool exact = CampExact(camp);
			var served = byUnit.Where(p => p.Key.Camp == camp && (exact || access!.IsUnitKnown(p.Key.Unit)))
				.OrderByDescending(p => exact ? p.Value.Raw : 0L).ThenBy(p => p.Key.Unit).ToList();
			// A side of one country names it in its heading: the column only for a coalition. What a unit lost is counted in
			// men for an army's, in strength for a wing or a fleet; a side of both says which in each cell.
			bool coalition = countries.Count > 1;
			var campShips = ships.Where(s => s.Camp == camp && (exact || access!.IsShipKnown(s.Ship))).ToList();
			if (campShips.Count > 0)
			{
				order.Blocks.Add(new CWikiBlock { Subheading = adj, Table = CWikiNavalOrderOfBattle.Table(r, campShips,
					served.Select(p => p.Key.Unit).ToList(), coalition, list.Count > 1) });
				continue;
			}
			if (served.Count == 0)
			{
				continue;
			}
			bool army = served.Any(p => !IsAir(p.Key.Unit) && !IsFleet(p.Key.Unit)), other = served.Any(p => IsAir(p.Key.Unit) || IsFleet(p.Key.Unit));
			var oob = new CWikiTable();
			oob.Columns.Add((w.Text("WIKI_COL_UNIT", "Unit"), false));
			if (coalition)
			{
				oob.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
			}
			oob.Columns.Add((army && other ? w.Text("WIKI_COL_LOSSES", "Losses") : army ? w.Text("WIKI_COL_MEN_LOST", "Men lost") : w.Text("WIKI_COL_STRENGTH_LOST", "Strength lost"), true));
			if (list.Count > 1)
			{
				oob.Columns.Add((w.Text("WIKI_COL_ENGAGEMENTS", "Engagements"), true));
			}
			foreach (var pair in served)
			{
				int unit = pair.Key.Unit;
				bool isArmy = !IsAir(unit) && !IsFleet(unit);
				long value = isArmy ? pair.Value.Men : pair.Value.Raw / 1000;
				bool partial = pair.Value.In.Any(Open);
				openUnits |= partial;
				string lost = !exact ? "?" : value == 0 || partial ? "–" : !(army && other) ? CWikiWords.Figure(value)
					: isArmy ? CWikiWarPage.MenText(w, value) : w.Text("WIKI_N_STRENGTH", "$N$ strength", ("N", CWikiWords.Figure(value)));
				var cells = new List<List<CWikiRun>> { Unit(r, unit) };
				if (coalition)
				{
					cells.Add(CWikiWarPage.FlagCell(r, pair.Value.Owner));
				}
				cells.Add(Plain(lost));
				if (list.Count > 1)
				{
					cells.Add(Plain(pair.Value.In.Count.ToString()));
				}
				oob.Rows.Add((cells, false));
			}
			order.Blocks.Add(new CWikiBlock { Subheading = adj, Table = oob });
		}
		if (order.Blocks.Count > 0)
		{
			if (ships.Count > 0)
			{
				string lots = w.Text("WIKI_NOTE_SHIPS_LOT", "A ship retreated where its fleet left the battle before the end or its side lost it; it held the field where its side won with it still there.");
				order.Blocks.Add(new CWikiBlock { Note = ships.Any(s => s.Recorded)
					? w.Text("WIKI_NOTE_SHIPS_LOST", "Strength and organisation lost: what the battle's fire took off each ship, of what it had as it was first engaged.") + " " + lots
					: lots });
				if (CWikiNavalOrderOfBattle.NotRecordedNote(r, ships) is { } unrecorded)
				{
					order.Blocks.Add(new CWikiBlock { Note = unrecorded });
				}
			}
			if (openUnits)
			{
				order.Blocks.Add(new CWikiBlock { Note = w.Text("WIKI_NOTE_ORDER_OPEN", "As of this day, a unit in the engagement still being fought has no figure: what that engagement cost is known only once it ends.") });
			}
			page.Statistics.Add(order);
		}
		if (!participantLive)
		{
			CWikiSkyOverBattle.Add(r, page, battle);
			CWikiBattleGrade.Add(r, page, battle, a, f);
			CWikiBattleTrivia.Add(r, page, battle, a, f);
			CWikiBattleTrivia.AddCommanders(r, page, battle, leaders1, leaders2);
			CWikiVersusLinks.AddToBattle(r, page, battle, leaders1, leaders2);
		}
		CWikiNavbox.AddBattle(r, page, battle);
		return page;
	}

	private static string Signed(long percent) => percent >= 0 ? "+" + percent : "−" + Math.Abs(percent);

	/// <summary>Degrees as a page writes them, a true minus before the cold: "19", "−4".</summary>
	private static string Celsius(long degrees) => degrees >= 0 ? degrees.ToString() : "−" + Math.Abs(degrees);

	/// <summary>What an engagement was fought in, for a table's cell: "Night, rain", "Frozen ground"; "Fair" for a dry day under clear or cloudy skies.</summary>
	private static string Conditions(CWikiWords w, CWikiRecord.CEngagement e)
	{
		var parts = new List<string>();
		if (e.Night == 1)
		{
			parts.Add(w.Text("WIKI_COND_NIGHT", "night"));
		}
		string sky = e.Weather switch
		{
			4 => w.Text("WIKI_COND_RAIN", "rain"),
			5 => w.Text("WIKI_COND_STORM", "storm"),
			6 => w.Text("WIKI_COND_SNOW", "snow"),
			7 => w.Text("WIKI_COND_BLIZZARD", "blizzard"),
			_ => "",
		};
		if (sky.Length > 0)
		{
			parts.Add(sky);
		}
		if (e.Frozen > 0)
		{
			parts.Add(w.Text("WIKI_COND_FROZEN", "frozen ground"));
		}
		else if (e.Mud > 0)
		{
			parts.Add(w.Text("WIKI_COND_MUD", "mud"));
		}
		return parts.Count == 0 ? w.Text("WIKI_COND_FAIR", "Fair") : CWikiWords.Capital(string.Join(", ", parts));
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
