using System;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// The effects on the scope's country: its figures, its goods, its capital, what it knows, its
/// leaders, an alliance and a war: <c>docs/mechanics/effects.md</c>, section 4. Where the scope
/// has no country, the original writes its placeholder and nothing here changes.
/// </summary>
public static class CCountryEffects
{
	/// <summary>The modifier that scales a change of national unity.</summary>
	public const string NationalUnityEffect = "national_unity_effect";

	public static bool TryRun(CGameState state, CEffect effect, CEventScope scope)
	{
		CCountry? country = state.Country(scope.Country);
		CFixedPoint value = Value(effect);
		switch (effect.Keyword)
		{
			case "dissent":
				if (country is not null)
				{
					country.Dissent = Floored(country.Dissent + value);
				}
				return true;
			case "war_exhaustion":
				// Nothing is made again: the country's modifier takes it at its next rebuild (warexhaustion.md, section 5).
				if (country is not null)
				{
					Wars.CWarExhaustion.Add(country, value);
				}
				return true;
			case "national_unity":
				// Changed as the day changes it, scaled by national_unity_effect and held to 1..100 (politics.md, section 6).
				if (country is not null && value != CFixedPoint.Zero)
				{
					Politics.CNationalUnity.Change(country, value.Raw);
				}
				return true;
			case "manpower":
				if (country is not null)
				{
					country.Manpower = Floored(country.Manpower + value);
				}
				return true;
			case "officer_pool":
				if (country is not null && value != CFixedPoint.Zero)
				{
					country.Officers = Floored(country.Officers + value);
				}
				return true;
			case "capital":
				if (country is not null)
				{
					// Both capitals at once, and no test of whose the province is.
					int id = (int)CConditions.WholeOf(value);
					// Both capitals, as the original's effect sets them, the declared one logged in the country's own record.
					country.DeclareCapital(id >= state.Provinces.Count ? 0 : id);
					country.ActingCapital = country.Capital;
				}
				return true;
			case "money":
			case "supplies":
			case "fuel":
			case "crude_oil":
			case "metal":
			case "energy":
			case "rare_materials":
				AddGoods(state, effect.Keyword, value, scope, country);
				return true;
			case "practical":
				if (country is not null && CEffects.Field(effect, "technology_group") is { } group)
				{
					// The base is the higher of its own level and the level of the country sharing the category with it, where
					// one does - Ability's reading (aid.md, section 2; reversing/findings/FINDINGS-script.md, "What Execute does").
					CFixedPoint gain = CEffects.Field(effect, "value")?.Amount ?? CFixedPoint.Zero;
					CResearch.SetAbility(state, country, group.Text, country.Ability(group.Text).Raw + gain.Raw);
				}
				return true;
			case "remove_brigade":
				// The first brigade of that name, case and all; its unit's last goes with the unit at the hour's end (section 9).
				Units.CRemoveBrigade.Run(state, country, effect.Argument.Text);
				return true;
			case "kill_leader":
				if (country is not null)
				{
					KillLeader(state, country, (int)CConditions.WholeOf(value));
				}
				return true;
			case "leave_alliance":
				if (scope.Country is { } us && CEffects.Target(state, effect, scope) is { } ally)
				{
					state.Alliances.RemoveAll(alliance => alliance.Joins(us, ally));
				}
				return true;
			// The pacts an effect makes cost nothing and move no relation or threat, and say nothing.
			case "guarantee":
				if (scope.Country is { } guarantor && CEffects.Target(state, effect, scope) is { } guaranteed
					&& !state.Guarantees.Exists(g => g.Guarantor == guarantor && g.Guaranteed == guaranteed))
				{
					// One the other way is left with nothing pointing at it in the original: it is gone.
					state.Guarantees.RemoveAll(g => g.Joins(guarantor, guaranteed));
					state.Guarantees.Add(new CGuarantee(guarantor, guaranteed, state.TotalHours) { Made = state.NextPact() });
				}
				return true;
			case "end_guarantee":
				if (scope.Country is { } giver && CEffects.Target(state, effect, scope) is { } given)
				{
					state.Guarantees.RemoveAll(g => g.Guarantor == giver && g.Guaranteed == given);
				}
				return true;
			case "non_aggression_pact":
				if (scope.Country is { } first && CEffects.Target(state, effect, scope) is { } second
					&& COfferRules.Nap(state, first, second) is null)
				{
					var nap = new CNap(first, second, state.TotalHours) { Made = state.NextPact() };
					state.Naps.Add(nap);
					CNapBalance.Made(state, nap);
				}
				return true;
			case "end_non_aggression_pact":
				if (scope.Country is { } one && CEffects.Target(state, effect, scope) is { } other)
				{
					state.Naps.RemoveAll(nap => nap.Joins(one, other));
				}
				return true;
			case "military_access":
			case "end_military_access":
				if (country is not null && state.Country(CEffects.Target(state, effect, scope)) is { } through)
				{
					CGameState.Status(country, through).HasMilitaryAccess = effect.Keyword == "military_access";
				}
				return true;
			// A country comes into a faction with its wars, where not in it already, and leaves one it is in, first
			// leaving the wars its leader leads its side in (factions.md, sections 2 and 4).
			case "join_faction":
				if (country is not null && Wars.CFactions.Named(state, effect.Argument.Text) is { Length: > 0 } joined)
				{
					Wars.CFactions.AddCountry(state, country, joined, joinWars: true);
				}
				return true;
			case "leave_faction":
				if (country is not null)
				{
					using var settling = state.Playthrough.Settling(state, Playthrough.ESettlement.Script);
					Wars.CFactions.LeaveByEffect(state, country, Wars.CFactions.Named(state, effect.Argument.Text));
				}
				return true;
			case "end_war":
				if (scope.Country is { } side && CEffects.Target(state, effect, scope) is { } leaving)
				{
					EndWar(state, side, leaving);
				}
				return true;
			default:
				return false;
		}
	}

