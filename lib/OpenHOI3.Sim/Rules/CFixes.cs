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
		(EFix.HistoricalModelChoice, "historical_model_choice"),
		(EFix.QueuedHistoricalModel, "queued_historical_model"),
		(EFix.QueuePricesCurrent, "queue_prices_current"),
		(EFix.OobLeaderRanks, "oob_leader_ranks"),
		(EFix.HistoryLeaderRanks, "history_leader_ranks"),
		(EFix.SavedEventCandidates, "saved_event_candidates"),
		(EFix.SavedOpenEvents, "saved_open_events"),
		(EFix.SavedProvinceNames, "saved_province_names"),
		(EFix.PlacedTextLetGo, "placed_text_let_go"),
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
		(EFix.OccupationPolicyChecked, "occupation_policy_checked"),
		(EFix.MapTextByTime, "map_text_by_time"),
		(EFix.TheatreAlignmentDistance, "theatre_alignment_distance"),
		(EFix.AiAirLocalSunset, "ai_air_local_sunset"),
		(EFix.AiTerrainNeighbour, "ai_terrain_neighbour"),
		(EFix.GarrisonRating, "garrison_rating"),
		(EFix.PlanePassengerMarch, "plane_passenger_march"),
		(EFix.AiOddsFreshDefence, "ai_odds_fresh_defence"),
		(EFix.AiOddsAsBattle, "ai_odds_as_battle"),
		(EFix.AlliedObjectiveWithdraw, "allied_objective_withdraw"),
		(EFix.TagsSpelledLikeWords, "tags_spelled_like_words"),
		(EFix.BuildingContributions, "building_contributions"),
		(EFix.MultiRoleIntercepts, "multi_role_intercepts"),
		(EFix.PopupsOnScreen, "popups_on_screen"),
		(EFix.StrandedAtSea, "stranded_at_sea"),
		(EFix.BalanceAnyDistance, "balance_any_distance"),
		(EFix.RebelsAnsweredDaily, "rebels_answered_daily"),
		(EFix.SealiftLiftable, "sealift_liftable"),
		(EFix.HostileThreat, "hostile_threat"),
		(EFix.RecallSparesShipped, "recall_spares_shipped"),
		(EFix.OobBlockNumbers, "oob_block_numbers"),
		(EFix.BombersSettle, "bombers_settle"),
		(EFix.BuildingEffectFloor, "building_effect_floor"),
		(EFix.AlliedAccessAttacks, "allied_access_attacks"),
		(EFix.UnbuildableShipsTransfer, "unbuildable_ships_transfer"),
		(EFix.InviteAlertPuppets, "invite_alert_puppets"),
		(EFix.RebelsLeaveStrandedLand, "rebels_leave_stranded_land"),
		(EFix.StuckFronts, "stuck_fronts"),
		(EFix.DateLineFronts, "date_line_fronts"),
		(EFix.SlidersAfterTrade, "sliders_after_trade"),
		(EFix.AirAreaToggle, "air_area_toggle"),
		(EFix.LedgerOnlySunk, "ledger_only_sunk"),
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
