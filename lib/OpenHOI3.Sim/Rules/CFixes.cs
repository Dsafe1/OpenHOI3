using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Sim.Rules;

/// <summary>
/// The fixes by the names a mod's file, a save and the Lua know them under - lower case with underscores, matched case
/// and all. A name, once given out, is kept: a mod's file and every enhanced save hold it.
/// </summary>
public static class CFixes
{
	private static readonly (EFix Fix, string Name)[] Table =
	{
		(EFix.MinisterTechDecay, "minister_tech_decay"),
		(EFix.SimplifiedTerrainSea, "simplified_terrain_sea"),
		(EFix.OffmapIc, "offmap_ic"),
		(EFix.FreshScreens, "fresh_screens"),
		(EFix.MenuResumes, "menu_resumes"),
		(EFix.TooltipsOnScreen, "tooltips_on_screen"),
		(EFix.ShownFigures, "shown_figures"),
		(EFix.UnitOrdinals, "unit_ordinals"),
		(EFix.AirOrdersForAll, "air_orders_for_all"),
		(EFix.KeyWithoutEquals, "key_without_equals"),
		(EFix.UnitFigureDecimals, "unit_figure_decimals"),
		(EFix.YieldModifiers, "yield_modifiers"),
		(EFix.TechRepairCost, "tech_repair_cost"),
		(EFix.TraitDissentImpact, "trait_dissent_impact"),
		(EFix.RaidTraitHours, "raid_trait_hours"),
		(EFix.TraitFortDefence, "trait_fort_defence"),
		(EFix.RadarEfficiency, "radar_efficiency"),
		(EFix.TraitSurpriseChance, "trait_surprise_chance"),
		(EFix.HistoricalModelChoice, "historical_model_choice"),
		(EFix.QueuedHistoricalModel, "queued_historical_model"),
		(EFix.PlaceUnresearchedBuilding, "place_unresearched_building"),
		(EFix.OobLeaderRanks, "oob_leader_ranks"),
		(EFix.HistoryLeaderRanks, "history_leader_ranks"),
		(EFix.SavedEventCandidates, "saved_event_candidates"),
		(EFix.CtrlUnassignSelected, "ctrl_unassign_selected"),
		(EFix.TooltipScroll, "tooltip_scroll"),
		(EFix.AirRegroupAgrees, "air_regroup_agrees"),
		(EFix.DebtRepaid, "debt_repaid"),
		(EFix.DebtRevokeCost, "debt_revoke_cost"),
		(EFix.LendLeasePartial, "lend_lease_partial"),
		(EFix.TacticAggressiveness, "tactic_aggressiveness"),
		(EFix.FriendlyFireTarget, "friendly_fire_target"),
		(EFix.CombinedArmsCondition, "combined_arms_condition"),
		(EFix.RedeployDelayOnce, "redeploy_delay_once"),
		(EFix.InterdictionTarget, "interdiction_target"),
		(EFix.AirRaidWaits, "air_raid_waits"),
		(EFix.MinisterIntel, "minister_intel"),
		(EFix.WeightedSongs, "weighted_songs"),
		(EFix.OccupationPolicyChecked, "occupation_policy_checked"),
		(EFix.AmphibiousDefence, "amphibious_defence"),
		(EFix.SouthernSeasons, "southern_seasons"),
		(EFix.AirDefenceCounts, "air_defence_counts"),
		(EFix.MapTextByTime, "map_text_by_time"),
		(EFix.TheatreAlignmentDistance, "theatre_alignment_distance"),
		(EFix.AiAirLocalSunset, "ai_air_local_sunset"),
		(EFix.AiTerrainNeighbour, "ai_terrain_neighbour"),
		(EFix.GarrisonRating, "garrison_rating"),
		(EFix.PlanePassengerMarch, "plane_passenger_march"),
		(EFix.AiOddsFreshDefence, "ai_odds_fresh_defence"),
		(EFix.AlliedObjectiveWithdraw, "allied_objective_withdraw"),
		(EFix.TagsSpelledLikeWords, "tags_spelled_like_words"),
		(EFix.BuildingContributions, "building_contributions"),
		(EFix.AirReserveRebase, "air_reserve_rebase"),
		(EFix.MultiRoleIntercepts, "multi_role_intercepts"),
		(EFix.PopupsOnScreen, "popups_on_screen"),
		(EFix.SealiftLineNeed, "sealift_line_need"),
		(EFix.StrandedAtSea, "stranded_at_sea"),
		(EFix.BalanceAnyDistance, "balance_any_distance"),
		(EFix.RebelsAnsweredDaily, "rebels_answered_daily"),
		(EFix.SealiftLiftable, "sealift_liftable"),
		(EFix.NoRebelIndependence, "no_rebel_independence"),
		(EFix.SeaTerrainCombat, "sea_terrain_combat"),
		(EFix.SeaDefenceCounts, "sea_defence_counts"),
		(EFix.HostileThreat, "hostile_threat"),
		(EFix.GarrisonsBySea, "garrisons_by_sea"),
		(EFix.RecallSparesShipped, "recall_spares_shipped"),
		(EFix.LandColdFromThreshold, "land_cold_from_threshold"),
		(EFix.LandHeatByDegrees, "land_heat_by_degrees"),
		(EFix.OobBlockNumbers, "oob_block_numbers"),
		(EFix.AiIndustryCapitalCutOff, "ai_industry_capital_cut_off"),
	};

	/// <summary>Every fix, in the order of their names.</summary>
	public static IEnumerable<EFix> All => Table.OrderBy(entry => entry.Name, StringComparer.Ordinal).Select(entry => entry.Fix);

	/// <summary>A fix's name.</summary>
	/// <summary>
	/// Whether a fix acts only as the files are read, before there is a game - by the folders' rules
	/// (<c>CRulesReader.Has</c>) and not a game's own: a unit figure cut to three decimals and a technology's repair
	/// cost are in the types and technologies a game is made from, and a tag spelled like a word is a scope or not as the
	/// script is read. A running game cannot switch such a fix, and a save's rules do not move it either.
	/// </summary>
	public static bool IsReadWithTheFiles(EFix fix)
	{
		return fix is EFix.UnitFigureDecimals or EFix.TechRepairCost or EFix.TagsSpelledLikeWords;
	}

	public static string Name(EFix fix)
	{
		foreach ((EFix candidate, string name) in Table)
		{
			if (candidate == fix)
			{
				return name;
			}
		}
		throw new ArgumentOutOfRangeException(nameof(fix), fix, "a fix with no name");
	}

	/// <summary>The fix of a name, or none where no fix has it.</summary>
	public static EFix? Named(string name)
	{
		foreach ((EFix fix, string candidate) in Table)
		{
			if (string.Equals(candidate, name, StringComparison.Ordinal))
			{
				return fix;
			}
		}
		return null;
	}
}