	/// <summary>The effect's own value: what <c>this</c> and <c>from</c> leave as nought.</summary>
	private static CFixedPoint Value(CEffect effect)
	{
		CScriptArgument argument = effect.Argument;
		return argument.IsThis || argument.IsFrom ? CFixedPoint.Zero : argument.Amount;
	}

	private static CFixedPoint Floored(CFixedPoint value)
	{
		return value < CFixedPoint.Zero ? CFixedPoint.Zero : value;
	}

	/// <summary>
	/// Goods to a province's scope - money, supplies and fuel into its pool, the four resources into
	/// what it can yield - or else to the country's stockpile, the pool of its capital.
	/// </summary>
	private static void AddGoods(CGameState state, string key, CFixedPoint value, CEventScope scope, CCountry? country)
	{
		CGoodsPool.TryParseKey(key, out EGoods goods);
		if (scope.Province != 0)
		{
			var here = state.Province(scope.Province);
			bool yields = goods is EGoods.CrudeOil or EGoods.Metal or EGoods.Energy or EGoods.RareMaterials;
			CGoodsPool pool = yields ? here.MaxProducing : here.Pool;
			pool[goods] += value;
			return;
		}
		CGoodsPool stockpile = country is null ? state.Province(0).Pool : state.Stockpile(country) ?? state.Province(0).Pool;
		stockpile[goods] += value;
	}

	/// <summary>Takes one of the country's leaders out of service and off his unit; he stays among its leaders.</summary>
	private static void KillLeader(CGameState state, CCountry country, int id)
	{
		CLeader? leader = country.ActiveLeaders.Find(active => active.Id == id);
		if (leader is null)
		{
			return;
		}
		if (leader.Unit is { } unit)
		{
			CLeaders.SetLeader(state, unit, null, resetTraitHours: false, organisationHit: false);
		}
		country.ActiveLeaders.Remove(leader);
	}

	/// <summary>The country leaving, and every country it is overlord of, leave the war it and the side are in.</summary>
	private static void EndWar(CGameState state, CCountryTag side, CCountryTag leaving)
	{
		CWar? war = state.Wars.Find(w => (w.Attackers.Contains(side) && w.Defenders.Contains(leaving))
			|| (w.Defenders.Contains(side) && w.Attackers.Contains(leaving)));
		if (war is null)
		{
			return;
		}
		// Read by an enhanced game's playthrough record alone: how the war was left.
		using var settling = state.Playthrough.Settling(state, Playthrough.ESettlement.Script, side, leaving);
		CWarSides.Leave(state, war, leaving);
		foreach (CCountry vassal in state.Countries)
		{
			if (vassal.Overlord == leaving)
			{
				CWarSides.Leave(state, war, vassal.Tag);
				CDiplomacyChange.Tell(state, vassal);
			}
		}
		foreach (CCountryTag tag in new[] { leaving, side })
		{
			if (state.Country(tag) is { } country)
			{
				CDiplomacyChange.Tell(state, country);
			}
		}
	}
}
