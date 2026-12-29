using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// An enhanced game's effects on a country's leaders - <c>add_leader_trait</c>, <c>remove_leader_trait</c> and
/// <c>change_leader_skill</c>: one named by his number as <c>kill_leader</c> names one, or with <c>leader = all</c> every
/// one; those in service, or with <c>include_inactive = yes</c> any the country has. <c>docs/mechanics/effects.md</c>,
/// section 10.5.
/// </summary>
public static class CLeaderEffects
{
	/// <summary>The word for every leader in place of one's number.</summary>
	public const string All = "all";

	public static bool TryRun(CGameState state, CEffect effect, CEventScope scope)
	{
		if (effect.Keyword is not ("add_leader_trait" or "remove_leader_trait" or "change_leader_skill"))
		{
			return false;
		}
		CCountry? country = state.Country(scope.Country);
		List<CLeader> changed = Changed(state, country, effect).ToList();
		if (changed.Count == 0)
		{
			return true;
		}
		CTrait? trait = Trait(state, effect);
		var inService = new HashSet<CLeader>(country!.ActiveLeaders);
		foreach (CLeader leader in changed)
		{
			if (!inService.Contains(leader))
			{
				// A save says nothing else of a leader not in service (CLeader.ChangedWhileInactive).
				leader.ChangedWhileInactive = true;
			}
			switch (effect.Keyword)
			{
				case "change_leader_skill":
					ChangeSkill(leader, SkillAfter(leader, effect));
					break;
				case "add_leader_trait":
					leader.TraitsTaken.Remove(trait!);
					leader.Traits.Add(trait!);
					break;
				default:
					leader.Traits.RemoveAll(held => held == trait);
					// Noted, or a load would give him the trait back out of his file (CLeader.TraitsTaken).
					leader.TraitsTaken.Add(trait!);
					break;
			}
		}
		return true;
	}

	/// <summary>Whether a block is for every leader and not for one.</summary>
	public static bool IsForAll(CEffect effect) => CEffects.Field(effect, "leader")?.IsWord(All) == true;

	/// <summary>
	/// The leaders the effect would change as they are now: not one who has the trait already, or has not the one to be
	/// taken, or whose skill stays. Given to all, a trait goes only to the kinds of leader its file allows it. They are
	/// found one by one as they are asked for: a tooltip, made again each frame, asks for the first alone.
	/// </summary>
	public static IEnumerable<CLeader> Changed(CGameState state, CCountry? country, CEffect effect)
	{
		IEnumerable<CLeader> found = Found(country, effect);
		if (effect.Keyword == "change_leader_skill")
		{
			return found.Where(leader => SkillAfter(leader, effect) != leader.Skill);
		}
		if (Trait(state, effect) is not { } trait)
		{
			return Enumerable.Empty<CLeader>();
		}
		if (effect.Keyword == "remove_leader_trait")
		{
			return found.Where(leader => leader.Traits.Contains(trait));
		}
		bool all = IsForAll(effect);
		return found.Where(leader => !leader.Traits.Contains(trait) && (!all || trait.IsAllowed(leader.Type)));
	}

	/// <summary>
	/// The country's leaders a block names: those in service, and with its <c>include_inactive = yes</c> those who are not
	/// - whose day has not come, or who were taken out of service.
	/// </summary>
	private static IEnumerable<CLeader> Found(CCountry? country, CEffect effect)
	{
		if (country is null || CEffects.Field(effect, "leader") is not { } named)
		{
			yield break;
		}
		bool inactive = CEffects.Field(effect, "include_inactive")?.IsYes == true;
		if (!IsForAll(effect))
		{
			long id = CConditions.WholeOf(named.Amount);
			CLeader? one = country.ActiveLeaders.Find(leader => leader.Id == id)
				?? (inactive ? country.Leaders.Find(leader => leader.Id == id) : null);
			if (one is not null)
			{
				yield return one;
			}
			yield break;
		}
		foreach (CLeader leader in country.ActiveLeaders)
		{
			yield return leader;
		}
		if (!inactive)
		{
			yield break;
		}
		var inService = new HashSet<CLeader>(country.ActiveLeaders);
		foreach (CLeader leader in country.Leaders)
		{
			if (!inService.Contains(leader))
			{
				yield return leader;
			}
		}
	}

	/// <summary>The trait a block names, or null.</summary>
	public static CTrait? Trait(CGameState state, CEffect effect)
	{
		if (CEffects.Field(effect, "trait") is not { } named)
		{
			return null;
		}
		foreach (CTrait trait in state.Traits)
		{
			if (trait.Key.Equals(named.Text, StringComparison.Ordinal))
			{
				return trait;
			}
		}
		return null;
	}

	/// <summary>His skill with so many levels more, or fewer, held between nothing and the most.</summary>
	private static int SkillAfter(CLeader leader, CEffect effect)
	{
		int by = (int)CConditions.WholeOf(CEffects.Field(effect, "value")?.Amount ?? CFixedPoint.Zero);
		return Math.Clamp(leader.Skill + by, 0, CLeaders.MostSkill);
	}

	/// <summary>
	/// His experience is raised to the new skill's floor, or set back to it, so that the next battle does not give the old
	/// skill back.
	/// </summary>
	private static void ChangeSkill(CLeader leader, int skill)
	{
		bool lost = skill < leader.Skill;
		leader.Skill = skill;
		CFixed15 floor = CLeaders.Floor(skill);
		if (lost || leader.Experience < floor)
		{
			leader.Experience = floor;
		}
	}
}
