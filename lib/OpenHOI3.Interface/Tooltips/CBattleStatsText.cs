using System;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips.Tables;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// What an enhanced game adds to the end of a land unit's tooltip in a battle's window (after BiceLib's
/// <c>activateCombatUnitStats</c>; <c>docs/mechanics/combatview.md</c>, section 12): the unit's soft attack, hard
/// attack, defensiveness and toughness, each summed over its brigades and beside it what the battle's modifier makes
/// of it - which says what the two percentages above are percentages of; and, once it has dealt or taken any, the
/// damage it has dealt and taken in the battle and in the last hour it did. Two tables, each named in its corner.
/// Every word is the localisation's, by keys of ours.
/// </summary>
public static class CBattleStatsText
{
	/// <summary>Over the column of figures summed over the brigades. The key whose being there turns the block on.</summary>
	public const string BaseKey = "OPENHOI_BATTLE_STATS_BASE";

	/// <summary>Over the column of what the battle's modifier makes of them.</summary>
	public const string EffectiveKey = "OPENHOI_BATTLE_STATS_EFFECTIVE";

	public const string SoftKey = "OPENHOI_BATTLE_STATS_SOFT";
	public const string HardKey = "OPENHOI_BATTLE_STATS_HARD";
	public const string DefensivenessKey = "OPENHOI_BATTLE_STATS_DEFENSIVENESS";
	public const string ToughnessKey = "OPENHOI_BATTLE_STATS_TOUGHNESS";
	public const string DamageHeadKey = "OPENHOI_BATTLE_DAMAGE_HEAD";
	public const string StrengthKey = "OPENHOI_BATTLE_DAMAGE_STRENGTH";
	public const string OrganisationKey = "OPENHOI_BATTLE_DAMAGE_ORGANISATION";
	public const string BattleKey = "OPENHOI_BATTLE_DAMAGE_BATTLE";
	public const string HourKey = "OPENHOI_BATTLE_DAMAGE_HOUR";
	public const string DealtKey = "OPENHOI_BATTLE_DAMAGE_DEALT";
	public const string TakenKey = "OPENHOI_BATTLE_DAMAGE_TAKEN";

	private const string Y = "\u00A7Y";
	private const string W = "\u00A7W";

	/// <summary>
	/// The block, or nothing: for a game that is not enhanced, a unit with no brigades and a localisation without
	/// <see cref="BaseKey"/>. Two tables the tooltip box draws (<see cref="CTooltipTable"/>) with no heading over either -
	/// the figures' corner empty, the damage's named by <see cref="DamageHeadKey"/> (asked for 2026-12-12).
	/// </summary>
	public static string Block(Func<string, string> localise, CGameState state, CUnit unit)
	{
		if (!state.Rules.Enhanced || unit.SubUnits.Count == 0 || localise(BaseKey) == BaseKey)
		{
			return "";
		}
		// The two figures the tooltip's percentages print: a landing's second scale with the battle's own.
		long attack = unit.CombatAttack.Raw * unit.LandingAttack.Raw / CFixedPoint.Scale;
		long defend = unit.CombatDefence.Raw * unit.LandingDefence.Raw / CFixedPoint.Scale;
		// A row a figure: its name, the figure, and what the battle makes of it, the two ending together.
		var figures = new CTooltipTable(ETooltipTableAlign.Left, ETooltipTableAlign.Right, ETooltipTableAlign.Right)
			.Header("", W + localise(BaseKey), W + localise(EffectiveKey));
		Row(figures, localise(SoftKey), CUnitTotals.Sum(unit, CUnitTotals.SoftAttack).Raw, attack);
		Row(figures, localise(HardKey), CUnitTotals.Sum(unit, CUnitTotals.HardAttack).Raw, attack);
		Row(figures, localise(DefensivenessKey), CUnitTotals.Sum(unit, CUnitTotals.Defensiveness).Raw, defend);
		Row(figures, localise(ToughnessKey), CUnitTotals.Sum(unit, CSubUnitStats.Toughness).Raw, defend);
		string text = "\n" + figures.Encode();

		if (unit.BattleDamage is not { IsEmpty: false } damage)
		{
			return text;
		}
		// The battle's and the last hour's, each a group of what was dealt and what was taken.
		int brigades = unit.SubUnits.Count;
		string dealt = W + localise(DealtKey), taken = W + localise(TakenKey);
		var table = new CTooltipTable(ETooltipTableAlign.Left, ETooltipTableAlign.Right, ETooltipTableAlign.Right)
			.Header(W + localise(DamageHeadKey), W + localise(StrengthKey), W + localise(OrganisationKey))
			.Group(W + localise(BattleKey))
			.Row(1, dealt, Figure(damage.StrengthDealt / CBattleDamage.Fine), Figure(damage.OrganisationDealt / CBattleDamage.Fine))
			.Row(1, taken, Figure(damage.StrengthTaken), Figure(damage.OrganisationTaken / brigades))
			.Group(W + localise(HourKey))
			.Row(1, dealt, Figure(damage.HourStrengthDealt / CBattleDamage.Fine), Figure(damage.HourOrganisationDealt / CBattleDamage.Fine))
			.Row(1, taken, Figure(damage.HourStrengthTaken), Figure(damage.HourOrganisationTaken / brigades));
		return text + "\n" + table.Encode();
	}

	/// <summary>
	/// A figure's row: its name, the figure, and what the modifier makes of it - the same figure where the modifier is
	/// one, so that the column is never empty.
	/// </summary>
	private static void Row(CTooltipTable table, string caption, long figure, long modifier)
	{
		table.Row(W + caption, Figure(figure), Figure(figure * modifier / CFixedPoint.Scale));
	}

	private static string Figure(long thousandths) => Y + CNumberText.Format(new CFixedPoint(thousandths), 1) + W;
}
