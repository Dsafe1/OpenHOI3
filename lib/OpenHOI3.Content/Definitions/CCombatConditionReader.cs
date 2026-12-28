using System;
using System.Collections.Generic;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;

namespace OpenHOI3.Content.Definitions;

/// <summary>
/// Reads a battle's condition block - a tactic's <c>trigger</c> or a gainable trait's - into
/// a <see cref="CCombatCondition"/>. A key that is not understood is told to
/// <c>unknown</c> - its entry, with its line, and how it is written - and never holds, so
/// that nothing is handed out on the strength of a test nothing made.
///
/// A trigger of an enhanced game's tactic at sea (<paramref name="atSea"/>) takes the same conditions but for those that
/// ask of a land battle's front, reserves and brigades - <see cref="LandOnly"/> - which are told and never hold there.
/// An enhanced game's <c>openhoi_has_carrier</c> and <c>openhoi_has_capital</c> are read in either, and hold only in an
/// enhanced game.
/// </summary>
public static class CCombatConditionReader
{
	/// <summary>The conditions that ask of what a battle at sea does not have: a front, reserves, brigades.</summary>
	public static readonly IReadOnlySet<string> LandOnly = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"frontage_full", "reserves", "has_armour_unit", "has_combined_arms",
	};

	public static CCombatCondition ReadGroup(ClausewitzNode block, ECombatCondition kind, Action<ClausewitzNode, string> unknown,
		bool atSea = false)
	{
		var group = new CCombatCondition(kind);
		foreach (ClausewitzNode entry in block.Children)
		{
			if (entry.Key is null)
			{
				continue;
			}
			string key = entry.Key.ToLowerInvariant();
			if (entry.IsBlock)
			{
				switch (key)
				{
					case "or":
						group.Children.Add(ReadGroup(entry, ECombatCondition.Any, unknown, atSea));
						break;
					case "and":
						group.Children.Add(ReadGroup(entry, ECombatCondition.All, unknown, atSea));
						break;
					case "not":
						group.Children.Add(ReadGroup(entry, ECombatCondition.None, unknown, atSea));
						break;
					case "technology" when atSea:
						group.Children.Add(ReadTechnologies(entry, ECombatCondition.Technology, unknown));
						break;
					case "enemy_technology" when atSea:
						group.Children.Add(ReadTechnologies(entry, ECombatCondition.EnemyTechnology, unknown));
						break;
					default:
						unknown(entry, entry.Key);
						group.Children.Add(new CCombatCondition(ECombatCondition.Never));
						break;
				}
				continue;
			}

			string value = entry.Value ?? "";
			bool wanted = value.Equals("yes", StringComparison.OrdinalIgnoreCase);
			bool isYesNo = wanted || value.Equals("no", StringComparison.OrdinalIgnoreCase);
			bool isNumber = CFixedPoint.TryParse(value, out CFixedPoint amount);
			if (atSea && LandOnly.Contains(key))
			{
				unknown(entry, (value.Length > 0 ? $"{entry.Key} = {value}" : entry.Key) + " (a land battle's)");
				group.Children.Add(new CCombatCondition(ECombatCondition.Never));
				continue;
			}
			switch (key)
			{
				case "is_attacker" when isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.IsAttacker, wanted));
					break;
				case "frontage_full" when isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.FrontageFull, wanted));
					break;
				case "reserves" when isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.Reserves, wanted));
					break;
				case "has_armour_unit" when isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.HasArmourUnit, wanted));
					break;
				case "is_convoy" when isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.IsConvoy, wanted));
					break;
				case "is_night" when atSea && isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.IsNight, wanted));
					break;
				case "has_torpedoes" when atSea && isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.HasTorpedoes, wanted));
					break;
				case "only_submarines" when atSea && isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.OnlySubmarines, wanted));
					break;
				case "enemy_only_submarines" when atSea && isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.EnemyOnlySubmarines, wanted));
					break;
				case "has_ship_type" when atSea && value.Length > 0:
					group.Children.Add(new CCombatCondition(ECombatCondition.HasShipType, name: value));
					break;
				case "openhoi_has_carrier" when isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.HasCarrier, wanted));
					break;
				case "openhoi_has_capital" when isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.HasCapital, wanted));
					break;
				case "is_winner" when isYesNo:
					group.Children.Add(new CCombatCondition(ECombatCondition.IsWinner, wanted));
					break;
				case "has_combined_arms":
					// The original never reads what follows the key; what was written is kept for an enhanced game's fix
					// combined_arms_condition, which asks it - anything but "no" is a yes.
					group.Children.Add(new CCombatCondition(ECombatCondition.HasCombinedArms,
						!value.Equals("no", StringComparison.OrdinalIgnoreCase)));
					break;
				case "skill_advantage" when isNumber:
					group.Children.Add(new CCombatCondition(ECombatCondition.SkillAdvantage, amount: (int)amount.ToInt()));
					break;
				case "skill" when isNumber:
					group.Children.Add(new CCombatCondition(ECombatCondition.Skill, amount: (int)amount.ToInt()));
					break;
				case "province_temperature" when isNumber:
					group.Children.Add(new CCombatCondition(ECombatCondition.ProvinceTemperature, amount: (int)amount.ToInt()));
					break;
				case "trait" when value.Length > 0:
					group.Children.Add(new CCombatCondition(ECombatCondition.Trait, name: value));
					break;
				case "terrain" when value.Length > 0:
					group.Children.Add(new CCombatCondition(ECombatCondition.Terrain, name: value));
					break;
				case "has_combat_modifier" when CCombatModifierKeys.IsKnown(value):
					group.Children.Add(new CCombatCondition(ECombatCondition.HasCombatModifier, name: value));
					break;
				default:
					unknown(entry, value.Length > 0 ? $"{entry.Key} = {value}" : entry.Key);
					group.Children.Add(new CCombatCondition(ECombatCondition.Never));
					break;
			}
		}
		return group;
	}

	/// <summary>
	/// A tactic at sea's <c>technology = { name = level ... }</c> or <c>enemy_technology</c>: it holds where any one of the
	/// technologies is held at its level or higher. A level that is no whole number of one or more is told and never holds.
	/// </summary>
	private static CCombatCondition ReadTechnologies(ClausewitzNode block, ECombatCondition kind, Action<ClausewitzNode, string> unknown)
	{
		var any = new CCombatCondition(ECombatCondition.Any);
		foreach (ClausewitzNode entry in block.Children)
		{
			if (entry.Key is null)
			{
				continue;
			}
			if (!entry.IsBlock && CFixedPoint.TryParse(entry.Value, out CFixedPoint level) && level.Raw % CFixedPoint.Scale == 0
				&& level.ToInt() >= 1)
			{
				any.Children.Add(new CCombatCondition(kind, amount: (int)level.ToInt(), name: entry.Key));
			}
			else
			{
				unknown(entry, $"{block.Key} = {{ {entry.Key} = {entry.Value} }}");
				any.Children.Add(new CCombatCondition(ECombatCondition.Never));
			}
		}
		return any;
	}
}
