using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Politics;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// An enhanced game's effects that give a country something outright - <c>set_technology</c>, <c>change_law</c>,
/// <c>add_nukes</c> and <c>add_convoys</c>: <c>docs/mechanics/effects.md</c>, section 10.6.
/// </summary>
public static class CGrantEffects
{
	public static bool TryRun(CGameState state, CEffect effect, CEventScope scope)
	{
		if (effect.Keyword is not ("set_technology" or "change_law" or "add_nukes" or "add_convoys"))
		{
			return false;
		}
		if (state.Country(scope.Country) is not { } country)
		{
			return true;
		}
		switch (effect.Keyword)
		{
			case "set_technology":
				if (CEffects.Field(effect, "name") is { } name && state.Technologies.TryGetValue(name.Text, out CTechnology? technology)
					&& CScriptValue.Field(state, effect, "level", scope) is { } level)
				{
					SetTechnology(state, country, technology, CConditions.WholeOf(level));
				}
				break;
			case "change_law":
				if (Law(state, effect.Argument.Text) is var (law, group) && !(country.Laws.TryGetValue(group, out CLaw? held) && held == law))
				{
					CLaws.Change(state, country, law, group, payCost: false, postMessage: false);
				}
				break;
			case "add_nukes":
				country.Nukes = CFixedPoint.Max(CFixedPoint.Zero, country.Nukes + effect.Argument.Amount);
				break;
			default:
				country.Transports = More(country.Transports, effect, "transports");
				country.Escorts = More(country.Escorts, effect, "escorts");
				country.NoteConvoysChanged();
				break;
		}
		return true;
	}

	/// <summary>The law of that name and its group's name, or null.</summary>
	public static (CLaw Law, string Group)? Law(CGameState state, string name)
	{
		foreach (CLawGroup group in state.LawGroups)
		{
			if (group.Laws.Find(law => law.Name.Equals(name, StringComparison.Ordinal)) is { } law)
			{
				return (law, group.Name);
			}
		}
		return null;
	}

	/// <summary>
	/// A technology put at a level, higher or lower, between nothing and its highest: nothing asked of its year, its
	/// allow or what it requires. Work done on the level it was at is lost, it leaves the research queue where it has no
	/// level left to research, and the country's modifier is made again. A brigade in the field takes the level up as it
	/// takes any its country has reached.
	/// </summary>
	private static void SetTechnology(CGameState state, CCountry country, CTechnology technology, long wanted)
	{
		int level = (int)Math.Clamp(wanted, 0, technology.HighestLevel);
		if (level == country.TechnologyLevels.GetValueOrDefault(technology.Name))
		{
			return;
		}
		country.TechnologyLevels[technology.Name] = level;
		country.ResearchProgress[technology.Name] = CFixed15.Zero;
		if (level >= technology.HighestLevel)
		{
			country.ResearchQueue.Remove(technology.Name);
		}
		CCountryModifiers.RebuildTechnology(state, country);
	}

	private static int More(int held, CEffect effect, string key)
	{
		return (int)Math.Max(0, held + CConditions.WholeOf(CEffects.Field(effect, key)?.Amount ?? CFixedPoint.Zero));
	}
}
