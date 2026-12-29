using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// An enhanced game's effects that damage - <c>damage_building</c>, <c>damage_stockpile</c> and <c>damage_units</c>:
/// <c>docs/mechanics/effects.md</c>, section 10.3.
/// </summary>
public static class CDamageEffects
{
	/// <summary>The word for every building that is repaired, and for all seven goods.</summary>
	public const string All = "all";

	public static bool TryRun(CGameState state, CEffect effect, CEventScope scope)
	{
		switch (effect.Keyword)
		{
			case "damage_building":
				if (scope.Province != 0)
				{
					DamageBuildings(state, state.Province(scope.Province), effect);
				}
				return true;
			case "damage_stockpile":
				DamageStockpile(state, effect, scope);
				return true;
			case "damage_units":
				if (scope.Province != 0)
				{
					CScriptedDamage.Hit(state, scope.Province, Share(effect, "strength"), Share(effect, "organisation"));
				}
				return true;
			default:
				return false;
		}
	}

	/// <summary>The building an argument names, or null for the word all, for none written and for a name none has.</summary>
	public static CBuilding? Building(CGameState state, CScriptArgument? named)
	{
		if (named is null || named.IsWord(All))
		{
			return null;
		}
		foreach (CBuilding building in state.Buildings)
		{
			if (building.Key.Equals(named.Text, StringComparison.Ordinal))
			{
				return building;
			}
		}
		return null;
	}

	/// <summary>A share the block gives, held between nothing and the whole, in thousandths.</summary>
	private static long Share(CEffect effect, string key)
	{
		return Math.Clamp(CEffects.Field(effect, key)?.Amount.Raw ?? 0, 0, CFixedPoint.Scale);
	}

	/// <summary>
	/// Working levels off a building, or off every one that is repaired: so many, or a share of what is built, and never
	/// below nothing. What is built stays, and the day's repair brings the rest back.
	/// </summary>
	private static void DamageBuildings(CGameState state, CProvince province, CEffect effect)
	{
		CScriptArgument? named = CEffects.Field(effect, "building");
		CBuilding? one = Building(state, named);
		bool every = named?.IsWord(All) == true;
		CFixedPoint? share = CEffects.Field(effect, "share") is null ? null : new CFixedPoint(Share(effect, "share"));
		CFixedPoint levels = CEffects.Field(effect, "damage")?.Amount ?? CFixedPoint.Zero;
		bool moved = false;
		foreach (CBuilding building in state.Buildings)
		{
			if (building != one && !(every && building.IsRepaired))
			{
				continue;
			}
			CFixedPoint working = province.BuildingLevel(building);
			CFixedPoint lost = share is { } part ? province.BuildingMaxLevel(building) * part : levels;
			if (working <= CFixedPoint.Zero || lost <= CFixedPoint.Zero)
			{
				continue;
			}
			province.SetBuildingCurrentLevel(building, working - lost);
			moved = true;
		}
		if (moved)
		{
			CProvinceModifiers.RebuildOne(state, province);
		}
	}

	/// <summary>A share off the country's stockpile of one of the goods or all; a pool at nothing or below is left alone.</summary>
	private static void DamageStockpile(CGameState state, CEffect effect, CEventScope scope)
	{
		if (state.Country(scope.Country) is not { } country || state.Stockpile(country) is not { } stockpile
			|| CEffects.Field(effect, "resource") is not { } named)
		{
			return;
		}
		var share = new CFixedPoint(Share(effect, "share"));
		var hit = new List<EGoods>();
		if (named.IsWord(All))
		{
			hit.AddRange(Enum.GetValues<EGoods>());
		}
		else if (CGoodsPool.TryParseKey(named.Text.ToLowerInvariant(), out EGoods one))
		{
			hit.Add(one);
		}
		foreach (EGoods goods in hit)
		{
			if (stockpile[goods] > CFixedPoint.Zero)
			{
				stockpile[goods] -= stockpile[goods] * share;
			}
		}
	}
}
