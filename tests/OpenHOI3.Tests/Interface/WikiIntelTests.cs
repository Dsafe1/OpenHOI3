using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Notes;
using OpenHOI3.Interface.Wiki.Paper;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Espionage;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Settings;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The rule on the Wiki's intelligence (<see cref="EWikiIntelRule"/>, <see cref="CWikiAccess"/>,
/// <see cref="CWikiDiscoveriesPage"/>; <c>wiki.md</c>, section 10): the lag at its edges, a foreign page its own revision at
/// the reader's day, allies' pages live, a page of several countries at the latest day all are known to, search, links and
/// random articles held to the same days, fog of war off unchanged, the briefing, the shared view and its key, and the
/// rule's save key and <c>intel_change</c> through a save, the sources and the days collected.
/// </summary>
public class WikiIntelTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Sov = new("SOV");
	private static readonly CCountryTag Ita = new("ITA");
	private static readonly CCountryTag Hun = new("HUN");
	private static readonly CCountryTag Slo = new("SLO");
	private static readonly CCountryTag Swe = new("SWE");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"SOV" => "Soviet Union",
		"ITA" => "Italy",
		"HUN" => "Hungary",
		"SLO" => "Slovakia",
		"SWE" => "Sweden",
		"POL" => "Poland",
		"GER_ADJ" => "German",
		"SOV_ADJ" => "Soviet",
		"ITA_ADJ" => "Italian",
		"POL_ADJ" => "Polish",
		"axis" => "Axis",
		"comintern" => "Comintern",
		"comintern_ADJ" => "Comintern",
		"BATTLE_OF" => "Battle of",
		"industry" => "Industrial Capacity",
		"land_fort" => "Land Fort",
		"radar_station" => "Radar Station",
		"infantry_brigade" => "Infantry",
		"battleship" => "Battleship",
		"head_of_state" => "Head of State",
		"head_of_government" => "Head of Government",
		"armour_folder" => "Armour",
		"early_secret_tech" => "Early Secret Tech",
		"recent_secret_tech" => "Recent Secret Tech",
		"horizon_tech" => "Horizon Tech",
		"post_horizon_tech" => "Post-Horizon Tech",
		"t34_armor" => "T-34 Armor",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CWikiSection Section(CWikiPage page, string heading) => page.Sections.Single(s => s.Heading == heading);

	/// <summary>The briefing's table under a section's heading, and under its subheading where one is given.</summary>
	private static CWikiTable Table(CWikiPage page, string heading, string? subheading = null) =>
		Section(page, heading).Blocks.Single(b => b.Table is not null && (subheading is null || b.Subheading == subheading)).Table!;

	private const string Espionage = "Pages fetched through espionage";

	private const string OtherMeans = "Fetched via other means";

	private static CBuilding[] StandardBuildings() => new[]
	{
		new CBuilding(0, "industry", 10, "", CFixedPoint.Zero),
		new CBuilding(1, "land_fort", 10, "", CFixedPoint.Zero),
		new CBuilding(2, "radar_station", 10, "", CFixedPoint.Zero),
	};

	private static (CGameState State, CWiki Wiki) CreateWorld(
		CDate? startDate = null,
		EWikiIntelRule rule = EWikiIntelRule.FogOfWar,
		EFix[]? withoutFixes = null,
		CCountry[]? extraCountries = null,
		CCountry[]? helpers = null)
	{
		CDate date = startDate ?? new CDate(1939, 1, 1);
		var buildings = StandardBuildings();
		var technologies = new[]
		{
			new CTechnology("early_secret_tech", 1, new CModifier()) { Folder = "armour_folder" },
			new CTechnology("recent_secret_tech", 1, new CModifier()) { Folder = "armour_folder" },
			new CTechnology("horizon_tech", 1, new CModifier()) { Folder = "armour_folder" },
			new CTechnology("post_horizon_tech", 1, new CModifier()) { Folder = "armour_folder" },
			new CTechnology("t34_armor", 1, new CModifier()) { Folder = "armour_folder" },
		};
		var provinces = new List<CProvince>
		{
			new(0, "", isSea: false),
			new(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
			new(2, "Moscow", isSea: false) { Owner = Sov, Controller = Sov },
			new(3, "Minsk", isSea: false) { Owner = Sov, Controller = Sov },
			new(4, "Warsaw", isSea: false) { Owner = Pol, Controller = Pol },
			new(5, "Baltic Sea", isSea: true),
		};
		provinces[2].SetBuildingLevel(buildings[0], CFixedPoint.FromInt(8));
		provinces[2].SetBuildingLevel(buildings[1], CFixedPoint.FromInt(4));
		provinces[2].SetBuildingLevel(buildings[2], CFixedPoint.FromInt(3));

		var countries = new List<CCountry>
		{
			new() { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1, Faction = "axis", TotalIc = 180 },
			new() { Tag = Sov, Name = "Soviet Union", DefinitionFile = "", Capital = 2, Faction = "comintern", TotalIc = 210 },
			new() { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 4, TotalIc = 45 },
		};
		if (extraCountries is not null)
		{
			countries.AddRange(extraCountries);
		}
		// Each country's files declare a minister, so it has a government; a helper's declare none (CWikiRanking).
		for (int i = 0; i < countries.Count; i++)
		{
			countries[i].Ministers[9000 + i] = new CMinister(9000 + i, "Minister " + i);
		}
		if (helpers is not null)
		{
			countries.AddRange(helpers);
		}

		var state = new CGameState(date, provinces, countries, buildings: buildings, technologies: technologies)
		{
			TechnologyFolders = new[] { "armour_folder" },
		};
		state.Rules.CopyFrom(new CRules(withoutFixes ?? Array.Empty<EFix>(), new[] { OpenHOI3.Sim.Rules.EChoice.MinisterIntel }));
		state.GamePlay.WikiIntel = rule;
		state.FogOfWar = true;
		state.SpyCheat = false;
		state.Playthrough.Start(state);
		return (state, new CWiki(Localise));
	}

	private static void SetSpies(CGameState state, CCountryTag from, CCountryTag target, int wholeSpies)
	{
		CCountry us = state.Country(from)!;
		CCountry them = state.Country(target)!;
		CGameState.Presence(us, them).Level = wholeSpies * 1000;
	}

	/// <summary>
	/// The clock an hour on: what the test changed in the hour - spies, a grant - is read by a new view of the Wiki's, the one
	/// shared until then answering for its own hour (<see cref="CWikiAccess.Answers"/>).
	/// </summary>
	private static void NextHour(CGameState state) => state.SetClock(state.TotalHours + 1);

	private static void SetCounterIntel(CGameState state, CCountryTag tag, double value)
	{
		CCountry c = state.Country(tag)!;
		c.Modifier.Set(CCountryIntel.CounterIntelligence, new CFixedPoint((long)Math.Round(value * 1000.0)));
	}

	private static CUnit AddDivision(CGameState state, CCountryTag owner, int id, string name, int provinceId, CLeader? leader = null)
	{
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = provinceId, Name = name };
		var brigade = new CSubUnit(infantry) { Id = id * 100 + 1, Unit = unit, Name = $"{name} 1st Bde", Strength = CFixedPoint.FromInt(30) };
		unit.SubUnits.Add(brigade);
		if (leader is not null)
		{
			unit.Leader = leader;
			leader.Unit = unit;
			state.Leaders[leader.Id] = leader;
		}
		state.Country(owner)!.Units.Add(unit);
		state.Playthrough.RunHour(state, state.Date);
		return unit;
	}

	private static (CUnit Fleet, CSubUnit Ship) AddFleetWithShip(CGameState state, CCountryTag owner, int fleetId, int shipId, string fleetName, string shipName, int seaProvinceId)
	{
		var bb = new CSubUnitType("battleship", EUnitBranch.Naval);
		var fleet = new CUnit(EUnitKind.Navy, owner) { Id = fleetId, Location = seaProvinceId, Name = fleetName };
		var ship = new CSubUnit(bb) { Id = shipId, Unit = fleet, Name = shipName, Strength = CFixedPoint.FromInt(100) };
		fleet.SubUnits.Add(ship);
		state.Country(owner)!.Units.Add(fleet);
		state.Playthrough.RunHour(state, state.Date);
		return (fleet, ship);
	}

	/// <summary>A row of <c>intel_change</c>: the reader's state towards a country from that day to its next row.</summary>
	private static void RecordIntelChange(CGameState state, CCountryTag viewer, CCountryTag target, long hour, int spiesRaw, int factorRaw, bool allied = false)
	{
		CPlaythroughTable table = state.Playthrough.TableNamed(CPlaythroughIntel.TableName)!;
		int vCode = state.Playthrough.Texts.Of(viewer.Value);
		int tCode = state.Playthrough.Texts.Of(target.Value);
		table.Add(hour, vCode, tCode, spiesRaw, factorRaw, allied ? 1 : 0);
	}

	private static void RecordCountryMonth(CGameState state, CCountryTag tag, long hour, int ic)
	{
		CPlaythroughTable table = state.Playthrough.TableNamed("country_month")!;
		int code = state.Playthrough.Texts.Of(tag.Value);
		table.Add(hour, code, ic, 100, 100, 0, 0, 0, 0, 0, 0, 0, 0, 0);
	}

	private static void RecordUnitMonth(CGameState state, CCountryTag tag, int unitId, long hour, int strength)
	{
		CPlaythroughTable table = state.Playthrough.TableNamed("unit_month")!;
		int code = state.Playthrough.Texts.Of(tag.Value);
		table.Add(hour, unitId, code, strength, 1, 0, -1, 0, 0);
	}

	private static void RecordTech(CGameState state, CCountryTag tag, long hour, string techKey, int level = 1)
	{
		CPlaythroughTable table = state.Playthrough.TableNamed("technology")!;
		int code = state.Playthrough.Texts.Of(tag.Value);
		int techCode = state.Playthrough.Texts.Of(techKey);
		table.Add(hour, code, techCode, level);
	}

	// ---- A year of a game: the fixture of the dated revisions ------------------------------------------------------

	/// <summary>
	/// Four hundred days of a game begun on 1 January 1939, read by Germany: the Soviet Union's technologies on days 30, 300
	/// and 395; on day 200 its 1st Rifle Division and Poland's 1st Legions Division, a border war of theirs and a battle at
	/// Warsaw, and Germany's war on the Soviet Union and a battle of it at Minsk.
	/// </summary>
	private sealed record CYear(CGameState State, CWiki Wiki, long Start, int StartDay, int SovPol, int GerSov, CWar Border, CUnit Rifle);

	private static CYear Year(EWikiIntelRule rule = EWikiIntelRule.FogOfWar, CCountry[]? helpers = null)
	{
		(CGameState state, CWiki wiki) = CreateWorld(startDate: new CDate(1939, 1, 1), rule: rule, extraCountries: new[]
		{
			new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Faction = "axis" },
		}, helpers: helpers);
		long start = state.TotalHours;
		int startDay = state.Date.DayNumber;
		RecordTech(state, Sov, start + 30L * 24, "early_secret_tech");
		state.SetClock(start + 200L * 24);
		CUnit rifle = AddDivision(state, Sov, 602, "1st Rifle Division", provinceId: 3);
		CUnit legions = AddDivision(state, Pol, 603, "1st Legions Division", provinceId: 4);
		CUnit infantry = AddDivision(state, Ger, 601, "1. Infanterie-Division", provinceId: 1);
		var border = new CWar("Border War");
		border.Attackers.Add(Sov);
		border.Defenders.Add(Pol);
		state.Wars.Add(border);
		var barbarossa = new CWar("Barbarossa");
		barbarossa.Attackers.Add(Ger);
		barbarossa.Defenders.Add(Sov);
		state.Wars.Add(barbarossa);
		state.Playthrough.RunHour(state, state.Date);
		Fight(state, rifle, legions, province: 4);
		Fight(state, infantry, rifle, province: 3);
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
		RecordTech(state, Sov, start + 300L * 24, "recent_secret_tech");
		RecordTech(state, Sov, start + 395L * 24, "post_horizon_tech");
		state.SetClock(start + 400L * 24);
		CPlaythroughTable started = state.Playthrough.TableNamed("battle_started")!;
		return new CYear(state, wiki, start, startDay, started[0, started.ColumnOf("battle")], started[1, started.ColumnOf("battle")], border, rifle);
	}

	/// <summary>A land battle at a province between two divisions, each losing men, settled within the hour.</summary>
	private static void Fight(CGameState state, CUnit attacker, CUnit defender, int province)
	{
		var battle = new CCombat(province, ECombatKind.Land);
		battle.Attacker.Add(attacker);
		battle.Defender.Add(defender);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, attacker.SubUnits[0], 1_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, defender.SubUnits[0], 2_000, ELossCause.Combat, battle);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		state.Combats.Remove(battle);
	}

	/// <summary>A page's lines as a comparison sets them side by side: its infobox, lead and sections, word for word.</summary>
	private static List<string> Lines(CWiki wiki, CWikiPage page) =>
		CWikiPageText.Lines(page, wiki.Words).Select(line => line.Part + " | " + line.Line).ToList();

	/// <summary>The page an open reader reads as of <paramref name="day"/>: what a restricted reader must be shown, line for line.</summary>
	private static CWikiPage OpenAt(CGameState state, CWikiAddress address, int day)
	{
		EWikiIntelRule rule = state.GamePlay.WikiIntel;
		state.GamePlay.WikiIntel = EWikiIntelRule.Open;
		try
		{
			return new CWiki(Localise).Page(state, address with { AsOfDay = day }, "GER")!;
		}
		finally
		{
			state.GamePlay.WikiIntel = rule;
		}
	}

	private static IEnumerable<CWikiAddress> Links(CWikiPage page)
	{
		var links = new List<CWikiAddress>();
		CWikiRelink.Each(page, link =>
		{
			links.Add(link);
			return link;
		});
		return links;
	}

	// ---- 1. The lag -----------------------------------------------------------------------------------------------

	[Fact]
	public void The_lag_follows_the_formula_at_its_edges_and_in_the_typical_cases()
	{
		// No spy, or a factor of nought or below: the year.
		Assert.Equal(365, CWikiAccess.LagDays(0.5, hasNone: true));
		Assert.Equal(365, CWikiAccess.LagDays(0.0, hasNone: false));
		Assert.Equal(365, CWikiAccess.LagDays(-0.25, hasNone: false));
		// A thousandth: a day off the year; 1 and above: 14; just under 1: 14 still.
		Assert.Equal(364, CWikiAccess.LagDays(0.001, hasNone: false));
		Assert.Equal(14, CWikiAccess.LagDays(1.0, hasNone: false));
		Assert.Equal(14, CWikiAccess.LagDays(1.35, hasNone: false));
		Assert.Equal(14, CWikiAccess.LagDays(0.999, hasNone: false));
		// The typical cases (wiki.md, section 10): spies less the country's counter-intelligence.
		Assert.Equal(190, CWikiAccess.LagDays(0.1 + 0.25, hasNone: false)); // 1 spy in an open society
		Assert.Equal(130, CWikiAccess.LagDays(0.5, hasNone: false));        // 5 in a neutral, 6 against 0.1
		Assert.Equal(79, CWikiAccess.LagDays(1.0 - 0.35, hasNone: false));  // 10 against 0.25 and a sociopath's 0.1
		Assert.Equal(52, CWikiAccess.LagDays(1.0 - 0.25, hasNone: false));  // 10 against 0.25
		Assert.Equal(23, CWikiAccess.LagDays(1.0 - 0.1, hasNone: false));   // 10 against 0.1
		Assert.Equal(365, CWikiAccess.LagDays(0.2 - 0.25, hasNone: false)); // 2 against 0.25

		// The reader's day for a country is today less the lag its spies give now.
		CYear y = Year();
		CGameState state = y.State;
		int today = state.Date.DayNumber;
		Assert.Equal(today - 365, y.Wiki.Access(state, "GER").KnownDay("SOV"));
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		NextHour(state);
		Assert.Equal(today - 14, y.Wiki.Access(state, "GER").KnownDay("SOV"));
		SetCounterIntel(state, Sov, 0.25);
		NextHour(state);
		Assert.Equal(today - 52, y.Wiki.Access(state, "GER").KnownDay("SOV"));
		Assert.Equal(52, y.Wiki.Access(state, "GER").LagOf("SOV"));
		// Less than one whole spy is none.
		CGameState.Presence(state.Country(Ger)!, state.Country(Sov)!).Level = 999;
		NextHour(state);
		Assert.Equal(365, y.Wiki.Access(state, "GER").LagOf("SOV"));

		// EChoice.MinisterIntel's two modifiers count in the factor; without the fix they do not.
		SetSpies(state, Ger, Sov, wholeSpies: 5);
		SetCounterIntel(state, Sov, 0);
		state.Country(Ger)!.Modifier.Set(CCountryIntel.PoliticalIntel, new CFixedPoint(150));
		NextHour(state);
		Assert.Equal(0.65, y.Wiki.Access(state, "GER").LiveSpyFactor("SOV").Factor, precision: 3);
		state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>()));
		NextHour(state);
		Assert.Equal(0.5, y.Wiki.Access(state, "GER").LiveSpyFactor("SOV").Factor, precision: 3);
	}

	[Fact]
	public void A_country_is_known_no_earlier_than_the_record_began_and_never_to_an_earlier_day_than_before()
	{
		// Forty days into the game: a year back is before the record, which every reader knows - its first day.
		(CGameState young, CWiki youngWiki) = CreateWorld(startDate: new CDate(1939, 1, 1));
		int first = young.Date.DayNumber;
		young.SetClock(young.TotalHours + 40L * 24);
		Assert.Equal(first, youngWiki.Access(young, "GER").KnownDay("SOV"));

		// Ten spies from day 300, gone on day 301: the Soviet Union stays known to day 286.
		CYear y = Year();
		RecordIntelChange(y.State, Ger, Sov, y.Start + 300L * 24, spiesRaw: 10_000, factorRaw: 1000);
		RecordIntelChange(y.State, Ger, Sov, y.Start + 301L * 24, spiesRaw: 0, factorRaw: 0);
		NextHour(y.State);
		Assert.Equal(y.StartDay + 286, y.Wiki.Access(y.State, "GER").KnownDay("SOV"));
		Assert.Equal(EWikiIntelSource.Espionage, y.Wiki.Access(y.State, "GER").KnownSource("SOV"));
		// Allied from day 310 to day 319: known to its last day, by diplomacy.
		RecordIntelChange(y.State, Ger, Sov, y.Start + 310L * 24, spiesRaw: 0, factorRaw: 0, allied: true);
		RecordIntelChange(y.State, Ger, Sov, y.Start + 320L * 24, spiesRaw: 0, factorRaw: 0);
		NextHour(y.State);
		Assert.Equal(y.StartDay + 319, y.Wiki.Access(y.State, "GER").KnownDay("SOV"));
		Assert.Equal(EWikiIntelSource.Diplomacy, y.Wiki.Access(y.State, "GER").KnownSource("SOV"));
	}

	// ---- 2. Foreign pages are past revisions ------------------------------------------------------------------------

	[Fact]
	public void A_foreign_countrys_page_is_its_own_revision_at_the_reader_s_day()
	{
		CYear y = Year();
		CGameState state = y.State;
		int today = state.Date.DayNumber;
		var sov = new CWikiAddress(EWikiKind.Country, "SOV");

		// No spy: a year back, day 35.
		CWikiPage page = y.Wiki.Page(state, sov, "GER")!;
		Assert.Equal(today - 365, page.Address.AsOfDay);
		Assert.Equal(Lines(y.Wiki, OpenAt(state, sov, today - 365)), Lines(y.Wiki, page));
		Assert.Equal("This is the latest revision available to our intelligence.", Says(page.Hatnotes[0]));
		Assert.Equal("Source: Time [collected: " + y.Wiki.Words.Date(CDate.FromDayNumber(today)) + "]", Says(page.Hatnotes[1]));
		Assert.Equal("Revision as of " + y.Wiki.Words.Date(CDate.FromDayNumber(today - 365)), Says(page.Revision!.Title));
		// Its newest is its own day: no revision after it offered, and its latest leads to the page the reader sees.
		Assert.True(page.Revision.Steps[^1].Muted);
		Assert.DoesNotContain(page.Revision.Steps, step => step.Link is { AsOfDay: > 0 } link && link.AsOfDay > today - 365);
		// An older day asked for is that day; a later one the reader's.
		Assert.Equal(y.StartDay + 10, y.Wiki.Page(state, sov with { AsOfDay = y.StartDay + 10 }, "GER")!.Address.AsOfDay);
		Assert.Equal(today - 365, y.Wiki.Page(state, sov with { AsOfDay = today - 1 }, "GER")!.Address.AsOfDay);

		// Ten spies: a fortnight back, the newer revision released.
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		NextHour(state);
		CWikiPage spied = y.Wiki.Page(state, sov, "GER")!;
		Assert.Equal(today - 14, spied.Address.AsOfDay);
		Assert.Equal(Lines(y.Wiki, OpenAt(state, sov, today - 14)), Lines(y.Wiki, spied));
		Assert.NotEqual(Lines(y.Wiki, page), Lines(y.Wiki, spied));
		// No figure is hidden or estimated: no "?" anywhere on it.
		Assert.DoesNotContain(Lines(y.Wiki, spied), line => line.Contains('?'));
	}

	[Fact]
	public void The_readers_own_and_its_allies_pages_are_live()
	{
		CYear y = Year();
		foreach (string tag in new[] { "GER", "ITA" })
		{
			CWikiPage page = y.Wiki.Page(y.State, new CWikiAddress(EWikiKind.Country, tag), "GER")!;
			Assert.Equal(0, page.Address.AsOfDay);
			Assert.Null(page.Revision);
			Assert.Equal(0, y.Wiki.Access(y.State, "GER").SeenDay(new CWikiAddress(EWikiKind.Country, tag)));
		}
		// An overlord, a puppet, an alliance: each shares its intelligence, live.
		var access = y.Wiki.Access(y.State, "GER");
		Assert.True(access.IsLive("ITA"));
		Assert.False(access.IsLive("SOV"));
		Assert.False(access.IsLive("POL"));
		// Its own order of battle is shown; a foreign one, which tells only the present, is not.
		Assert.DoesNotContain("not shown", Says(y.Wiki.Page(y.State, new CWikiAddress(EWikiKind.Oob, "GER"), "GER")!.Lead), StringComparison.Ordinal);
		CWikiPage foreign = y.Wiki.Page(y.State, new CWikiAddress(EWikiKind.Oob, "SOV"), "GER")!;
		Assert.Contains("is not shown", Says(foreign.Lead), StringComparison.Ordinal);
		Assert.False(access.Visible(new CWikiAddress(EWikiKind.Oob, "SOV")));
	}

	[Fact]
	public void A_battle_of_several_foreign_countries_is_seen_at_its_best_known_countrys_day_and_one_the_reader_fought_live()
	{
		CYear y = Year();
		CGameState state = y.State;
		int today = state.Date.DayNumber;
		var sovPol = new CWikiAddress(EWikiKind.Battle, y.SovPol.ToString());
		var gerSov = new CWikiAddress(EWikiKind.Battle, y.GerSov.ToString());

		// Fought by Germany: live, as the original's battle reports are to those who fought.
		CWikiPage fought = y.Wiki.Page(state, gerSov, "GER")!;
		Assert.Equal(0, fought.Address.AsOfDay);
		Assert.Null(fought.Revision);

		// Both known to a year back, before the battle: no page, no title.
		CWikiAccess access = y.Wiki.Access(state, "GER");
		Assert.Equal(today - 365, access.SeenDay(sovPol));
		Assert.False(access.Visible(sovPol));
		Assert.Null(y.Wiki.Page(state, sovPol, "GER"));

		// The Soviet Union known to a fortnight back, Poland still to a year: the Soviet records tell the battle - its
		// revision of the Soviet day, line for line, its source the Soviet spies'.
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		NextHour(state);
		access = y.Wiki.Access(state, "GER");
		Assert.Equal(today - 365, access.KnownDay("POL"));
		Assert.Equal(today - 14, access.SeenDay(sovPol));
		Assert.True(access.Visible(sovPol));
		Assert.Equal((today, EWikiIntelSource.Espionage), access.SeenSource(sovPol));
		CWikiPage seen = y.Wiki.Page(state, sovPol, "GER")!;
		Assert.Equal(today - 14, seen.Address.AsOfDay);
		Assert.Equal(Lines(y.Wiki, OpenAt(state, sovPol, today - 14)), Lines(y.Wiki, seen));
		Assert.Contains(seen.Hatnotes, note => Says(note) == "Source: Espionage [collected: " + y.Wiki.Words.Date(CDate.FromDayNumber(today)) + "]");

		// The list of countries, a page about the world, keeps the day every country is known to: Poland's year.
		Assert.Equal(today - 365, access.SeenDay(new CWikiAddress(EWikiKind.Countries, "")));
		Assert.Equal(today - 365, access.WorldDay);

		// Its war ended: its records open, live.
		y.Border.Defenders.Clear();
		state.Playthrough.RunHour(state, state.Date);
		NextHour(state);
		Assert.Equal(0, y.Wiki.Access(state, "GER").SeenDay(sovPol));
		Assert.Equal(0, y.Wiki.Page(state, sovPol, "GER")!.Address.AsOfDay);
		Assert.Equal(0, y.Wiki.Access(state, "GER").SeenDay(new CWikiAddress(EWikiKind.War, "1")));
	}

	[Fact]
	public void Search_links_and_random_articles_agree_with_the_days_the_reader_sees()
	{
		CYear y = Year();
		CGameState state = y.State;
		var rifle = new CWikiAddress(EWikiKind.Unit, y.Rifle.Id.ToString());

		// The Soviet division was raised on day 200; the reader knows the Soviet Union to day 35: not found, not linked.
		Assert.DoesNotContain(y.Wiki.Search(state, "Rifle", player: "GER"), f => f.Address == rifle);
		Assert.Contains(y.Wiki.Search(state, "Rifle", player: ""), f => f.Address == rifle);
		CWikiPage fought = y.Wiki.Page(state, new CWikiAddress(EWikiKind.Battle, y.GerSov.ToString()), "GER")!;
		Assert.DoesNotContain(Links(fought), link => link.Present == rifle);
		Assert.Contains(Lines(y.Wiki, fought), line => line.Contains("1st Rifle Division", StringComparison.Ordinal));
		Assert.Null(y.Wiki.Page(state, rifle, "GER"));
		var random = new Random(7);
		CWikiAccess access = y.Wiki.Access(state, "GER");
		for (int i = 0; i < 50; i++)
		{
			if (y.Wiki.RandomArticle(state, random, "GER") is { } drawn)
			{
				Assert.True(access.Visible(drawn));
			}
		}

		// Ten spies there: known to a fortnight back - found, linked, and its page there.
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		NextHour(state);
		Assert.Contains(y.Wiki.Search(state, "Rifle", player: "GER"), f => f.Address == rifle);
		Assert.Contains(Links(y.Wiki.Page(state, new CWikiAddress(EWikiKind.Battle, y.GerSov.ToString()), "GER")!), link => link.Present == rifle);
		Assert.Equal(state.Date.DayNumber - 14, y.Wiki.Page(state, rifle, "GER")!.Address.AsOfDay);

		// Every link of every page the reader opens leads to a page it may open.
		foreach (CWikiAddress address in new[] { CWikiAddress.Main, new CWikiAddress(EWikiKind.Country, "GER"), new CWikiAddress(EWikiKind.Country, "POL"),
			new CWikiAddress(EWikiKind.War, "2") })
		{
			CWikiAccess reader = y.Wiki.Access(state, "GER");
			Assert.All(Links(y.Wiki.Page(state, address, "GER")!), link => Assert.True(reader.Visible(link), link.ToString()));
		}
	}

	[Fact]
	public void A_comparison_and_a_history_go_no_later_than_the_readers_day()
	{
		CYear y = Year();
		CGameState state = y.State;
		int today = state.Date.DayNumber, seen = today - 365;
		var sov = new CWikiAddress(EWikiKind.Country, "SOV");
		CWikiPage compared = y.Wiki.Page(state, CWikiComparePage.Address(y.StartDay + 10, today, sov), "GER")!;
		Assert.NotNull(compared);
		Assert.Null(y.Wiki.Page(state, CWikiComparePage.Address(seen + 5, today, sov), "GER"));
		CWikiPage history = y.Wiki.Page(state, CWikiHistoryPage.Address(sov), "GER")!;
		Assert.DoesNotContain(Links(history), link => link.AsOfDay > seen);
	}

	[Fact]
	public void Under_the_open_rule_every_page_is_live_as_without_the_rule()
	{
		CYear y = Year(EWikiIntelRule.Open);
		CGameState state = y.State;
		// Against a Wiki made apart, read by an observer, who sees every page as it stands - the main page by Germany, as it
		// names the country played.
		y.Wiki.Rotation = null;
		var observer = new CWiki(Localise) { Rotation = null };
		foreach (CWikiAddress address in new[] { CWikiAddress.Main, new CWikiAddress(EWikiKind.Country, "SOV"), new CWikiAddress(EWikiKind.Battle, y.SovPol.ToString()),
			new CWikiAddress(EWikiKind.Unit, y.Rifle.Id.ToString()), new CWikiAddress(EWikiKind.Oob, "SOV") })
		{
			CWikiPage page = y.Wiki.Page(state, address, "GER")!;
			Assert.Equal(0, page.Address.AsOfDay);
			Assert.Null(page.Revision);
			Assert.Equal(Lines(observer, observer.Page(state, address, address.Kind == EWikiKind.Main ? "GER" : "")!), Lines(y.Wiki, page));
		}
		Assert.Contains(y.Wiki.Search(state, "Rifle", player: "GER"), f => f.Address.Kind == EWikiKind.Unit);
		Assert.Equal(CWikiAccess.KeyOf(state, "", endGame: false), CWikiAccess.KeyOf(state, "GER", endGame: false));
		// The end of the game and debug spy open a restricted game whole too.
		state.GamePlay.WikiIntel = EWikiIntelRule.FogOfWar;
		Assert.True(y.Wiki.Access(state, "GER", endGame: true).FullAccess);
		state.SpyCheat = true;
		Assert.True(y.Wiki.Access(state, "GER").FullAccess);
		Assert.Equal(0, y.Wiki.Page(state, new CWikiAddress(EWikiKind.Country, "SOV"), "GER")!.Address.AsOfDay);
	}

	// ---- 2b. The main page, made today, each item at its own day ----------------------------------------------------

	/// <summary>
	/// Four hundred days of a game begun on 1 January 1939, read by Germany, whose news is the last two months': on day 345
	/// the Soviet Union's 1st Rifle Division, Poland's 1st Legions Division and Germany's 1. Infanterie-Division, a border war
	/// of the first two and a battle at Warsaw, Germany's war on the Soviet Union and a battle of it at Minsk; the Soviet
	/// Union's industry counted 150 on day 300 and 250 on day 395, and 210 in the game now.
	/// </summary>
	private sealed record CNews(CGameState State, CWiki Wiki, long Start, int SovPol, int GerSov, CUnit Rifle);

	private static CNews News(EWikiIntelRule rule = EWikiIntelRule.FogOfWar)
	{
		(CGameState state, CWiki wiki) = CreateWorld(startDate: new CDate(1939, 1, 1), rule: rule, extraCountries: new[]
		{
			new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Faction = "axis" },
		});
		wiki.Rotation = null;
		long start = state.TotalHours;
		RecordCountryMonth(state, Sov, start + 300L * 24, 150);
		state.SetClock(start + 345L * 24);
		CUnit rifle = AddDivision(state, Sov, 602, "1st Rifle Division", provinceId: 3);
		CUnit legions = AddDivision(state, Pol, 603, "1st Legions Division", provinceId: 4);
		CUnit infantry = AddDivision(state, Ger, 601, "1. Infanterie-Division", provinceId: 1);
		var border = new CWar("Border War");
		border.Attackers.Add(Sov);
		border.Defenders.Add(Pol);
		state.Wars.Add(border);
		var barbarossa = new CWar("Barbarossa");
		barbarossa.Attackers.Add(Ger);
		barbarossa.Defenders.Add(Sov);
		state.Wars.Add(barbarossa);
		state.Playthrough.RunHour(state, state.Date);
		Fight(state, rifle, legions, province: 4);
		Fight(state, infantry, rifle, province: 3);
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
		RecordCountryMonth(state, Sov, start + 395L * 24, 250);
		state.SetClock(start + 400L * 24);
		CPlaythroughTable started = state.Playthrough.TableNamed("battle_started")!;
		return new CNews(state, wiki, start, started[0, started.ColumnOf("battle")], started[1, started.ColumnOf("battle")], rifle);
	}

	private static List<string> Items(CWikiPage page, string heading) =>
		Section(page, heading).Blocks.SelectMany(b => b.Timeline?.Entries.Select(e => Says(e.Runs)) ?? Enumerable.Empty<string>()).ToList();

	private static CWikiTable Powers(CWikiPage page) => Section(page, "Great powers").Blocks.Single(b => b.Table is not null).Table!;

	[Fact]
	public void The_main_page_tells_the_readers_own_side_live()
	{
		CNews n = News();
		CWikiPage main = n.Wiki.Page(n.State, CWikiAddress.Main, "GER")!;
		// Made today: no revision, no hatnote of a past day.
		Assert.Equal(0, main.Address.AsOfDay);
		Assert.Null(main.Revision);
		Assert.Equal(0, n.Wiki.Access(n.State, "GER").SeenDay(CWikiAddress.Main));
		Assert.DoesNotContain(main.Hatnotes, note => Says(note).Contains("as of", StringComparison.Ordinal));
		// Germany's war and its battle at Minsk, fought fifty-five days ago, are the news; its industry today's.
		List<string> news = Items(main, "In the news");
		Assert.Contains(news, item => item.Contains("Barbarossa", StringComparison.Ordinal));
		Assert.Contains(Links(main), link => link == new CWikiAddress(EWikiKind.Battle, n.GerSov.ToString()));
		Assert.Contains(news, item => item.Contains("Battle of Minsk", StringComparison.Ordinal));
		var ger = Powers(main).Rows.Single(row => Says(row.Cells[0]) == "Germany");
		Assert.Equal("180", Says(ger.Cells[2]));
		Assert.Equal("today", Says(ger.Cells[3]));
	}

	[Fact]
	public void A_foreign_item_on_the_main_page_is_told_as_of_its_own_day()
	{
		CNews n = News();
		CGameState state = n.State;
		int today = state.Date.DayNumber;
		// Ten spies in the Soviet Union and in Poland: both known to a fortnight back, day 386.
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		SetSpies(state, Ger, Pol, wholeSpies: 10);
		NextHour(state);
		CWikiPage main = n.Wiki.Page(state, CWikiAddress.Main, "GER")!;
		// The Soviet Union's industry is its page's of day 386: day 300's count, dated - not day 395's, not today's.
		var sov = Powers(main).Rows.Single(row => Says(row.Cells[0]) == "Soviet Union");
		Assert.Equal("150", Says(sov.Cells[2]));
		string day300 = n.Wiki.Words.Date(n.Start + 300L * 24);
		Assert.Equal(day300, Says(sov.Cells[3]));
		CWikiPage page = OpenAt(state, new CWikiAddress(EWikiKind.Country, "SOV"), today - 14);
		Assert.Contains(page.Infobox, row => row.Value is { } value && Says(value) == $"150 IC ({day300})");
		// The battle at Warsaw, of the two foreign countries, over by day 386: in the news, titled as its page of that day.
		var sovPol = new CWikiAddress(EWikiKind.Battle, n.SovPol.ToString());
		Assert.Equal(today - 14, n.Wiki.Access(state, "GER").SeenDay(sovPol));
		Assert.Contains(Links(main), link => link == sovPol);
		string title = OpenAt(state, sovPol, today - 14).Title;
		Assert.Contains(Items(main, "In the news"), item => item.Contains(title, StringComparison.Ordinal));
		Assert.Contains(Items(main, "In the news"), item => item.Contains("Border War", StringComparison.Ordinal));
	}

	[Fact]
	public void A_foreign_item_its_reader_knows_only_to_a_day_before_it_is_not_on_the_main_page()
	{
		CNews n = News();
		CGameState state = n.State;
		// No spy: the Soviet Union and Poland known to a year back, day 35 - before the division, the war and the battle,
		// and before the Soviet Union's first month counted.
		CWikiPage main = n.Wiki.Page(state, CWikiAddress.Main, "GER")!;
		var sovPol = new CWikiAddress(EWikiKind.Battle, n.SovPol.ToString());
		Assert.DoesNotContain(Links(main), link => link.Present == sovPol || link.Present == new CWikiAddress(EWikiKind.Unit, n.Rifle.Id.ToString())
			|| link.Present == new CWikiAddress(EWikiKind.War, "1"));
		Assert.DoesNotContain(Lines(n.Wiki, main), line => line.Contains("Border War", StringComparison.Ordinal) || line.Contains("Warsaw", StringComparison.Ordinal));
		Assert.DoesNotContain(Powers(main).Rows, row => Says(row.Cells[0]) == "Soviet Union");
		// The lead counts what the reader may open: Germany's war and battle, and its division alone.
		Assert.StartsWith("one war · one battle · ", Says(main.Lead));
		Assert.Contains(" · one unit · ", Says(main.Lead), StringComparison.Ordinal);
		// Ten spies in the Soviet Union alone: the battle at Warsaw, Poland's still known to day 35, is told by the Soviet
		// records - there, as of the Soviet day.
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		NextHour(state);
		Assert.Equal(state.Date.DayNumber - 14, n.Wiki.Access(state, "GER").SeenDay(sovPol));
		Assert.Contains(Links(n.Wiki.Page(state, CWikiAddress.Main, "GER")!), link => link.Present == sovPol);
	}

	[Fact]
	public void With_fog_of_war_off_the_main_page_is_made_as_without_the_rule()
	{
		CNews n = News(EWikiIntelRule.Open);
		var observer = new CWiki(Localise) { Rotation = null };
		CWikiPage main = n.Wiki.Page(n.State, CWikiAddress.Main, "GER")!;
		Assert.Equal(Lines(observer, observer.Page(n.State, CWikiAddress.Main, "GER")!), Lines(n.Wiki, main));
		// Every item told as it stands: the foreign battle and war, the Soviet industry of today, three columns.
		Assert.Contains(Links(main), link => link == new CWikiAddress(EWikiKind.Battle, n.SovPol.ToString()));
		Assert.Contains(Items(main, "In the news"), item => item.Contains("Border War", StringComparison.Ordinal));
		Assert.Equal(3, Powers(main).Columns.Count);
		Assert.Equal("210", Says(Powers(main).Rows.Single(row => Says(row.Cells[0]) == "Soviet Union").Cells[2]));
		// The restricted game under debug spy is the same page.
		n.State.GamePlay.WikiIntel = EWikiIntelRule.FogOfWar;
		n.State.SpyCheat = true;
		Assert.Equal(Lines(n.Wiki, main), Lines(n.Wiki, n.Wiki.Page(n.State, CWikiAddress.Main, "GER")!));
	}

	// ---- 2b. The world's pages, the reader's paper and the main page's stories -------------------------------------

	/// <summary>
	/// The year's game (<see cref="Year"/>) with what moved after its first month: each country's industry counted on days
	/// 31 and 300, the Soviet Union joining the Comintern on day 100, Warsaw passing to it on day 200 - Poland holding no
	/// land since - and today's figures other again: Germany 180, the Soviet Union 210, Poland 45.
	/// </summary>
	private static CYear Moved()
	{
		CYear y = Year();
		CGameState state = y.State;
		foreach ((long day, int ger, int sov, int pol) in new[] { (31L, 120, 150, 40), (300L, 170, 250, 45) })
		{
			RecordCountryMonth(state, Ger, y.Start + day * 24, ger);
			RecordCountryMonth(state, Sov, y.Start + day * 24, sov);
			RecordCountryMonth(state, Pol, y.Start + day * 24, pol);
		}
		CPlaythroughTexts texts = state.Playthrough.Texts;
		state.Playthrough.TableNamed("faction")!.Add(y.Start + 100L * 24, texts.Of("SOV"), texts.Of(""), texts.Of("comintern"));
		state.Playthrough.TableNamed("province_owner")!.Add(y.Start + 200L * 24, 4, texts.Of("POL"), texts.Of("SOV"), 0);
		state.Province(4).Owner = Sov;
		state.Province(4).Controller = Sov;
		return y;
	}

	/// <summary>A table's cell under a heading, in the row of a country.</summary>
	private static string Cell(CWikiTable table, string country, string heading) =>
		Says(table.Rows.Single(row => Says(row.Cells[0]) == country).Cells[table.Columns.FindIndex(c => c.Item1 == heading)]);

	private static CWikiTable Only(CWikiPage page, string heading) => Section(page, heading).Blocks.Single(b => b.Table is not null).Table!;

	[Fact]
	public void A_list_about_the_world_gives_every_figure_as_of_its_day_never_todays()
	{
		CYear y = Moved();
		CGameState state = y.State;
		CWikiWords w = y.Wiki.Words;
		string day31 = w.Date(y.Start + 31L * 24);
		var countries = new CWikiAddress(EWikiKind.Countries, "");

		// No spy anywhere: the world's day a year back, day 35. Each country's industry its count of day 31, the column
		// dated; the Soviet Union in no alliance yet; Poland still holding Warsaw - not today's 210, Comintern and no land.
		CWikiPage list = y.Wiki.Page(state, countries, "GER")!;
		Assert.Equal(state.Date.DayNumber - 365, list.Address.AsOfDay);
		CWikiTable standing = Only(list, "Standing (3)");
		string ic = "IC (" + day31 + ")";
		Assert.Equal("150", Cell(standing, "Soviet Union", ic));
		Assert.Equal("120", Cell(standing, "Germany", ic));
		Assert.Equal("40", Cell(standing, "Poland", ic));
		Assert.Equal("–", Cell(standing, "Soviet Union", "Alliance"));
		// Ordered by those figures, not today's.
		Assert.Equal(new[] { "Soviet Union", "Germany", "Poland" }, standing.Rows.Select(row => Says(row.Cells[0])).Take(3).ToArray());
		// Every line of it is the cut record's: no figure of today on the page.
		Assert.DoesNotContain(Lines(y.Wiki, list), line => line.Contains("210", StringComparison.Ordinal) || line.Contains("Comintern", StringComparison.Ordinal));

		// The neutrals, a page about the world too: the Soviet Union in no alliance, Poland holding land.
		CWikiPage neutrals = y.Wiki.Page(state, CWikiTopics.Address("neutrals"), "GER")!;
		CWikiTable peace = Only(neutrals, "Never at war");
		Assert.Equal("–", Cell(peace, "Soviet Union", "Alliance"));
		Assert.Equal("Holds land", Cell(peace, "Poland", "Status"));

		// Ten spies in each: the world's day a fortnight back, day 386. The industry of day 300, Poland landless, the
		// Soviet Union in the Comintern; a category of countries - the border war's belligerents - its industry the same.
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		SetSpies(state, Ger, Pol, wholeSpies: 10);
		NextHour(state);
		list = y.Wiki.Page(state, countries, "GER")!;
		Assert.Equal(state.Date.DayNumber - 14, list.Address.AsOfDay);
		string day300 = "IC (" + w.Date(y.Start + 300L * 24) + ")";
		standing = Only(list, "Standing (2)");
		Assert.Equal("250", Cell(standing, "Soviet Union", day300));
		Assert.Equal("Comintern", Cell(standing, "Soviet Union", "Alliance"));
		Assert.Contains(Only(list, "Annexed or landless (1)").Rows, row => Says(row.Cells[0]) == "Poland");
		CWikiPage category = y.Wiki.Page(state, new CWikiAddress(EWikiKind.Category, "belligerents-war-1"), "GER")!;
		CWikiTable members = category.Sections.SelectMany(s => s.Blocks).Single(b => b.Table is not null).Table!;
		Assert.Equal("250", Cell(members, "Soviet Union", day300));
		Assert.DoesNotContain(Lines(y.Wiki, category), line => line.Contains("210", StringComparison.Ordinal));

		// Under the open rule, the game's figures of today, the column undated.
		state.GamePlay.WikiIntel = EWikiIntelRule.Open;
		CWikiPage open = y.Wiki.Page(state, countries, "GER")!;
		Assert.Equal("210", Cell(Only(open, "Standing (2)"), "Soviet Union", "IC"));
	}

	[Fact]
	public void The_readers_own_paper_prints_each_story_at_its_own_day_or_leaves_it_off()
	{
		CYear y = Year();
		CGameState state = y.State;
		var r = new CWikiRecord(state, y.Wiki.Words);
		int over = (int)(Math.Max(r.BattleOverAt(y.SovPol), r.BattleOverAt(y.GerSov)) / CGameState.HoursPerDay);
		CWikiAddress issue = new CWikiPaperIssue("GER", CWikiPaperIssue.Covering(over)).Address;
		var sovPol = new CWikiAddress(EWikiKind.Battle, y.SovPol.ToString());
		var gerSov = new CWikiAddress(EWikiKind.Battle, y.GerSov.ToString());
		// Open: the week's two battles, the reader's and the one between two foreign countries.
		state.GamePlay.WikiIntel = EWikiIntelRule.Open;
		CWikiPage open = y.Wiki.Page(state, issue, "GER")!;
		Assert.Contains(Links(open), link => link.Present == sovPol);
		Assert.Contains(Links(open), link => link.Present == gerSov);

		// Fog of war, no spy: the paper is the reader's own and live, but the Soviet-Polish battle is known only to day 35 -
		// left off, its words with it; Germany's own battle printed.
		state.GamePlay.WikiIntel = EWikiIntelRule.FogOfWar;
		NextHour(state);
		Assert.Equal(0, y.Wiki.Access(state, "GER").SeenDay(issue));
		CWikiPage fog = y.Wiki.Page(state, issue, "GER")!;
		Assert.DoesNotContain(Links(fog), link => link.Present == sovPol);
		Assert.DoesNotContain(Lines(y.Wiki, fog), line => line.Contains("Warsaw", StringComparison.Ordinal));
		Assert.Contains(Links(fog), link => link.Present == gerSov);

		// Ten spies in the Soviet Union: its day after the battle, which is printed again.
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		NextHour(state);
		Assert.Contains(Links(y.Wiki.Page(state, issue, "GER")!), link => link.Present == sovPol);
	}

	/// <summary>A pattern of stories for the test alone, which finds none: the stories are made by hand.</summary>
	private sealed class CTold : OpenHOI3.Interface.Wiki.Stories.CWikiStoryPattern
	{
		public override string Key => "test-told";

		public override string Name(CWikiWords w) => "Told";

		public override string Definition(CWikiWords w) => "A story made by the test.";

		public override List<OpenHOI3.Interface.Wiki.Stories.CWikiStory> Find(CWikiRecord r, OpenHOI3.Interface.Wiki.Stories.CWikiStoryFacts facts) => new();
	}

	[Fact]
	public void A_story_on_the_main_page_is_told_where_one_of_its_subjects_is_live_and_left_off_where_none_is()
	{
		CYear y = Year();
		CWikiAccess access = y.Wiki.Access(y.State, "GER");
		CWikiMainSight sight = CWikiMainSight.For(access.Record, access);
		OpenHOI3.Interface.Wiki.Stories.CWikiStory Story(params CWikiAddress[] subjects)
		{
			var story = new OpenHOI3.Interface.Wiki.Stories.CWikiStory(new CTold(), string.Join("-", subjects.Select(s => s.Id)), "A story");
			story.Subjects.AddRange(subjects);
			return story;
		}
		var gerSov = new CWikiAddress(EWikiKind.Battle, y.GerSov.ToString());
		var sovPol = new CWikiAddress(EWikiKind.Battle, y.SovPol.ToString());
		var rifle = new CWikiAddress(EWikiKind.Unit, y.Rifle.Id.ToString());
		// The reader's own battle, naming the enemy's division known only to a year back: told, as the battle's page is live.
		Assert.True(sight.Tells(Story(gerSov, rifle)));
		Assert.True(sight.Tells(Story(new CWikiAddress(EWikiKind.Country, "GER"), new CWikiAddress(EWikiKind.Country, "SOV"))));
		// Foreign alone - a battle of two foreign countries, a foreign division - left off; and one that names nothing.
		Assert.False(sight.Tells(Story(sovPol, rifle)));
		Assert.False(sight.Tells(Story(rifle)));
		Assert.False(sight.Tells(Story()));
		// Open: every story told.
		Assert.True(CWikiMainSight.Open(access.Record).Tells(Story(sovPol)));
	}

	// ---- 3. The briefing ---------------------------------------------------------------------------------------------

	[Fact]
	public void The_briefing_lists_newer_revisions_with_a_comparison_pages_new_to_the_reader_and_records_opened()
	{
		CYear y = Year();
		CGameState state = y.State;
		int today = state.Date.DayNumber;
		// Ten spies in the Soviet Union now: known to a fortnight back, where the fortnight before it was day 21.
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		// The border war ends and Poland is annexed in the fortnight.
		state.SetClock(state.TotalHours - 10L * 24);
		y.Border.Defenders.Clear();
		state.Playthrough.RunHour(state, state.Date);
		state.Province(4).Owner = Sov;
		state.Province(4).Controller = Sov;
		state.Playthrough.Annexed(state, state.Country(Pol)!, state.Country(Sov)!);
		state.SetClock(state.TotalHours + 10L * 24);

		CWikiPage briefing = y.Wiki.Page(state, CWikiAddress.Discoveries, "GER")!;
		// A section for each way an entry was obtained, the spies' first; time released nothing in the span.
		Assert.Equal(new[] { Espionage, OtherMeans }, briefing.Sections.Select(s => s.Heading).ToArray());
		// The spies': a newer revision with its comparison, and a page new - no source column, every one the spies'.
		CWikiTable revisions = Table(briefing, Espionage, "Newer revisions");
		Assert.Equal(new[] { "Country", "Known to", "Collected", "Released", "Changes" }, revisions.Columns.Select(c => c.Header).ToArray());
		var sovRow = revisions.Rows.Single(row => Says(row.Cells[0]) == "Soviet Union");
		Assert.Equal(y.Wiki.Words.Date(CDate.FromDayNumber(today)), Says(sovRow.Cells[2]));
		CWikiAddress compare = sovRow.Cells[4].Single().Link!.Value;
		Assert.Equal(CWikiComparePage.Address(today - 14 - 365, today - 14, new CWikiAddress(EWikiKind.Country, "SOV")), compare);
		Assert.NotNull(y.Wiki.Page(state, compare, "GER"));
		CWikiTable fresh = Table(briefing, Espionage, "Pages to read for the first time");
		Assert.Equal(new[] { "Page", "Kind", "Began", "Collected" }, fresh.Columns.Select(c => c.Header).ToArray());
		Assert.Contains(fresh.Rows, row => Says(row.Cells[0]) == "1st Rifle Division");
		// The other means: each record opened names what opened it - the war's end, the annexation.
		CWikiTable opened = Table(briefing, OtherMeans);
		Assert.Equal(new[] { "Page", "Kind", "Means", "Collected" }, opened.Columns.Select(c => c.Header).ToArray());
		var border = opened.Rows.Single(row => Says(row.Cells[0]) == "Border War");
		Assert.Equal(("War", "War ended"), (Says(border.Cells[1]), Says(border.Cells[2])));
		var poland = opened.Rows.Single(row => Says(row.Cells[0]) == "Poland");
		Assert.Equal(("Country", "Annexation"), (Says(poland.Cells[1]), Says(poland.Cells[2])));
		Assert.Equal(EWikiIntelSource.Annexation, y.Wiki.Access(state, "GER").KnownSource("POL"));
		// The lead counts each group.
		Assert.Matches("^Released to your intelligence in the last 14 days: [a-z0-9]+ entries through espionage, two entries by other means and no entries by the time passed by\\.$",
			Says(briefing.Lead));

		// The main page's box: each item its page's title as a link and the day collected, no source; the way to the whole.
		CWikiPage main = y.Wiki.Page(state, CWikiAddress.Main, "GER")!;
		CWikiSection box = Section(main, "Recent intelligence");
		string collected = y.Wiki.Words.Date(CDate.FromDayNumber(today));
		List<List<CWikiRun>> items = box.Blocks[0].List!.Items;
		List<CWikiRun> sovItem = items.Single(item => item[0].Text == "Soviet Union");
		Assert.Equal("Soviet Union – Collected: " + collected, Says(sovItem));
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "SOV"), sovItem[0].Link);
		Assert.Single(sovItem, run => run.Link is not null);
		Assert.Equal(new CWikiAddress(EWikiKind.War, "1"), items.Single(item => item[0].Text == "Border War")[0].Link);
		Assert.All(items.Select(Says), item => Assert.Matches("^[^–]+ – Collected: [^–]+$", item));
		Assert.DoesNotContain(items.Select(Says), item => item.Contains("Espionage", StringComparison.Ordinal)
			|| item.Contains("Annexation", StringComparison.Ordinal) || item.Contains("War ended", StringComparison.Ordinal));
		Assert.Equal(CWikiAddress.Discoveries, box.Blocks[^1].Paragraph!.Single().Link);
		// None with fog of war off.
		state.GamePlay.WikiIntel = EWikiIntelRule.Open;
		Assert.DoesNotContain(y.Wiki.Page(state, CWikiAddress.Main, "GER")!.Sections, s => s.Heading == "Recent intelligence");
	}

	[Fact]
	public void A_country_surrendered_to_the_readers_side_is_opened_by_its_surrender_and_one_surrendered_to_another_is_not()
	{
		CYear y = Year();
		CGameState state = y.State;
		int today = state.Date.DayNumber;
		// Poland surrenders to the Soviet Union, then to Germany, in the fortnight: only the second opens its records.
		state.SetClock(state.TotalHours - 10L * 24);
		state.Playthrough.Surrendered(state, state.Country(Pol)!, state.Country(Sov)!);
		state.SetClock(state.TotalHours + 4L * 24);
		Assert.Null(y.Wiki.Access(state, "GER").OpenedBy("POL"));
		state.Playthrough.Surrendered(state, state.Country(Pol)!, state.Country(Ger)!);
		state.SetClock(state.TotalHours + 6L * 24);

		CWikiAccess access = y.Wiki.Access(state, "GER");
		Assert.Equal(EWikiIntelSource.Surrender, access.OpenedBy("POL"));
		Assert.Equal(EWikiIntelSource.Surrender, access.KnownSource("POL"));
		CWikiPage briefing = y.Wiki.Page(state, CWikiAddress.Discoveries, "GER")!;
		var row = Table(briefing, OtherMeans).Rows.Single(r => Says(r.Cells[0]) == "Poland");
		Assert.Equal(y.Wiki.Words.Date(CDate.FromDayNumber(today - 6)), Says(row.Cells[3]));
		Assert.Equal("Surrender", Says(row.Cells[2]));
		Assert.Contains(Section(y.Wiki.Page(state, CWikiAddress.Main, "GER")!, "Recent intelligence").Blocks[0].List!.Items.Select(Says),
			item => item == "Poland – Collected: " + y.Wiki.Words.Date(CDate.FromDayNumber(today - 6)));
	}

	[Fact]
	public void What_time_alone_released_is_a_table_of_countries_and_neither_a_new_page_nor_in_the_box()
	{
		CYear y = Year();
		CGameState state = y.State;
		// Day 570: a year back is day 205, past the 1st Legions Division's raising on day 200 - reached on day 565, by time.
		state.SetClock(y.Start + 570L * 24);
		int today = state.Date.DayNumber;
		CWikiAccess access = y.Wiki.Access(state, "GER");
		var legions = new CWikiAddress(EWikiKind.Unit, "603");
		Assert.True(access.Visible(legions));
		Assert.Equal((y.StartDay + 565, EWikiIntelSource.Time), access.Collected(legions, y.StartDay + 200));

		CWikiPage briefing = y.Wiki.Page(state, CWikiAddress.Discoveries, "GER")!;
		Assert.DoesNotContain(briefing.Sections, s => s.Heading == Espionage);
		CWikiTable timed = Table(briefing, "Time passed by");
		var poland = timed.Rows.Single(row => Says(row.Cells[0]) == "Poland");
		Assert.Equal(y.Wiki.Words.Date(CDate.FromDayNumber(today - 365)), Says(poland.Cells[1]));
		Assert.Equal(y.Wiki.Words.Date(CDate.FromDayNumber(today)), Says(poland.Cells[2]));
		Assert.DoesNotContain(Lines(y.Wiki, briefing), line => line.Contains("1st Legions Division", StringComparison.Ordinal));
		CWikiSection box = Section(y.Wiki.Page(state, CWikiAddress.Main, "GER")!, "Recent intelligence");
		Assert.DoesNotContain(box.Blocks, b => b.List is not null);
	}

	[Fact]
	public void A_country_with_no_government_is_in_no_table_of_the_briefing_nor_the_box_and_never_holds_the_worlds_day_back()
	{
		// A mod's helper whose files declare no minister (CWikiRanking), in exile so it counts as a country of the world.
		var helper = new CCountry { Tag = new CCountryTag("HLP"), Name = "Helper", DefinitionFile = "", InExile = true };
		CYear y = Year(helpers: new[] { helper });
		CGameState state = y.State;
		state.SetClock(y.Start + 570L * 24);
		int today = state.Date.DayNumber;

		// Known by time alone, as Poland is: Poland is in the briefing's table of time, the helper is not.
		CWikiAccess access = y.Wiki.Access(state, "GER");
		Assert.Equal(today - 365, access.KnownDay("HLP"));
		List<string> timed = Table(y.Wiki.Page(state, CWikiAddress.Discoveries, "GER")!, "Time passed by").Rows.Select(row => Says(row.Cells[0])).ToList();
		Assert.Contains("Poland", timed);
		Assert.DoesNotContain("Helper", timed);

		// The Soviet Union and Poland spied on to a fortnight back: the world's day is theirs, not the helper's year.
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		SetSpies(state, Ger, Pol, wholeSpies: 10);
		NextHour(state);
		access = y.Wiki.Access(state, "GER");
		Assert.Equal(today - 365, access.KnownDay("HLP"));
		Assert.Equal(today - 14, access.WorldDay);
		Assert.Equal(today - 14, access.SeenDay(CWikiCountriesPage.Address));

		// The helper spied on too: a newer revision of the others', not of its; nor in the main page's box. Its page stays.
		SetSpies(state, Ger, helper.Tag, wholeSpies: 10);
		NextHour(state);
		Assert.Equal(today - 14, y.Wiki.Access(state, "GER").KnownDay("HLP"));
		CWikiPage briefing = y.Wiki.Page(state, CWikiAddress.Discoveries, "GER")!;
		List<string> spied = Table(briefing, Espionage, "Newer revisions").Rows.Select(row => Says(row.Cells[0])).ToList();
		Assert.Contains("Soviet Union", spied);
		Assert.DoesNotContain("Helper", spied);
		Assert.DoesNotContain(Lines(y.Wiki, briefing), line => line.Contains("Helper", StringComparison.Ordinal));
		CWikiSection box = Section(y.Wiki.Page(state, CWikiAddress.Main, "GER")!, "Recent intelligence");
		List<string> items = box.Blocks.Single(b => b.List is not null).List!.Items.Select(Says).ToList();
		Assert.Contains(items, item => item.StartsWith("Soviet Union – ", StringComparison.Ordinal));
		Assert.DoesNotContain(items, item => item.Contains("Helper", StringComparison.Ordinal));
		Assert.NotNull(y.Wiki.Page(state, new CWikiAddress(EWikiKind.Country, "HLP"), "GER"));
	}

	[Fact]
	public void The_page_header_names_each_cause_in_its_own_words()
	{
		CYear y = Year();
		string day = y.Wiki.Words.Date(CDate.FromDayNumber(y.StartDay));
		foreach ((EWikiIntelSource source, string word) in new[]
		{
			(EWikiIntelSource.WarEnded, "War ended"), (EWikiIntelSource.Annexation, "Annexation"),
			(EWikiIntelSource.Surrender, "Surrender"), (EWikiIntelSource.Espionage, "Espionage"), (EWikiIntelSource.Time, "Time"),
		})
		{
			Assert.Equal(word, CWiki.IntelSourceWord(y.Wiki.Words, source));
			Assert.Equal("Source: " + word + " [collected: " + day + "]", Says(y.Wiki.IntelHeader(source, y.StartDay)[1]));
		}
	}

	// ---- 4. One view shared, and its key ----------------------------------------------------------------------------

	[Fact]
	public void One_view_is_shared_by_pages_searches_and_random_articles_until_the_hour_or_the_rule_moves()
	{
		CYear y = Year();
		CGameState state = y.State;
		CWikiAccess first = y.Wiki.Access(state, "GER");
		y.Wiki.Page(state, CWikiAddress.Main, "GER");
		y.Wiki.Search(state, "Rifle", player: "GER");
		y.Wiki.Search(state, "Rifle Di", player: "GER");
		y.Wiki.RandomArticle(state, new Random(1), "GER");
		Assert.Same(first, y.Wiki.Access(state, "GER"));
		Assert.NotSame(first, y.Wiki.Access(state, "SOV"));
		CWikiAccess again = y.Wiki.Access(state, "GER");
		Assert.NotSame(again, y.Wiki.Access(state, "GER", endGame: true));
		CWikiAccess back = y.Wiki.Access(state, "GER");
		Assert.Equal(EWikiIntelRule.FogOfWar, back.Rule);
		state.GamePlay.WikiIntel = EWikiIntelRule.Open;
		CWikiAccess open = y.Wiki.Access(state, "GER");
		Assert.NotSame(back, open);
		Assert.Equal(EWikiIntelRule.Open, open.Rule);
		state.GamePlay.WikiIntel = EWikiIntelRule.FogOfWar;
		CWikiAccess fow = y.Wiki.Access(state, "GER");
		Assert.NotSame(open, fow);
		Assert.Equal(EWikiIntelRule.FogOfWar, fow.Rule);
		NextHour(state);
		Assert.NotSame(fow, y.Wiki.Access(state, "GER"));
	}

	[Fact]
	public void The_key_the_window_keeps_pages_by_reads_nothing_of_the_record_and_never_moves_under_the_open_rule()
	{
		(CGameState state, _) = CreateWorld(rule: EWikiIntelRule.Open);
		CWikiAccessKey open = CWikiAccess.KeyOf(state, "GER", endGame: false);
		state.SetClock(state.TotalHours + 40L * 24);
		Assert.Equal(open, CWikiAccess.KeyOf(state, "GER", endGame: false));
		Assert.Equal(open, CWikiAccess.KeyOf(state, "", endGame: false));

		state.GamePlay.WikiIntel = EWikiIntelRule.FogOfWar;
		CWikiAccessKey hidden = CWikiAccess.KeyOf(state, "ger", endGame: false);
		Assert.NotEqual(open, hidden);
		Assert.Equal("GER", hidden.Player);
		Assert.Equal(open, CWikiAccess.KeyOf(state, "GER", endGame: true));
		state.SetClock(state.TotalHours + 24);
		Assert.NotEqual(hidden, CWikiAccess.KeyOf(state, "GER", endGame: false));
	}

	// ---- 9. The rule's key of the save, and intel_change through a save --------------------------------------------

	/// <summary>
	/// A save read into a fresh game - a new game's fog of war on - as the loader reads its top: what a key left out
	/// says first, then every block in its order.
	/// </summary>
	private static CGameState LoadTop(string save, CGameState saved, EWikiIntelRule freshRule = EWikiIntelRule.FogOfWar)
	{
		(CGameState loaded, _) = CreateWorld(rule: freshRule);
		loaded.SetClock(saved.TotalHours);
		loaded.Playthrough.Clear();
		CSaveTop.BeforeRead(loaded);
		var report = new CSaveReport();
		foreach (ClausewitzNode node in ClausewitzParser.Parse(save).Children)
		{
			CSaveTop.Read(loaded, node, report);
		}
		return loaded;
	}

	[Fact]
	public void The_switch_names_the_rule_on_or_off()
	{
		Assert.Equal("on", CWikiIntelRuleNames.Name(EWikiIntelRule.FogOfWar));
		Assert.Equal("off", CWikiIntelRuleNames.Name(EWikiIntelRule.Open));
		foreach (string on in new[] { "on", "ON", " yes " })
		{
			Assert.Equal(EWikiIntelRule.FogOfWar, CWikiIntelRuleNames.Named(on));
		}
		foreach (string off in new[] { "off", "no" })
		{
			Assert.Equal(EWikiIntelRule.Open, CWikiIntelRuleNames.Named(off));
		}
		// The names of the modes the rule had on the unreleased branch it was made on are no names.
		foreach (string none in new[] { "everything", "fow", "discovery", "open" })
		{
			Assert.Null(CWikiIntelRuleNames.Named(none));
		}
	}

	[Fact]
	public void The_rule_is_a_key_of_the_save_top_and_a_save_without_it_loads_open()
	{
		foreach (EWikiIntelRule rule in new[] { EWikiIntelRule.Open, EWikiIntelRule.FogOfWar })
		{
			(CGameState source, _) = CreateWorld(rule: rule);
			string save = CSaveWriter.Write(source);
			ClausewitzNode top = ClausewitzParser.Parse(save);
			ClausewitzNode? key = top.Children.SingleOrDefault(n => n.Key == CSaveTop.WikiIntelKey);
			// Written both ways: fog of war on is yes, off no.
			Assert.Equal(rule == EWikiIntelRule.FogOfWar ? "yes" : "no", key?.Value);
			// No longer inside the statistics record.
			Assert.DoesNotContain(top.Get(CSaveStatistics.Key)!.Children, n => n.Key == "wiki_intel");

			// Read back into a fresh game of either rule, the save's.
			Assert.Equal(rule, LoadTop(save, source).GamePlay.WikiIntel);
			Assert.Equal(rule, LoadTop(save, source, EWikiIntelRule.Open).GamePlay.WikiIntel);
		}

		// A new game's fog is on.
		Assert.Equal(EWikiIntelRule.FogOfWar, new CGamePlaySettings().WikiIntel);

		// A save without the key - one made before the rule - is read with the fog off, though a new game's is on.
		(CGameState old, _) = CreateWorld(rule: EWikiIntelRule.FogOfWar);
		string oldSave = string.Join("\n", CSaveWriter.Write(old).Split('\n')
			.Where(line => !line.TrimStart().StartsWith(CSaveTop.WikiIntelKey, StringComparison.Ordinal)));
		Assert.DoesNotContain(CSaveTop.WikiIntelKey, oldSave, StringComparison.Ordinal);
		Assert.Equal(EWikiIntelRule.Open, LoadTop(oldSave, old).GamePlay.WikiIntel);

		// A faithful game's save says nothing of it, being the original's key for key.
		(CGameState faithful, _) = CreateWorld(rule: EWikiIntelRule.FogOfWar);
		faithful.Rules.CopyFrom(new CRules());
		Assert.DoesNotContain(CSaveTop.WikiIntelKey, CSaveWriter.Write(faithful), StringComparison.Ordinal);

		// yes is on and no is off, neither reported.
		foreach ((string word, EWikiIntelRule read) in new[] { ("no", EWikiIntelRule.Open), ("yes", EWikiIntelRule.FogOfWar) })
		{
			(CGameState given, _) = CreateWorld(rule: read == EWikiIntelRule.Open ? EWikiIntelRule.FogOfWar : EWikiIntelRule.Open);
			var heard = new CSaveReport();
			Assert.True(CSaveTop.Read(given, ClausewitzParser.Parse(CSaveTop.WikiIntelKey + "=" + word).Children.Single(), heard));
			Assert.Equal(read, given.GamePlay.WikiIntel);
			Assert.Empty(heard.UnreadKeys);
		}

		// A word that is no rule is reported and read as off.
		(CGameState state, _) = CreateWorld(rule: EWikiIntelRule.FogOfWar);
		var report = new CSaveReport();
		Assert.True(CSaveTop.Read(state, ClausewitzParser.Parse(CSaveTop.WikiIntelKey + "=everything").Children.Single(), report));
		Assert.Equal(EWikiIntelRule.Open, state.GamePlay.WikiIntel);
		Assert.NotEmpty(report.UnreadKeys);
	}

	/// <summary>The clock to the next day's turn, the record's hour run over it: what the day's look writes.</summary>
	private static void TurnDay(CGameState state)
	{
		long next = (state.TotalHours / CGameState.HoursPerDay + 1) * CGameState.HoursPerDay;
		state.SetClock(next - 1);
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>The rows of <c>intel_change</c>, each as its hour, its two countries' tags and its figures.</summary>
	private static List<string> IntelRows(CGameState state)
	{
		CPlaythroughTable t = state.Playthrough.TableNamed(CPlaythroughIntel.TableName)!;
		return Enumerable.Range(0, t.Count).Select(row => string.Join(" ", new[] { t.Hours[row].ToString() }
			.Concat(Enumerable.Range(0, t.Columns.Length).Select(column => column == t.ColumnOf("country") || column == t.ColumnOf("target")
				? state.Playthrough.Texts.Text(t[row, column]) : t[row, column].ToString())))).ToList();
	}

	[Fact]
	public void Intel_change_writes_a_row_only_where_a_pair_changes_and_survives_a_save_row_for_row()
	{
		(CGameState state, CWiki _) = CreateWorld(startDate: new CDate(1939, 1, 31), rule: EWikiIntelRule.FogOfWar);
		// Three spies in the Soviet Union against no counter-intelligence: a factor of 0.3, a row. One in Poland against a
		// counter-intelligence of 0.1: a factor of nought, the full year's lag every reader has anyway - no row.
		SetSpies(state, Ger, Sov, wholeSpies: 3);
		SetSpies(state, Ger, Pol, wholeSpies: 1);
		SetCounterIntel(state, Pol, 0.1);
		TurnDay(state);
		long first = state.TotalHours;
		Assert.Equal(new[] { $"{first} GER SOV 3000 300 0" }, IntelRows(state));
		// Nothing changed: no row, day after day - across a month's turn too.
		TurnDay(state);
		TurnDay(state);
		Assert.Single(IntelRows(state));

		// Saved and loaded, the table is the same row for row, and the loaded game knows each pair's last row: the same
		// spies write nothing there either.
		CGameState loaded = LoadTop(CSaveWriter.Write(state), state);
		Assert.Equal(IntelRows(state), IntelRows(loaded));
		SetSpies(loaded, Ger, Sov, wholeSpies: 3);
		SetSpies(loaded, Ger, Pol, wholeSpies: 1);
		SetCounterIntel(loaded, Pol, 0.1);
		loaded.Playthrough.Start(loaded);
		foreach (CGameState game in new[] { state, loaded })
		{
			TurnDay(game);
			// The spies taken away: a row of none, once.
			SetSpies(game, Ger, Sov, wholeSpies: 0);
			TurnDay(game);
			TurnDay(game);
		}
		Assert.Equal(2, IntelRows(state).Count);
		Assert.EndsWith(" GER SOV 0 0 0", IntelRows(state)[1], StringComparison.Ordinal);
		Assert.Equal(IntelRows(state), IntelRows(loaded));
	}

	[Fact]
	public void Spies_placed_and_taken_away_within_a_month_keep_what_they_unlocked_and_the_day_it_was_collected()
	{
		CYear y = Year();
		CGameState state = y.State;
		var sov = new CWikiAddress(EWikiKind.Country, "SOV");
		// Ten spies for three days, then none.
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		TurnDay(state);
		int placed = state.Date.DayNumber;
		TurnDay(state);
		TurnDay(state);
		int reached = state.Date.DayNumber;
		Assert.Equal((reached, EWikiIntelSource.Espionage), y.Wiki.Access(state, "GER").Collected("SOV", reached - 14));
		SetSpies(state, Ger, Sov, wholeSpies: 0);
		TurnDay(state);
		Assert.Equal(2, IntelRows(state).Count(row => row.Contains(" GER SOV ", StringComparison.Ordinal)));

		// Ten days on, inside the month: still known to the last day with spies less its lag, by espionage, collected then.
		for (int day = 0; day < 10; day++)
		{
			TurnDay(state);
		}
		CWikiAccess access = y.Wiki.Access(state, "GER");
		Assert.Equal(placed + 2 - 14, access.KnownDay("SOV"));
		Assert.Equal(EWikiIntelSource.Espionage, access.KnownSource("SOV"));
		Assert.Equal((reached, EWikiIntelSource.Espionage), access.Collected("SOV", access.KnownDay("SOV")));
		CWikiPage page = y.Wiki.Page(state, sov, "GER")!;
		Assert.Equal(placed + 2 - 14, page.Address.AsOfDay);
		Assert.Equal("Source: Espionage [collected: " + y.Wiki.Words.Date(CDate.FromDayNumber(reached)) + "]", Says(page.Hatnotes[1]));
	}

	[Fact]
	public void The_year_floor_is_collected_the_day_time_releases_it_and_the_header_is_two_lines()
	{
		CYear y = Year();
		CGameState state = y.State;
		int today = state.Date.DayNumber;
		var sov = new CWikiAddress(EWikiKind.Country, "SOV");
		CWikiAccess access = y.Wiki.Access(state, "GER");
		Assert.Equal(EWikiIntelSource.Time, access.KnownSource("SOV"));
		Assert.Equal((today, EWikiIntelSource.Time), access.Collected("SOV", today - 365));
		Assert.Equal((today - 1, EWikiIntelSource.Time), access.Collected("SOV", today - 366));
		Assert.Equal((today, EWikiIntelSource.Time), access.SeenSource(sov));

		// The latest revision: the two lines and no other note - not the past page's caveat.
		CWikiPage page = y.Wiki.Page(state, sov, "GER")!;
		Assert.Equal(new[]
		{
			"This is the latest revision available to our intelligence.",
			"Source: Time [collected: " + y.Wiki.Words.Date(CDate.FromDayNumber(today)) + "]",
		}, page.Hatnotes.Select(Says).ToArray());
		Assert.NotNull(page.Revision);
		// An earlier revision opened on purpose: the past page's caveat, and neither line.
		CWikiPage older = y.Wiki.Page(state, sov with { AsOfDay = y.StartDay + 10 }, "GER")!;
		Assert.Contains(older.Hatnotes, note => Says(note).StartsWith("Some figures", StringComparison.Ordinal));
		Assert.DoesNotContain(older.Hatnotes, note => Says(note).Contains("latest revision available", StringComparison.Ordinal));
		// A list, a kind not kept for past days, has the same two lines and a revision header of its day: no older or
		// newer revision offered, its latest the page the reader sees.
		CWikiPage list = y.Wiki.Page(state, new CWikiAddress(EWikiKind.Countries, ""), "GER")!;
		Assert.Equal(new[]
		{
			"This is the latest revision available to our intelligence.",
			"Source: Time [collected: " + y.Wiki.Words.Date(CDate.FromDayNumber(today)) + "]",
		}, list.Hatnotes.Select(Says).ToArray());
		Assert.Equal("Revision as of " + y.Wiki.Words.Date(CDate.FromDayNumber(today - 365)), Says(list.Revision!.Title));
		Assert.Equal(new[] { "← Older revision", " | ", "Latest revision (" + y.Wiki.Words.Date(CDate.FromDayNumber(today - 365)) + ")", " | ", "Newer revision →" },
			list.Revision.Steps.Select(step => step.Text).ToArray());
		Assert.DoesNotContain(list.Revision.Steps, step => step.Link is { AsOfDay: > 0 });
		// An ally's page is live: no header.
		CWikiPage ita = y.Wiki.Page(state, new CWikiAddress(EWikiKind.Country, "ITA"), "GER")!;
		Assert.DoesNotContain(ita.Hatnotes, note => Says(note).Contains("our intelligence", StringComparison.Ordinal));
	}

	[Fact]
	public void The_briefing_is_ordered_by_the_day_collected_and_leaves_diplomacy_out()
	{
		CYear y = Year();
		CGameState state = y.State;
		int today = state.Date.DayNumber;
		long Day(int day) => (long)day * CGameState.HoursPerDay;
		// Ten spies in the Soviet Union from five days back to three: known to 18 days back, collected four days back. Poland
		// a year back, collected today by time.
		RecordIntelChange(state, Ger, Sov, Day(today - 5), spiesRaw: 10_000, factorRaw: 1000);
		RecordIntelChange(state, Ger, Sov, Day(today - 3), spiesRaw: 0, factorRaw: 0);
		NextHour(state);
		CWikiPage briefing = y.Wiki.Page(state, CWikiAddress.Discoveries, "GER")!;
		CWikiTable revisions = Table(briefing, Espionage, "Newer revisions");
		Assert.Equal(new[] { "Soviet Union" }, revisions.Rows.Select(row => Says(row.Cells[0])).ToArray());
		Assert.Equal(y.Wiki.Words.Date(CDate.FromDayNumber(today - 4)), Says(revisions.Rows[0].Cells[2]));
		Assert.Equal(y.Wiki.Words.Date(CDate.FromDayNumber(today - 18)), Says(revisions.Rows[0].Cells[1]));
		// Poland, known by time alone, in a section of its own: the country, the day known to, the day collected.
		CWikiTable timed = Table(briefing, "Time passed by");
		Assert.Equal(new[] { "Country", "Known to", "Collected" }, timed.Columns.Select(c => c.Header).ToArray());
		Assert.Equal(new[] { "Poland" }, timed.Rows.Select(row => Says(row.Cells[0])).ToArray());
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "POL"), timed.Rows[0].Cells[0].Single().Link);
		Assert.Equal(y.Wiki.Words.Date(CDate.FromDayNumber(today - 365)), Says(timed.Rows[0].Cells[1]));
		Assert.Equal(y.Wiki.Words.Date(CDate.FromDayNumber(today)), Says(timed.Rows[0].Cells[2]));
		// The Soviet division, raised before the day the spies reached: collected the first day they were there.
		CWikiTable fresh = Table(briefing, Espionage, "Pages to read for the first time");
		var rifle = fresh.Rows.Single(row => Says(row.Cells[0]) == "1st Rifle Division");
		Assert.Equal(y.Wiki.Words.Date(CDate.FromDayNumber(today - 5)), Says(rifle.Cells[3]));
		Assert.Equal(4, rifle.Cells.Count);
		// The main page's box in the same order, time's left out: the Soviet Union's four days back, the division's five.
		List<string> box = Section(y.Wiki.Page(state, CWikiAddress.Main, "GER")!, "Recent intelligence").Blocks[0].List!.Items.Select(Says).ToList();
		Assert.DoesNotContain(box, item => item.StartsWith("Poland", StringComparison.Ordinal));
		int sovItem = box.FindIndex(item => item.StartsWith("Soviet Union", StringComparison.Ordinal));
		int division = box.FindIndex(item => item.StartsWith("1st Rifle Division", StringComparison.Ordinal));
		Assert.True(sovItem >= 0 && sovItem < division);
		Assert.Equal("Soviet Union – Collected: " + y.Wiki.Words.Date(CDate.FromDayNumber(today - 4)), box[sovItem]);
		Assert.Equal("1st Rifle Division – Collected: " + y.Wiki.Words.Date(CDate.FromDayNumber(today - 5)), box[division]);

		// Allied instead, from ten days back to five: known to six days back by diplomacy - not intelligence, not listed.
		CYear z = Year();
		RecordIntelChange(z.State, Ger, Sov, Day(today - 10), spiesRaw: 0, factorRaw: 0, allied: true);
		RecordIntelChange(z.State, Ger, Sov, Day(today - 5), spiesRaw: 0, factorRaw: 0);
		NextHour(z.State);
		CWikiAccess access = z.Wiki.Access(z.State, "GER");
		Assert.Equal(today - 6, access.KnownDay("SOV"));
		Assert.Equal(EWikiIntelSource.Diplomacy, access.KnownSource("SOV"));
		CWikiPage quiet = z.Wiki.Page(z.State, CWikiAddress.Discoveries, "GER")!;
		Assert.DoesNotContain(quiet.Sections.SelectMany(s => s.Blocks).Where(b => b.Table is not null).SelectMany(b => b.Table!.Rows),
			row => Says(row.Cells[0]) == "Soviet Union");
		// The box, time's Poland left out of it too, says nothing was released.
		CWikiSection quietBox = Section(z.Wiki.Page(z.State, CWikiAddress.Main, "GER")!, "Recent intelligence");
		Assert.DoesNotContain(quietBox.Blocks, b => b.List is not null);
		// Its page, no longer live, names diplomacy as its source.
		Assert.StartsWith("Source: Diplomacy [collected: ", Says(z.Wiki.Page(z.State, new CWikiAddress(EWikiKind.Country, "SOV"), "GER")!.Hatnotes[1]), StringComparison.Ordinal);
	}

	// ---- 12. The pages beside the rule (the review of 2026-12-12) ---------------------------------------------------

	[Fact]
	public void A_sea_zone_nobody_owns_is_seen_at_the_worlds_day_and_no_later()
	{
		CYear y = Year();
		CWikiAccess access = y.Wiki.Access(y.State, "GER");
		int today = y.State.Date.DayNumber;
		Assert.Equal(today - 365, access.WorldDay);
		// The Baltic has no owner and no holder: its page lists every battle fought in it, whoever fought - the world's day,
		// where no country named was read as live.
		Assert.Equal(access.WorldDay, access.SeenDay(new CWikiAddress(EWikiKind.Province, "5")));
		// A province of the reader's is live, and another's its owner's day.
		Assert.Equal(0, access.SeenDay(new CWikiAddress(EWikiKind.Province, "1")));
		Assert.Equal(access.KnownDay("POL"), access.SeenDay(new CWikiAddress(EWikiKind.Province, "4")));
	}

	[Fact]
	public void A_war_still_fought_is_not_live_for_one_of_its_countries_annexed()
	{
		CYear y = Year();
		CGameState state = y.State;
		int today = state.Date.DayNumber;
		var war = new CWikiAddress(EWikiKind.War, "1");
		Assert.Equal(today - 365, y.Wiki.Access(state, "GER").SeenDay(war));

		// Poland annexed by the Soviet Union ten days ago, its land gone: its own pages are open to all, live.
		long annexed = state.TotalHours - 10L * 24;
		CPlaythroughTable table = state.Playthrough.TableNamed("annexed")!;
		table.Add(annexed, state.Playthrough.Texts.Of("POL"), state.Playthrough.Texts.Of("SOV"));
		state.Province(4).Owner = Sov;
		state.Province(4).Controller = Sov;
		NextHour(state);
		CWikiAccess access = y.Wiki.Access(state, "GER");
		Assert.True(access.IsLive("POL"));
		Assert.Equal(0, access.SeenDay(new CWikiAddress(EWikiKind.Country, "POL")));
		// The border war the Soviet Union fights on is not: Poland's archives tell of it to the day they were opened, so the
		// reader sees it at that day - not today, with everything the Soviet Union has done since.
		Assert.Equal((int)(annexed / 24), access.SeenDay(war));
		Assert.Equal((int)(annexed / 24), access.SeenDay(new CWikiAddress(EWikiKind.Battle, y.SovPol.ToString())));
	}

	[Fact]
	public void The_day_a_country_is_known_to_does_not_go_back_when_it_is_given_land_again()
	{
		CYear y = Year();
		CGameState state = y.State;
		long annexed = state.TotalHours - 40L * 24, released = state.TotalHours - 5L * 24;
		state.Playthrough.TableNamed("annexed")!.Add(annexed, state.Playthrough.Texts.Of("POL"), state.Playthrough.Texts.Of("SOV"));
		// Given Warsaw again five days ago: it holds land, so its archives are open no more.
		CPlaythroughTable owners = state.Playthrough.TableNamed("province_owner")!;
		owners.Add(released, 4, state.Playthrough.Texts.Of("SOV"), state.Playthrough.Texts.Of("POL"), 0);
		NextHour(state);
		CWikiAccess access = y.Wiki.Access(state, "GER");
		Assert.False(access.IsLive("POL"));
		// What stood open until then was read: known to the day it was released, not a year back.
		Assert.Equal((int)(released / 24), access.KnownDay("POL"));
		Assert.Equal(EWikiIntelSource.Annexation, access.KnownSource("POL"));
	}

	[Fact]
	public void Spies_in_a_government_in_exile_leave_their_row_and_what_they_gave_stays()
	{
		var exile = new CCountry { Tag = new CCountryTag("EXL"), Name = "Exiles", DefinitionFile = "", InExile = true };
		CYear y = Year(helpers: new[] { exile });
		CGameState state = y.State;
		SetSpies(state, Ger, exile.Tag, wholeSpies: 10);
		TurnDay(state);
		int spied = state.Date.DayNumber;
		// The record tells of them, as the Wiki counts them today: a row, where a country holding no land had none.
		Assert.Contains(IntelRows(state), row => row.Contains(" GER EXL 10000 ", StringComparison.Ordinal));
		Assert.Equal(spied - 14, y.Wiki.Access(state, "GER").KnownDay("EXL"));

		// Taken away, and a month on: still known to what they gave, not back to a year ago.
		SetSpies(state, Ger, exile.Tag, wholeSpies: 0);
		TurnDay(state);
		state.SetClock(state.TotalHours + 30L * 24);
		Assert.True(y.Wiki.Access(state, "GER").KnownDay("EXL") >= spied - 14);
	}

	[Fact]
	public void A_notes_figure_of_a_foreign_country_is_what_its_own_page_gives()
	{
		CYear y = Year();
		CGameState state = y.State;
		// The Soviet Union's industry a month into the game, and last month - which the reader, a year behind, has not got.
		RecordCountryMonth(state, Sov, y.Start + 30L * 24, ic: 111);
		RecordCountryMonth(state, Sov, state.TotalHours - 20L * 24, ic: 999);
		RecordCountryMonth(state, Ger, state.TotalHours - 20L * 24, ic: 555);
		state.Notes.Write(CWikiNotes.Key(CWikiNotes.Article("Figures")), "Figures", "Theirs: {{figure|ic|SOV}}. Ours: {{figure|ic|GER}}.", true, state.Date.DayNumber);
		string said = string.Join("\n", Lines(y.Wiki, y.Wiki.Page(state, CWikiNotes.Article("Figures"), "GER")!));
		Assert.Contains("Theirs: 111 IC", said);
		Assert.DoesNotContain("999", said);
		Assert.Contains("Ours: 555 IC", said);

		// With the fog off, the latest of both.
		state.GamePlay.WikiIntel = EWikiIntelRule.Open;
		NextHour(state);
		said = string.Join("\n", Lines(y.Wiki, y.Wiki.Page(state, CWikiNotes.Article("Figures"), "GER")!));
		Assert.Contains("Theirs: 999 IC", said);
	}
}
