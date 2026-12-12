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
/// Wiki intelligence filtering (<see cref="EWikiIntelRule"/>, <see cref="CWikiAccess"/>, and
/// <see cref="CWikiDiscoveriesPage"/>): espionage lag curves, allied intel sharing, console cheats,
/// observer/end-of-game bypass, country dual display, unit/ship/OOB/search anti-leak, historical
/// revision clamping, monotonic <c>intel_month</c> horizons, declassification, discoveries, and save/load.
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

	private static CBuilding[] StandardBuildings() => new[]
	{
		new CBuilding(0, "industry", 10, "", CFixedPoint.Zero),
		new CBuilding(1, "land_fort", 10, "", CFixedPoint.Zero),
		new CBuilding(2, "radar_station", 10, "", CFixedPoint.Zero),
	};

	private static (CGameState State, CWiki Wiki) CreateWorld(
		CDate? startDate = null,
		EWikiIntelRule rule = EWikiIntelRule.Discovery,
		EFix[]? withoutFixes = null,
		CCountry[]? extraCountries = null)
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

		var state = new CGameState(date, provinces, countries, buildings: buildings, technologies: technologies)
		{
			TechnologyFolders = new[] { "armour_folder" },
		};
		state.Rules.CopyFrom(new CRules(withoutFixes ?? Array.Empty<EFix>()));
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

	private static void RecordIntelMonth(CGameState state, CCountryTag viewer, CCountryTag target, long hour, int spiesRaw, int factorRaw, bool allied = false)
	{
		CPlaythroughTable table = state.Playthrough.TableNamed("intel_month")!;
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

	// ---- 1. Lag curve boundaries -------------------------------------------------------------------------------------

	[Fact]
	public void Lag_curve_boundaries_counter_intel_and_minister_intel_fix()
	{
		// HasNone or F <= 0 -> 365 days; F >= 1.0 -> 14 days.
		Assert.Equal(365, CWikiAccess.LagDays(0.5, hasNone: true));
		Assert.Equal(365, CWikiAccess.LagDays(0.0, hasNone: false));
		Assert.Equal(365, CWikiAccess.LagDays(-0.25, hasNone: false));
		Assert.Equal(14, CWikiAccess.LagDays(1.0, hasNone: false));
		Assert.Equal(14, CWikiAccess.LagDays(1.35, hasNone: false));

		// Monotonically decreasing between 0 and 1.
		int lagLow = CWikiAccess.LagDays(0.2, hasNone: false);
		int lagMid = CWikiAccess.LagDays(0.5, hasNone: false);
		int lagHigh = CWikiAccess.LagDays(0.8, hasNone: false);
		Assert.True(365 > lagLow && lagLow > lagMid && lagMid > lagHigh && lagHigh > 14);

		// open_society (counter_intelligence = -0.25) vs totalitarian_system (+0.25) with identical spy count.
		(CGameState state, CWiki wiki) = CreateWorld(extraCountries: new[]
		{
			new CCountry { Tag = Swe, Name = "Sweden", DefinitionFile = "", Capital = 1 },
		});
		SetSpies(state, Ger, Swe, wholeSpies: 5);
		SetSpies(state, Ger, Sov, wholeSpies: 5);
		SetCounterIntel(state, Swe, -0.25); // open_society
		SetCounterIntel(state, Sov, +0.25); // totalitarian_system

		CWikiAccess access = wiki.Access(state, "GER");
		(double openFactor, bool openNone) = access.LiveSpyFactor("SWE");
		(double totFactor, bool totNone) = access.LiveSpyFactor("SOV");
		Assert.False(openNone);
		Assert.False(totNone);
		Assert.Equal(0.75, openFactor, precision: 3);
		Assert.Equal(0.25, totFactor, precision: 3);
		int openLag = CWikiAccess.LagDays(openFactor, openNone);
		int totLag = CWikiAccess.LagDays(totFactor, totNone);
		Assert.True(openLag < totLag);

		// Sub-1 spy (< 1000 raw) -> HasNone = true -> 365 days even if counter_intelligence is negative.
		CGameState.Presence(state.Country(Ger)!, state.Country(Swe)!).Level = 999;
		CWikiAccess subSpyAccess = wiki.Access(state, "GER");
		(double subFactor, bool subNone) = subSpyAccess.LiveSpyFactor("SWE");
		Assert.True(subNone);
		Assert.Equal(365, CWikiAccess.LagDays(subFactor, subNone));

		// EFix.MinisterIntel (offmap_political_intel + peace_offmap_intel) increases factor and reduces lag.
		(CGameState enhanced, CWiki enhancedWiki) = CreateWorld();
		SetSpies(enhanced, Ger, Sov, wholeSpies: 5);
		CCountry ger = enhanced.Country(Ger)!;
		int baseLag = CWikiAccess.LagDays(enhancedWiki.Access(enhanced, "GER").LiveSpyFactor("SOV").Factor, false);

		ger.Modifier.Set(CCountryIntel.PoliticalIntel, new CFixedPoint(150)); // +0.15
		ger.Modifier.Set(CCountryIntel.PeaceIntel, new CFixedPoint(100));     // +0.10 (at peace)
		(double boostedFactor, bool boostedNone) = enhancedWiki.Access(enhanced, "GER").LiveSpyFactor("SOV");
		Assert.False(boostedNone);
		Assert.Equal(0.75, boostedFactor, precision: 3);
		int boostedLag = CWikiAccess.LagDays(boostedFactor, boostedNone);
		Assert.True(boostedLag < baseLag);

		// Without EFix.MinisterIntel, those modifiers have no effect.
		enhanced.Rules.CopyFrom(new CRules(new[] { EFix.MinisterIntel }));
		Assert.Equal(0.5, enhancedWiki.Access(enhanced, "GER").LiveSpyFactor("SOV").Factor, precision: 3);
	}

	// ---- 2. Allied access --------------------------------------------------------------------------------------------

	[Fact]
	public void Allied_access_covers_self_faction_alliance_overlord_and_puppet_but_not_neutral_or_enemy()
	{
		var overlordTag = new CCountryTag("OVL");
		(CGameState state, CWiki wiki) = CreateWorld(extraCountries: new[]
		{
			new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Faction = "axis" },
			new CCountry { Tag = Hun, Name = "Hungary", DefinitionFile = "" },
			new CCountry { Tag = Slo, Name = "Slovakia", DefinitionFile = "", Overlord = Ger },
			new CCountry { Tag = Swe, Name = "Sweden", DefinitionFile = "" },
			new CCountry { Tag = overlordTag, Name = "Overlord", DefinitionFile = "" },
		});
		state.Alliances.Add(new CAlliance(Ger, Hun));
		var war = new CWar("Eastern Front");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Sov);
		state.Wars.Add(war);

		int today = state.Date.DayNumber;
		CWikiAccess access = wiki.Access(state, "GER");

		// Self, same faction, bilateral ally, puppet all share intel and have full live access.
		foreach (string alliedTag in new[] { "GER", "ITA", "HUN", "SLO" })
		{
			Assert.True(CProvinceIntel.SharesIntel(state, state.Country(Ger)!, state.Country(new CCountryTag(alliedTag))!));
			Assert.True(access.IsAllied(alliedTag));
			Assert.True(access.HasFullCountryAccess(alliedTag));
			Assert.Equal(today, access.KnownUpToDay(alliedTag));
		}

		// Overlord of player also shares intel and has full live access.
		state.Country(Ger)!.Overlord = overlordTag;
		CWikiAccess puppetAccess = wiki.Access(state, "GER");
		Assert.True(CProvinceIntel.SharesIntel(state, state.Country(Ger)!, state.Country(overlordTag)!));
		Assert.True(puppetAccess.IsAllied("OVL"));
		Assert.True(puppetAccess.HasFullCountryAccess("OVL"));
		Assert.Equal(today, puppetAccess.KnownUpToDay("OVL"));

		// Neutral and enemy countries do NOT get allied access.
		foreach (string foreignTag in new[] { "SWE", "SOV" })
		{
			Assert.False(CProvinceIntel.SharesIntel(state, state.Country(Ger)!, state.Country(new CCountryTag(foreignTag))!));
			Assert.False(puppetAccess.IsAllied(foreignTag));
			Assert.False(puppetAccess.HasFullCountryAccess(foreignTag));
		}
	}

	// ---- 3. debug fow & debug spy integration ------------------------------------------------------------------------

	[Fact]
	public void Debug_fow_reveals_province_buildings_and_unit_spotting_and_debug_spy_lifts_country_lag()
	{
		(CGameState state, CWiki wiki) = CreateWorld(rule: EWikiIntelRule.Discovery);
		CUnit sovDiv = AddDivision(state, Sov, 201, "1st Rifle Division", provinceId: 2);
		RecordUnitMonth(state, Sov, sovDiv.Id, state.TotalHours, 30_000);

		// With FogOfWar = true and ProvinceIntel(2) == 0 (< 6), Moscow hides live buildings.
		CWikiAccess fowAccess = wiki.Access(state, "GER");
		Assert.True(fowAccess.ProvinceIntel(2) < 6);
		Assert.False(fowAccess.CanSeeProvinceBuildings(2));
		Assert.Equal(0, fowAccess.UnitSpotLevel(sovDiv));

		CWikiPage moscowFog = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "2"), "GER")!;
		Assert.Contains(moscowFog.Infobox, r => r.Label == "Buildings" && Says(r.Value!) == "Unknown (fog of war)");
		Assert.DoesNotContain(moscowFog.Infobox, r => r.Label is "Industrial Capacity" or "Land Fort" or "Radar Station");

		// Also check under FogOfWar rule specifically.
		state.GamePlay.WikiIntel = EWikiIntelRule.FogOfWar;
		CWikiPage moscowFowRule = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "2"), "GER")!;
		Assert.Contains(moscowFowRule.Infobox, r => r.Label == "Buildings" && Says(r.Value!) == "Unknown (fog of war)");
		state.GamePlay.WikiIntel = EWikiIntelRule.Discovery;

		// Setting state.FogOfWar = false (debug fow) immediately reveals live buildings and UnitSpotLevel == 9.
		state.FogOfWar = false;
		CWikiAccess noFowAccess = wiki.Access(state, "GER");
		Assert.True(noFowAccess.CanSeeProvinceBuildings(2));
		Assert.Equal(CProvinceIntel.Most, noFowAccess.UnitSpotLevel(sovDiv));

		CWikiPage moscowClear = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "2"), "GER")!;
		Assert.DoesNotContain(moscowClear.Infobox, r => r.Label == "Buildings");
		Assert.Contains(moscowClear.Infobox, r => r.Label == "Industrial Capacity" && Says(r.Value!) == "8");
		Assert.Contains(moscowClear.Infobox, r => r.Label == "Land Fort" && Says(r.Value!) == "4");
		Assert.Contains(moscowClear.Infobox, r => r.Label == "Radar Station" && Says(r.Value!) == "3");

		// Before debug spy: country page shows "?" for Industry and Army (0 spies).
		state.FogOfWar = true;
		CWikiPage sovRestricted = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "SOV"), "GER")!;
		Assert.Equal("?", Says(sovRestricted.Infobox.Single(r => r.Label == "Industry").Value!));
		Assert.Equal("?", Says(sovRestricted.Infobox.Single(r => r.Label == "Army").Value!));

		// Setting state.SpyCheat = true (debug spy) lifts country lag and shows exact live figures.
		state.SpyCheat = true;
		CWikiAccess spyCheatAccess = wiki.Access(state, "GER");
		Assert.True(spyCheatAccess.HasFullCountryAccess("SOV"));
		Assert.Equal(state.Date.DayNumber, spyCheatAccess.KnownUpToDay("SOV"));

		CWikiPage sovCheat = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "SOV"), "GER")!;
		Assert.Equal("210 IC (today)", Says(sovCheat.Infobox.Single(r => r.Label == "Industry").Value!));
		Assert.Equal("3,000 men", Says(sovCheat.Infobox.Single(r => r.Label == "Army").Value!));
	}

	// ---- 4. Observer & End-of-Game bypass ----------------------------------------------------------------------------

	[Fact]
	public void Observer_and_end_of_game_bypass_all_intelligence_restrictions()
	{
		(CGameState state, CWiki wiki) = CreateWorld(rule: EWikiIntelRule.Discovery);
		CUnit sovDiv = AddDivision(state, Sov, 202, "2nd Guard Division", provinceId: 2);

		// Normal player under Discovery is restricted.
		CWikiAccess playerAccess = wiki.Access(state, "GER");
		Assert.False(playerAccess.FullAccess);
		Assert.Equal(EWikiIntelRule.Discovery, playerAccess.Rule);
		Assert.False(playerAccess.CanSeeProvinceBuildings(2));
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Unit, sovDiv.Id.ToString()), "GER"));

		// Observer (player == "") gets FullAccess.
		CWikiAccess observerAccess = wiki.Access(state, "");
		Assert.True(observerAccess.FullAccess);
		Assert.Equal(EWikiIntelRule.Open, observerAccess.Rule);
		Assert.True(observerAccess.CanSeeProvinceBuildings(2));
		Assert.NotNull(wiki.Page(state, new CWikiAddress(EWikiKind.Unit, sovDiv.Id.ToString()), ""));
		CWikiPage sovObserver = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "SOV"), "")!;
		Assert.Equal("210 IC (today)", Says(sovObserver.Infobox.Single(r => r.Label == "Industry").Value!));

		// EndGame = true on CWiki also bypasses all restrictions even for player "GER".
		wiki.EndGame = true;
		CWikiAccess endGameAccess = wiki.Access(state, "GER");
		Assert.True(endGameAccess.FullAccess);
		Assert.Equal(EWikiIntelRule.Open, endGameAccess.Rule);
		Assert.True(endGameAccess.CanSeeProvinceBuildings(2));
		Assert.NotNull(wiki.Page(state, new CWikiAddress(EWikiKind.Unit, sovDiv.Id.ToString()), "GER"));
		CWikiPage sovEndGame = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "SOV"), "GER")!;
		Assert.Equal("210 IC (today)", Says(sovEndGame.Infobox.Single(r => r.Label == "Industry").Value!));
	}

	// ---- 5. Country page dual display --------------------------------------------------------------------------------

	[Fact]
	public void Country_page_dual_display_shows_unknown_then_estimates_and_cuts_history_at_horizon()
	{
		(CGameState state, CWiki wiki) = CreateWorld(startDate: new CDate(1939, 1, 1), rule: EWikiIntelRule.Discovery);
		long start = state.TotalHours;

		// Add public head of state for SOV.
		var hos = new CMinister(9001, "Joseph Stalin");
		CCountry sov = state.Country(Sov)!;
		sov.Ministers[hos.Id] = hos;
		sov.Government["head_of_state"] = hos;

		// Add a Soviet division and monthly snapshots so Army & Industry are populated.
		CUnit sovDiv = AddDivision(state, Sov, 210, "10th Rifle Division", provinceId: 2);

		// Advance 60 days (1939-03-02): record an early tech at day 5 and a recent tech at day 55.
		RecordTech(state, Sov, start + 5L * 24, "early_secret_tech", 1);
		RecordCountryMonth(state, Sov, start + 5L * 24, 195);
		RecordUnitMonth(state, Sov, sovDiv.Id, start + 5L * 24, 30_000);

		state.SetClock(start + 60L * 24);
		RecordTech(state, Sov, start + 55L * 24, "recent_secret_tech", 1);
		RecordCountryMonth(state, Sov, state.TotalHours, 210);
		RecordUnitMonth(state, Sov, sovDiv.Id, state.TotalHours, 30_000);

		// With 0 spies: KnownUpToDay is 0 (60 days < 365-day floor).
		CWikiAccess noSpyAccess = wiki.Access(state, "GER");
		Assert.Equal(0, noSpyAccess.KnownUpToDay("SOV"));

		CWikiPage noSpyPage = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "SOV"), "GER")!;
		// Intelligence horizon hatnote present.
		Assert.Contains(noSpyPage.Hatnotes, h => Says(h).Contains("No confirmed internal records for Soviet Union", StringComparison.Ordinal));
		// Public fields still visible: Capital, Head of state, Alliance.
		Assert.Equal("Moscow", Says(noSpyPage.Infobox.Single(r => r.Label == "Capital").Value!));
		Assert.Equal("Joseph Stalin", Says(noSpyPage.Infobox.Single(r => r.Label == "Head of state").Value!));
		Assert.Equal("Comintern", Says(noSpyPage.Infobox.Single(r => r.Label == "Alliance").Value!));
		// Industry and Army are "?" with 0 spies.
		Assert.Equal("?", Says(noSpyPage.Infobox.Single(r => r.Label == "Industry").Value!));
		Assert.Equal("?", Says(noSpyPage.Infobox.Single(r => r.Label == "Army").Value!));
		// No Research section because nothing is confirmed yet.
		Assert.DoesNotContain(noSpyPage.Sections, s => s.Heading == "Research");

		// With 10 spies: lag is 14 days -> horizon is day 46 (between day 5 early tech and day 55 recent tech).
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		NextHour(state);
		CWikiAccess spyAccess = wiki.Access(state, "GER");
		int horizon = spyAccess.KnownUpToDay("SOV");
		int earlyDay = new CDate(1939, 1, 1).DayNumber + 5;
		int recentDay = new CDate(1939, 1, 1).DayNumber + 55;
		Assert.True(horizon > earlyDay && horizon < recentDay);

		CWikiPage spyPage = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "SOV"), "GER")!;
		Assert.Contains(spyPage.Hatnotes, h => Says(h).Contains("Confirmed records for Soviet Union are available up to", StringComparison.Ordinal));
		// The industry is the espionage screen's, exact with a spy there; the army, which the screen does not estimate, the
		// last confirmed month's, dated - never a figure made up.
		Assert.Equal("210 IC (today)", Says(spyPage.Infobox.Single(r => r.Label == "Industry").Value!));
		Assert.Equal("3,000 men (6 January 1939)", Says(spyPage.Infobox.Single(r => r.Label == "Army").Value!));

		// Research / confirmed history includes day 5 tech and omits day 55 tech.
		string fullText = string.Join("\n", CWikiPageText.Lines(spyPage, wiki.Words).Select(l => l.Line));
		Assert.Contains("Early Secret Tech", fullText, StringComparison.Ordinal);
		Assert.DoesNotContain("Recent Secret Tech", fullText, StringComparison.Ordinal);
	}

	// ---- 6. OOB, Unit & Ship pages + Search/MainPage anti-leak -------------------------------------------------------

	[Fact]
	public void Unspotted_foreign_units_and_ships_do_not_leak_and_spotting_masks_by_level()
	{
		(CGameState state, CWiki wiki) = CreateWorld(startDate: new CDate(1939, 1, 1), rule: EWikiIntelRule.Discovery);
		long start = state.TotalHours;
		// Advance 10 days so units created now are after KnownUpToHour (0).
		state.SetClock(start + 10L * 24);

		var gerLeader = new CLeader(501) { Country = Ger, Rank = 2, Type = ELeaderType.Land, Name = "Guderian", Skill = 4 };
		var sovLeader = new CLeader(502) { Country = Sov, Rank = 2, Type = ELeaderType.Land, Name = "Zhukov", Skill = 4 };
		AddDivision(state, Ger, 101, "1. Panzer-Division", provinceId: 1, leader: gerLeader);
		CUnit hiddenDiv = AddDivision(state, Sov, 220, "Secret Shock Division", provinceId: 3, leader: sovLeader);
		(CUnit hiddenFleet, CSubUnit hiddenShip) = AddFleetWithShip(state, Sov, 230, 2301, "Secret Baltic Fleet", "Marat", seaProvinceId: 5);

		// Unspotted foreign unit: null on wiki://unit/<id>, omitted from OOB, Search, and MainPage count.
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Unit, hiddenDiv.Id.ToString()), "GER"));
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Ship, hiddenShip.Id.ToString()), "GER"));

		CWikiPage oobHidden = wiki.Page(state, new CWikiAddress(EWikiKind.Oob, "SOV"), "GER")!;
		Assert.Contains("Intelligence is currently insufficient", Says(oobHidden.Lead), StringComparison.Ordinal);

		Assert.DoesNotContain(wiki.Search(state, "Secret Shock", player: "GER"), r => r.Address == new CWikiAddress(EWikiKind.Unit, hiddenDiv.Id.ToString()));
		Assert.DoesNotContain(wiki.Search(state, "Marat", player: "GER"), r => r.Address == new CWikiAddress(EWikiKind.Ship, hiddenShip.Id.ToString()));

		// Main page counts only the 1 known German unit, not the 2 hidden Soviet units.
		CWikiPage main = wiki.Page(state, CWikiAddress.Main, "GER")!;
		Assert.Contains("one unit", Says(main.Lead), StringComparison.Ordinal);

		// Spotting level 2 via CIntelGrant -> Unidentified contact (no kind, no name, strength "?").
		CIntelGrants.Grant(hiddenDiv, Ger, days: 30, level: 2);
		NextHour(state);
		CWikiPage level2 = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, hiddenDiv.Id.ToString()), "GER")!;
		Assert.Equal("Unidentified contact", level2.Title);
		Assert.DoesNotContain(level2.Infobox, r => r.Label == "Type");
		Assert.Equal("?", Says(level2.Infobox.Single(r => r.Label == "Strength").Value!));
		Assert.Equal("Minsk", Says(level2.Infobox.Single(r => r.Label == "Location").Value!));

		// Spotting level 3-4 -> Kind shown ("Unidentified division"), name still hidden, strength "?".
		CIntelGrants.Grant(hiddenDiv, Ger, days: 30, level: 4);
		NextHour(state);
		CWikiPage level4 = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, hiddenDiv.Id.ToString()), "GER")!;
		Assert.Equal("Unidentified division", level4.Title);
		Assert.Equal("Division", Says(level4.Infobox.Single(r => r.Label == "Type").Value!));
		Assert.Equal("?", Says(level4.Infobox.Single(r => r.Label == "Strength").Value!));

		// Spotting level 5-6 -> Name shown on unit page and OOB, strength still "?" on OOB, commander hidden.
		CIntelGrants.Grant(hiddenDiv, Ger, days: 30, level: 6);
		NextHour(state);
		CWikiPage level6 = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, hiddenDiv.Id.ToString()), "GER")!;
		Assert.Equal("Secret Shock Division", level6.Title);
		Assert.DoesNotContain(level6.Infobox, r => r.Label == "Commanders");
		CWikiPage oobLevel6 = wiki.Page(state, new CWikiAddress(EWikiKind.Oob, "SOV"), "GER")!;
		string oob6Text = string.Join("\n", CWikiPageText.Lines(oobLevel6, wiki.Words).Select(l => l.Line));
		Assert.Contains("Secret Shock Division", oob6Text, StringComparison.Ordinal);
		Assert.Contains("?", oob6Text, StringComparison.Ordinal);

		// Spotting level 7-9 -> Full live details (name, commander, brigades).
		CIntelGrants.Grant(hiddenDiv, Ger, days: 30, level: 8);
		NextHour(state);
		CWikiPage level8 = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, hiddenDiv.Id.ToString()), "GER")!;
		Assert.Equal("Secret Shock Division", level8.Title);
		Assert.Contains(level8.Infobox, r => r.Label == "Commanders" && Says(r.Value!).Contains("Zhukov", StringComparison.Ordinal));

		// Ship spotting: spotting the fleet at level 5 reveals the ship page.
		CIntelGrants.Grant(hiddenFleet, Ger, days: 30, level: 5);
		NextHour(state);
		Assert.True(wiki.Access(state, "GER").IsShipKnown(hiddenShip.Id));
		Assert.NotNull(wiki.Page(state, new CWikiAddress(EWikiKind.Ship, hiddenShip.Id.ToString()), "GER"));
	}

	[Fact]
	public void Combat_encounter_with_player_or_ally_makes_enemy_unit_known_in_oob_and_unit_page()
	{
		(CGameState state, CWiki wiki) = CreateWorld(startDate: new CDate(1939, 9, 1), rule: EWikiIntelRule.Discovery);
		long start = state.TotalHours;
		state.SetClock(start + 5L * 24);

		CUnit gerDiv = AddDivision(state, Ger, 301, "1. Infanterie-Division", provinceId: 4);
		CUnit polDiv = AddDivision(state, Pol, 302, "8 Dywizja Piechoty", provinceId: 4);

		// Before battle: unspotted Polish division is unknown.
		Assert.False(wiki.Access(state, "GER").IsUnitKnown(polDiv.Id));
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Unit, polDiv.Id.ToString()), "GER"));

		// Fight a battle at Warsaw between GER and POL.
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);

		var battle = new CCombat(4, ECombatKind.Land);
		battle.Attacker.Add(gerDiv);
		battle.Defender.Add(polDiv);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, gerDiv.SubUnits[0], 1_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, polDiv.SubUnits[0], 2_000, ELossCause.Combat, battle);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		state.Combats.Remove(battle);

		// After battle: WasUnitFought == true, visible on Unit page and OOB even without province intel.
		CWikiAccess access = wiki.Access(state, "GER");
		Assert.True(access.WasUnitFought(polDiv.Id));
		Assert.True(access.IsUnitKnown(polDiv.Id));

		CWikiPage unitPage = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, polDiv.Id.ToString()), "GER")!;
		Assert.Equal("8 Dywizja Piechoty", unitPage.Title);

		CWikiPage oobPage = wiki.Page(state, new CWikiAddress(EWikiKind.Oob, "POL"), "GER")!;
		string oobText = string.Join("\n", CWikiPageText.Lines(oobPage, wiki.Words).Select(l => l.Line));
		Assert.Contains("8 Dywizja Piechoty", oobText, StringComparison.Ordinal);
	}

	// ---- 7. @AsOfDay, Compare, Paper, and Note template clamping -----------------------------------------------------

	[Fact]
	public void AsOfDay_compare_paper_and_note_templates_cannot_peek_past_horizon_or_leak_hidden_units()
	{
		(CGameState state, CWiki wiki) = CreateWorld(startDate: new CDate(1939, 1, 1), rule: EWikiIntelRule.Discovery);
		long start = state.TotalHours;
		int startDay = state.Date.DayNumber;

		RecordCountryMonth(state, Sov, start + 5L * 24, 190);
		RecordTech(state, Sov, start + 5L * 24, "horizon_tech", 1);

		// Advance 60 days and put 10 spies on SOV -> lag 14 days -> horizon = startDay + 46.
		state.SetClock(start + 60L * 24);
		SetSpies(state, Ger, Sov, wholeSpies: 10);
		RecordCountryMonth(state, Sov, start + 55L * 24, 240);
		RecordTech(state, Sov, start + 55L * 24, "post_horizon_tech", 1);

		CUnit hiddenUnit = AddDivision(state, Sov, 401, "Hidden NKVD Division", provinceId: 2);

		CWikiAccess access = wiki.Access(state, "GER");
		int horizon = access.KnownUpToDay("SOV");
		int pastDay = startDay + 10;
		int futurePastHorizon = horizon + 7;
		Assert.True(pastDay < horizon && futurePastHorizon < state.Date.DayNumber);

		// 1) @AsOfDay past horizon is clamped to KnownUpToDay("SOV").
		CWikiPage clamped = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "SOV") with { AsOfDay = futurePastHorizon }, "GER")!;
		Assert.Equal(horizon, clamped.Address.AsOfDay);
		string clampedText = string.Join("\n", CWikiPageText.Lines(clamped, wiki.Words).Select(l => l.Line));
		Assert.Contains("Horizon Tech", clampedText, StringComparison.Ordinal);
		Assert.DoesNotContain("Post-Horizon Tech", clampedText, StringComparison.Ordinal);

		// 2) wiki://compare/<old>/<future>/country/SOV where future > horizon is blocked (null); within horizon succeeds.
		Assert.Null(wiki.Page(state, CWikiComparePage.Address(pastDay, futurePastHorizon, new CWikiAddress(EWikiKind.Country, "SOV")), "GER"));
		Assert.NotNull(wiki.Page(state, CWikiComparePage.Address(pastDay, horizon, new CWikiAddress(EWikiKind.Country, "SOV")), "GER"));

		// 3) Foreign newspaper past horizon returns unobtained stub instead of leaking news.
		CWikiPaperIssue futureIssue = new("SOV", CWikiPaperIssue.Covering(futurePastHorizon));
		CWikiPage stubPaper = wiki.Page(state, futureIssue.Address, "GER")!;
		Assert.Contains("has not yet been obtained by intelligence", Says(stubPaper.Lead), StringComparison.Ordinal);
		Assert.Empty(stubPaper.Sections);

		// 4) Player note using {{...}} template pulling a hidden foreign unit respects CWikiAccess (broken/red, no leak).
		string noteText = $"Intel check: {{{{infobox unit|{hiddenUnit.Id}}}}}\n{{{{card|wiki://unit/{hiddenUnit.Id}}}}}";
		CWikiAddress noteAddr = CWikiNotes.Article("IntelNote");
		state.Notes.Write(CWikiNotes.Key(noteAddr), "IntelNote", noteText, article: true, state.Date.DayNumber);
		CWikiPage notePage = wiki.Page(state, noteAddr, "GER")!;
		Assert.False(notePage.HasInfobox);
		var broken = notePage.Lead.Concat(notePage.Sections.SelectMany(s => s.Blocks).SelectMany(b => b.Paragraph ?? new List<CWikiRun>()))
			.Where(r => r.Broken is not null).ToList();
		Assert.Equal(2, broken.Count);
		string noteRendered = string.Join("\n", CWikiPageText.Lines(notePage, wiki.Words).Select(l => l.Line));
		Assert.DoesNotContain("Hidden NKVD Division", noteRendered, StringComparison.Ordinal);
	}

	// ---- 8. Monotonic intel_month horizon, declassification & wiki://discoveries -------------------------------------

	[Fact]
	public void Monotonic_intel_month_horizon_does_not_regress_when_spies_drop_to_zero()
	{
		(CGameState state, CWiki wiki) = CreateWorld(startDate: new CDate(1939, 1, 1), rule: EWikiIntelRule.Discovery);
		long start = state.TotalHours;
		int startDay = state.Date.DayNumber;

		// At day 60, GER had 10 spies in SOV (factor 1000 -> lag 14 -> horizon = startDay + 46).
		long monthHour = start + 60L * 24;
		RecordIntelMonth(state, Ger, Sov, monthHour, spiesRaw: 10_000, factorRaw: 1000, allied: false);

		// At day 75, GER loses all spies in SOV (0 spies -> live lag 365).
		state.SetClock(start + 75L * 24);
		SetSpies(state, Ger, Sov, wholeSpies: 0);

		CWikiAccess access = wiki.Access(state, "GER");
		Assert.True(access.LiveSpyFactor("SOV").HasNone);
		// Horizon must stay at startDay + 46 (does NOT regress to 0).
		Assert.Equal(startDay + 46, access.KnownUpToDay("SOV"));
	}

	[Fact]
	public void War_end_and_annexation_declassify_records_and_discoveries_surfaces_all_three_categories()
	{
		(CGameState state, CWiki wiki) = CreateWorld(startDate: new CDate(1939, 1, 1), rule: EWikiIntelRule.Discovery);
		long start = state.TotalHours;
		int startDay = state.Date.DayNumber;

		// Set up an earlier baseline for SOV dossier (at day 50, 10 spies -> horizon day 36, well before sinceDay = day 56).
		RecordCountryMonth(state, Sov, start + 10L * 24, 190);
		RecordIntelMonth(state, Ger, Sov, start + 50L * 24, spiesRaw: 10_000, factorRaw: 1000, allied: false);
		// Record a SOV tech at day 52 (uncovered when today advances to day 70 with 10 spies -> horizon day 56).
		RecordTech(state, Sov, start + 52L * 24, "t34_armor", 1);

		// Set up a war between SOV and POL (GER is not a participant) with a battle, then end the war and annex POL.
		state.SetClock(start + 66L * 24);
		var war = new CWar("Border War");
		war.Attackers.Add(Sov);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);

		CUnit sovDiv = AddDivision(state, Sov, 501, "1st Mechanized Corps", provinceId: 4);
		CUnit polDiv = AddDivision(state, Pol, 502, "1st Infantry Division", provinceId: 4);
		var combat = new CCombat(4, ECombatKind.Land);
		combat.Attacker.Add(sovDiv);
		combat.Defender.Add(polDiv);
		state.Combats.Add(combat);
		CStrengthTrace.Lost(state, sovDiv.SubUnits[0], 500, ELossCause.Combat, combat);
		CStrengthTrace.Lost(state, polDiv.SubUnits[0], 1_000, ELossCause.Combat, combat);
		combat.IsConcluded = true;
		state.Playthrough.BattleEnded(state, combat);
		state.Combats.Remove(combat);

		CPlaythroughTable battleStarted = state.Playthrough.TableNamed("battle_started")!;
		int battleId = battleStarted[0, battleStarted.ColumnOf("battle")];

		// Before war ends and annexation: battle is hidden (GER not participant, not major, no intel), POL not declassified.
		CWikiAccess beforeAccess = wiki.Access(state, "GER");
		Assert.Equal(EWikiBattleAccess.Hidden, beforeAccess.BattleAccess(battleId));
		Assert.False(beforeAccess.IsDeclassifiedCountry("POL"));

		// End the war and annex POL at day 68.
		state.SetClock(start + 68L * 24);
		war.Defenders.Clear();
		state.Playthrough.RunHour(state, state.Date);
		state.Province(4).Owner = Sov;
		state.Province(4).Controller = Sov;
		state.Playthrough.Annexed(state, state.Country(Pol)!, state.Country(Sov)!);

		// Advance to day 70, keep 10 spies in SOV so dossier horizon advances from day 46 (at day 56, 14 days ago) to day 56.
		state.SetClock(start + 70L * 24);
		SetSpies(state, Ger, Sov, wholeSpies: 10);

		// Spot sovDiv via CIntelGrant with Days = 30 (age = 32 - 30 = 2 days old).
		CIntelGrants.Grant(sovDiv, Ger, days: 30, level: 6);

		// Verify declassification.
		CWikiAccess afterAccess = wiki.Access(state, "GER");
		Assert.True(afterAccess.IsWarEnded(1));
		Assert.Equal(EWikiBattleAccess.Full, afterAccess.BattleAccess(battleId));
		Assert.True(afterAccess.IsDeclassifiedCountry("POL"));
		Assert.True(afterAccess.HasFullCountryAccess("POL"));
		Assert.Equal(startDay + 56, afterAccess.KnownUpToDay("SOV"));

		// Verify wiki://discoveries surfaces all three categories.
		CWikiPage discoveries = wiki.Page(state, CWikiAddress.Discoveries, "GER")!;
		Assert.Equal("Recent intelligence", discoveries.Title);

		// 1) Updated country dossier for SOV with a valid wiki://compare/... diff link.
		CWikiSection dossiers = Section(discoveries, "Updated country dossiers");
		CWikiTable dossierTable = dossiers.Blocks.Single().Table!;
		var sovRow = dossierTable.Rows.Single(r => Says(r.Cells[0]) == "Soviet Union");
		CWikiAddress? compareLink = sovRow.Cells[3].Single().Link;
		Assert.NotNull(compareLink);
		Assert.Equal(EWikiKind.Compare, compareLink!.Value.Kind);
		Assert.NotNull(wiki.Page(state, compareLink.Value, "GER"));

		// 2) Newly spotted unit via CIntelGrant (Days = 30).
		CWikiSection spottedUnits = Section(discoveries, "Newly spotted & identified units");
		CWikiTable unitTable = spottedUnits.Blocks.Single().Table!;
		Assert.Contains(unitTable.Rows, r => Says(r.Cells[0]) == "1st Mechanized Corps" && Says(r.Cells[3]) == "Military espionage");

		// 3) Recently ended war & captured archive.
		CWikiSection archives = Section(discoveries, "Declassified wars & captured archives");
		CWikiTable archiveTable = archives.Blocks.Single().Table!;
		Assert.Contains(archiveTable.Rows, r => Says(r.Cells[1]) == "Border War");
		Assert.Contains(archiveTable.Rows, r => Says(r.Cells[1]) == "Poland");

		// Verify Main Page "Recent intelligence" box surfaces highlights and link to wiki://discoveries.
		CWikiPage main = wiki.Page(state, CWikiAddress.Main, "GER")!;
		CWikiSection recentBox = Section(main, "Recent intelligence");
		List<string> boxItems = recentBox.Blocks[0].List!.Items.Select(Says).ToList();
		Assert.Contains(boxItems, item => item.Contains("Soviet Union", StringComparison.Ordinal) && item.Contains("Compare", StringComparison.Ordinal));
		Assert.Contains(boxItems, item => item.Contains("1st Mechanized Corps", StringComparison.Ordinal));
		Assert.Contains(boxItems, item => item.Contains("Border War", StringComparison.Ordinal) || item.Contains("Poland", StringComparison.Ordinal));
		Assert.Equal(CWikiAddress.Discoveries, recentBox.Blocks[1].Paragraph!.Single().Link);
	}

	// ---- 9. The rule's key of the save, and intel_month through a save ---------------------------------------------

	/// <summary>A save read into a fresh game as the loader reads its top: every block in its order.</summary>
	private static CGameState LoadTop(string save, CGameState saved, EWikiIntelRule freshRule = EWikiIntelRule.Open)
	{
		(CGameState loaded, _) = CreateWorld(rule: freshRule);
		loaded.SetClock(saved.TotalHours);
		loaded.Playthrough.Clear();
		var report = new CSaveReport();
		foreach (ClausewitzNode node in ClausewitzParser.Parse(save).Children)
		{
			CSaveTop.Read(loaded, node, report);
		}
		return loaded;
	}

	[Fact]
	public void The_rule_is_a_key_of_the_save_top_and_a_save_without_it_loads_open()
	{
		foreach (EWikiIntelRule rule in new[] { EWikiIntelRule.Open, EWikiIntelRule.FogOfWar, EWikiIntelRule.Discovery })
		{
			(CGameState source, _) = CreateWorld(rule: rule);
			string save = CSaveWriter.Write(source);
			ClausewitzNode top = ClausewitzParser.Parse(save);
			ClausewitzNode? key = top.Children.SingleOrDefault(n => n.Key == CSaveTop.WikiIntelKey);
			Assert.Equal(rule switch { EWikiIntelRule.FogOfWar => "fow", EWikiIntelRule.Discovery => "discovery", _ => null }, key?.Value);
			// No longer inside the statistics record.
			Assert.DoesNotContain(top.Get(CSaveStatistics.Key)!.Children, n => n.Key == "wiki_intel");

			Assert.Equal(rule, LoadTop(save, source).GamePlay.WikiIntel);
		}

		// A save without the key - an older one's - read into a game is open, as a new game's settings are.
		(CGameState old, _) = CreateWorld(rule: EWikiIntelRule.Open);
		string oldSave = CSaveWriter.Write(old);
		Assert.DoesNotContain(CSaveTop.WikiIntelKey, oldSave, StringComparison.Ordinal);
		Assert.Equal(EWikiIntelRule.Open, new CGamePlaySettings().WikiIntel);
		Assert.Equal(EWikiIntelRule.Open, LoadTop(oldSave, old).GamePlay.WikiIntel);

		// The word the rule was written as for a day inside the statistics record is passed over: open.
		string dayOld = oldSave.Replace("collect=yes", "collect=yes\r\n\twiki_intel=discovery", StringComparison.Ordinal);
		Assert.Contains("wiki_intel=discovery", dayOld, StringComparison.Ordinal);
		Assert.Equal(EWikiIntelRule.Open, LoadTop(dayOld, old).GamePlay.WikiIntel);

		// A word that is no rule is reported and read as open.
		(CGameState state, _) = CreateWorld(rule: EWikiIntelRule.Discovery);
		var report = new CSaveReport();
		Assert.True(CSaveTop.Read(state, ClausewitzParser.Parse(CSaveTop.WikiIntelKey + "=everything").Children.Single(), report));
		Assert.Equal(EWikiIntelRule.Open, state.GamePlay.WikiIntel);
		Assert.NotEmpty(report.UnreadKeys);
	}

	[Fact]
	public void Intel_month_writes_only_rows_the_wiki_can_read_and_survives_a_save_row_for_row()
	{
		(CGameState state, CWiki _) = CreateWorld(startDate: new CDate(1939, 1, 31), rule: EWikiIntelRule.Discovery);
		// Three spies in the Soviet Union against no counter-intelligence: a factor of 0.3, a row. One in Poland against a
		// counter-intelligence of 0.1: a factor of nought, the full year's lag every reader has anyway - no row.
		SetSpies(state, Ger, Sov, wholeSpies: 3);
		SetSpies(state, Ger, Pol, wholeSpies: 1);
		SetCounterIntel(state, Pol, 0.1);
		state.SetClock(state.TotalHours + 23);
		CDate before = state.Date;
		state.AdvanceOneHour();
		Assert.Equal(2, state.Date.Month);
		state.Playthrough.RunHour(state, before);

		CPlaythroughTable table = state.Playthrough.TableNamed("intel_month")!;
		string Row(CPlaythroughTable t, int row) => string.Join(" ", new[] { t.Hours[row].ToString() }
			.Concat(Enumerable.Range(0, t.Columns.Length).Select(column => column == t.ColumnOf("country") || column == t.ColumnOf("target")
				? state.Playthrough.Texts.Text(t[row, column]) : t[row, column].ToString())));
		var rows = Enumerable.Range(0, table.Count).Select(row => Row(table, row)).ToList();
		Assert.Single(rows);
		Assert.Equal($"{state.TotalHours} GER SOV 3000 300 0", rows[0]);

		// Saved and loaded, the table is the same row for row.
		CGameState loaded = LoadTop(CSaveWriter.Write(state), state);
		CPlaythroughTable read = loaded.Playthrough.TableNamed("intel_month")!;
		Assert.Equal(rows, Enumerable.Range(0, read.Count).Select(row => string.Join(" ", new[] { read.Hours[row].ToString() }
			.Concat(Enumerable.Range(0, read.Columns.Length).Select(column => column == read.ColumnOf("country") || column == read.ColumnOf("target")
				? loaded.Playthrough.Texts.Text(read[row, column]) : read[row, column].ToString())))).ToList());
	}

	// ---- 10. Figures: the espionage screen's, or none ---------------------------------------------------------------

	/// <summary>
	/// A war of Germany's on the Soviet Union and a battle of it at Minsk, settled, that cost each side men: Germany a
	/// participant, the Soviet Union's records not held - no spy, nothing confirmed.
	/// </summary>
	private static (CGameState State, CWiki Wiki, int Battle) ForeignBattle()
	{
		(CGameState state, CWiki wiki) = CreateWorld(startDate: new CDate(1939, 9, 1), rule: EWikiIntelRule.Discovery);
		state.SetClock(state.TotalHours + 5L * 24);
		CUnit gerDiv = AddDivision(state, Ger, 601, "1. Infanterie-Division", provinceId: 1);
		CUnit sovDiv = AddDivision(state, Sov, 602, "1st Rifle Division", provinceId: 2);
		var war = new CWar("Barbarossa");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Sov);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		var battle = new CCombat(3, ECombatKind.Land);
		battle.Attacker.Add(gerDiv);
		battle.Defender.Add(sovDiv);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, gerDiv.SubUnits[0], 1_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, sovDiv.SubUnits[0], 2_000, ELossCause.Combat, battle);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		state.Combats.Remove(battle);
		// An hour played on, the record seeing the battle end; ten days on, its lull past: the battle is over.
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
		state.SetClock(state.TotalHours + 10L * 24);
		CPlaythroughTable started = state.Playthrough.TableNamed("battle_started")!;
		return (state, wiki, started[0, started.ColumnOf("battle")]);
	}

	[Fact]
	public void A_foreign_camps_figures_the_espionage_screen_does_not_estimate_are_left_out_and_stay_so_month_to_month()
	{
		(CGameState state, CWiki wiki, int battle) = ForeignBattle();
		CWikiAccess access = wiki.Access(state, "GER");
		Assert.Equal(EWikiBattleAccess.ParticipantLive, access.BattleAccess(battle));

		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, battle.ToString()), "GER")!;
		int losses = page.Infobox.FindIndex(r => r.Band && r.Label is "Casualties" or "Casualties and losses");
		CWikiInfoRow cells = page.Infobox[losses + 1];
		// Germany's own losses exact; the Soviet camp's not known, and no figure stands in for them.
		Assert.Equal("100 men", Says(cells.Left!));
		Assert.Equal("men not known", Says(cells.Right!));
		CWikiInfoRow strength = page.Infobox[page.Infobox.FindIndex(r => r.Band && r.Label == "Strength") + 1];
		Assert.Equal("?", Says(strength.Right!));
		string text = string.Join("\n", CWikiPageText.Lines(page, wiki.Words).Select(l => l.Line));
		Assert.DoesNotContain("~", text, StringComparison.Ordinal);
		Assert.DoesNotContain("(est.)", text, StringComparison.Ordinal);
		// The list of battles gives its cost as not known: Germany's losses alone are not the battle's.
		Assert.Equal((-1L, "?"), CWikiBattlesPage.DisplayedCost(access.Record, battle, access.Record.LandMenLost(battle), access));

		// A month on, nothing new known: the settled battle's page says the same - no figure rolled again.
		state.SetClock(state.TotalHours + 35L * 24);
		CWikiPage later = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, battle.ToString()), "GER")!;
		Assert.Equal(text, string.Join("\n", CWikiPageText.Lines(later, wiki.Words).Select(l => l.Line)));
	}

	[Fact]
	public void A_war_counts_only_a_side_whose_every_countrys_records_are_held_and_never_a_part_as_the_whole()
	{
		(CGameState state, CWiki wiki, _) = ForeignBattle();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"), "GER")!;
		int band = page.Infobox.FindIndex(r => r.Band && r.Label is "Casualties" or "Casualties and losses" or "Losses");
		Assert.True(band >= 0);
		Assert.Equal("100 men", Says(page.Infobox[band + 1].Left!));
		Assert.Equal("?", Says(page.Infobox[band + 1].Right!));
		CWikiSection casualties = Section(page, "Casualties");
		CWikiBlock block = casualties.Blocks.Single(b => b.Table is not null);
		var rows = block.Table!.Rows.Select(r => Says(r.Cells[0])).ToList();
		Assert.DoesNotContain(rows, r => r.Contains("Soviet", StringComparison.Ordinal));
		Assert.DoesNotContain("Both sides", rows);
		Assert.Contains("not known", block.Hint, StringComparison.Ordinal);

		// With the Soviet records held - the console's debug spy - both sides are counted, and the Soviet loss is whole.
		state.SpyCheat = true;
		CWikiPage open = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"), "GER")!;
		int openBand = open.Infobox.FindIndex(r => r.Band && r.Label is "Casualties" or "Casualties and losses" or "Losses");
		Assert.Equal("200 men", Says(open.Infobox[openBand + 1].Right!));
	}

	[Fact]
	public void A_countrys_industry_is_the_espionage_screens_exact_figure_with_a_spy_and_not_known_without()
	{
		(CGameState state, CWiki wiki) = CreateWorld(rule: EWikiIntelRule.Discovery);
		CWikiAccess none = wiki.Access(state, "GER");
		Assert.Null(none.SpiedIc("SOV"));
		Assert.Equal(180, none.SpiedIc("GER"));

		SetSpies(state, Ger, Sov, wholeSpies: 1);
		// A counter-intelligence that leaves the factor nought does not hide the screen's IC: one whole spy shows it.
		SetCounterIntel(state, Sov, 0.5);
		NextHour(state);
		CWikiAccess spied = wiki.Access(state, "GER");
		Assert.Equal(210, spied.SpiedIc("SOV"));
		// The figure the espionage screen's box writes last, after its two coloured ones.
		Assert.Equal("210", OpenHOI3.Interface.Screens.CEspionageEstimates.Ic(state, state.Country(Sov)!).Split('/')[^1]);
		CWikiPage country = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "SOV"), "GER")!;
		Assert.Equal("210 IC (today)", Says(country.Infobox.Single(r => r.Label == "Industry").Value!));
	}

	// ---- 11. One view shared, and its key ---------------------------------------------------------------------------

	[Fact]
	public void One_view_is_shared_by_pages_searches_and_random_articles_until_the_hour_or_the_rule_moves()
	{
		(CGameState state, CWiki wiki) = CreateWorld(rule: EWikiIntelRule.Discovery);
		AddDivision(state, Sov, 701, "Hidden Guards Division", provinceId: 3);
		CWikiAccess first = wiki.Access(state, "GER");
		wiki.Page(state, CWikiAddress.Main, "GER");
		wiki.Search(state, "Hidden", player: "GER");
		wiki.Search(state, "Hidden Gu", player: "GER");
		wiki.RandomArticle(state, new Random(1), "GER");
		Assert.Same(first, wiki.Access(state, "GER"));

		// Another country, the end of the game, a console flag, the rule, the next hour: each a view of its own.
		Assert.NotSame(first, wiki.Access(state, "SOV"));
		CWikiAccess again = wiki.Access(state, "GER");
		Assert.NotSame(first, wiki.Access(state, "GER", endGame: true));
		state.FogOfWar = false;
		Assert.NotSame(again, wiki.Access(state, "GER"));
		state.FogOfWar = true;
		state.GamePlay.WikiIntel = EWikiIntelRule.FogOfWar;
		CWikiAccess fow = wiki.Access(state, "GER");
		Assert.Equal(EWikiIntelRule.FogOfWar, fow.Rule);
		NextHour(state);
		Assert.NotSame(fow, wiki.Access(state, "GER"));
	}

	[Fact]
	public void The_key_the_window_keeps_pages_by_reads_nothing_of_the_record_and_never_moves_under_the_open_rule()
	{
		(CGameState state, _) = CreateWorld(rule: EWikiIntelRule.Open);
		CWikiAccessKey open = CWikiAccess.KeyOf(state, "GER", endGame: false);
		state.SetClock(state.TotalHours + 40L * 24);
		state.FogOfWar = false;
		Assert.Equal(open, CWikiAccess.KeyOf(state, "GER", endGame: false));
		Assert.Equal(open, CWikiAccess.KeyOf(state, "", endGame: false));

		state.GamePlay.WikiIntel = EWikiIntelRule.Discovery;
		CWikiAccessKey hidden = CWikiAccess.KeyOf(state, "ger", endGame: false);
		Assert.NotEqual(open, hidden);
		Assert.Equal("GER", hidden.Player);
		// The end of the game lifts the rule: the open key.
		Assert.Equal(open, CWikiAccess.KeyOf(state, "GER", endGame: true));
		state.SetClock(state.TotalHours + 24);
		Assert.NotEqual(hidden, CWikiAccess.KeyOf(state, "GER", endGame: false));
	}
}
