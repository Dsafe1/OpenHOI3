using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Sim.Rules;

/// <summary>
/// The mod's choices by the names a mod's file and a save know them under - lower case with underscores, matched case
/// and all, as a fix's is (<see cref="CFixes"/>). A name, once given out, is kept: a mod's file and every enhanced save
/// hold it. No choice bears a fix's name, so one word names one rule - and a fix moved among the choices keeps the name it
/// had (<see cref="FormerFixes"/>).
/// </summary>
public static class CChoices
{
	private static readonly (EChoice Choice, string Name)[] Table =
	{
		(EChoice.AiLendsNoUnits, "ai_lends_no_units"),
		(EChoice.LoneBrigadeTakesNoPlace, "lone_brigade_takes_no_place"),
		(EChoice.NoExhaustionToNeutrality, "no_exhaustion_to_neutrality"),
		(EChoice.SubSurprisePerShip, "sub_surprise_per_ship"),
		(EChoice.RadarEfficiency, "radar_efficiency"),
		(EChoice.TraitSurpriseChance, "trait_surprise_chance"),
		(EChoice.PlaceUnresearchedBuilding, "place_unresearched_building"),
		(EChoice.MinisterIntel, "minister_intel"),
		(EChoice.WeightedSongs, "weighted_songs"),
		(EChoice.CtrlUnassignSelected, "ctrl_unassign_selected"),
		(EChoice.SealiftLineNeed, "sealift_line_need"),
		(EChoice.SeaTerrainCombat, "sea_terrain_combat"),
		(EChoice.SeaDefenceCounts, "sea_defence_counts"),
		(EChoice.GarrisonsBySea, "garrisons_by_sea"),
		(EChoice.LandColdFromThreshold, "land_cold_from_threshold"),
		(EChoice.LandHeatByDegrees, "land_heat_by_degrees"),
		(EChoice.AirDefenceCounts, "air_defence_counts"),
		(EChoice.AmphibiousDefence, "amphibious_defence"),
		(EChoice.SouthernSeasons, "southern_seasons"),
		(EChoice.SmoothSeasons, "smooth_seasons"),
		(EChoice.NoRebelIndependence, "no_rebel_independence"),
		(EChoice.AirReserveRebase, "air_reserve_rebase"),
		(EChoice.SimplifiedTerrainSea, "simplified_terrain_sea"),
		(EChoice.StrandedLandBlocks, "stranded_land_blocks"),
		(EChoice.SubsIgnoreScreens, "subs_ignore_screens"),
		(EChoice.StrengthListsAll, "strength_lists_all"),
		(EChoice.OutlinerHierarchy, "outliner_hierarchy"),
		(EChoice.FrontSectors, "front_sectors"),
		(EChoice.BattleSoundStops, "battle_sound_stops"),
		(EChoice.CarriersKeepDistance, "carriers_keep_distance"),
		(EChoice.SpeedPositioning, "speed_positioning"),
		(EChoice.NavalRoles, "naval_roles"),
		(EChoice.DamageSlowsShips, "damage_slows_ships"),
		(EChoice.SightingSetsDistance, "sighting_sets_distance"),
		(EChoice.SubAmbush, "sub_ambush"),
		(EChoice.QuickMissionDates, "quick_mission_dates"),
		(EChoice.PortStrikeSurprise, "port_strike_surprise"),
	};

	/// <summary>
	/// The defines that were these choices until a yes or no became a name in the rules file and a define
	/// was left to hold a figure: the section and name of each, and the choice that took its place. None is read any
	/// more; a game made from files that still give one is told so (<c>CGameStateLoader</c>).
	/// </summary>
	public static IReadOnlyList<(string Section, string Define, EChoice Choice)> RetiredDefines { get; } = new[]
	{
		("military", "OPENHOI_AI_LENDS_UNITS", EChoice.AiLendsNoUnits),
		("military", "OPENHOI_LONE_BRIGADE_TAKES_NO_PLACE", EChoice.LoneBrigadeTakesNoPlace),
		("diplomacy", "OPENHOI_WAR_EXHAUSTION_TO_NEUTRALITY", EChoice.NoExhaustionToNeutrality),
		("military", "OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SHIP", EChoice.SubSurprisePerShip),
		// A define of a day, 2026-12-15, given as 0 where the choice is named.
		("military", "OPENHOI_SUB_ATTACK_SCREENS_RULE", EChoice.SubsIgnoreScreens),
	};

	/// <summary>
	/// The choices that were fixes until the user's word moved them: rules a mod may want or not, where nothing
	/// of the original's is wrong, which an enhanced game had on unless its mod named them under <c>without</c>. A line
	/// of rules written before then is read with each of them played that its game did not go without
	/// (<see cref="CRules.Parse"/>), so a game saved before the move plays on as it did.
	/// </summary>
	public static IReadOnlyList<EChoice> FormerFixes { get; } = new[]
	{
		EChoice.RadarEfficiency, EChoice.TraitSurpriseChance, EChoice.PlaceUnresearchedBuilding, EChoice.MinisterIntel,
		EChoice.WeightedSongs, EChoice.CtrlUnassignSelected, EChoice.SealiftLineNeed, EChoice.SeaTerrainCombat,
		EChoice.SeaDefenceCounts, EChoice.GarrisonsBySea, EChoice.LandColdFromThreshold, EChoice.LandHeatByDegrees,
		EChoice.AirDefenceCounts, EChoice.AmphibiousDefence, EChoice.SouthernSeasons, EChoice.NoRebelIndependence,
		EChoice.AirReserveRebase, EChoice.SimplifiedTerrainSea,
	};

	/// <summary>Every choice, in the order of their names.</summary>
	public static IEnumerable<EChoice> All => Table.OrderBy(entry => entry.Name, StringComparer.Ordinal).Select(entry => entry.Choice);

	/// <summary>A choice's name.</summary>
	public static string Name(EChoice choice)
	{
		foreach ((EChoice candidate, string name) in Table)
		{
			if (candidate == choice)
			{
				return name;
			}
		}
		throw new ArgumentOutOfRangeException(nameof(choice), choice, "a choice with no name");
	}

	/// <summary>The choice of a name, or none where no choice has it.</summary>
	public static EChoice? Named(string name)
	{
		foreach ((EChoice choice, string candidate) in Table)
		{
			if (string.Equals(candidate, name, StringComparison.Ordinal))
			{
				return choice;
			}
		}
		return null;
	}
}
