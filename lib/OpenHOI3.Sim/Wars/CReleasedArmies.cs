using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Wars;

/// <summary>
/// The army a mod gives a released country, an enhanced game's: the first entry of
/// <c>common/openhoi_released_armies.txt</c> that holds for it and has a division it can raise. See
/// <c>docs/mechanics/rebels.md</c>, section 12.1.
/// </summary>
public static class CReleasedArmies
{
	/// <summary>
	/// The army raised by the mod's file. False where no entry is for the country, and the original's rule applies; true
	/// with an entry that gives it none.
	/// </summary>
	public static bool Raise(CGameState state, CCountry country, CCountryTag? formerOwner, IReadOnlyList<CProvince> provinces, bool byRebels)
	{
		if (!state.Rules.Enhanced || state.ReleasedArmies.Count == 0)
		{
			return false;
		}
		CEventScope scope = CEventScope.Start(country.Tag, fromCountry: formerOwner);
		foreach (CReleasedArmyEntry entry in state.ReleasedArmies)
		{
			if ((entry.RebelsOnly && !byRebels) || !CConditions.All(state, entry.Trigger, scope, null))
			{
				continue;
			}
			if (entry.MaxDivisions == 0)
			{
				return true;
			}
			List<(CReleasedDivision Division, CDivisionTemplate? Template, List<CSubUnitType> Types)> usable = Usable(state, country, entry);
			if (usable.Count == 0)
			{
				continue;
			}
			List<CProvince> places = Places(country, provinces);
			int count = Math.Max(places.Count, entry.MinDivisions);
			count = Math.Min(count, entry.MaxDivisions ?? count);
			if (places.Count == 0)
			{
				places.Add(provinces.FirstOrDefault(province => province.Id == country.Capital) ?? provinces[0]);
			}
			var given = new int[usable.Count];
			var raised = new List<CUnit>();
			for (int made = 0; made < count; made++)
			{
				int next = Next(usable.ConvertAll(one => one.Division.Weight), given, made);
				given[next]++;
				raised.Add(RaiseOne(state, country, places[made % places.Count], entry, usable[next].Template, usable[next].Types));
			}
			GiveOfficers(state, country, entry, raised);
			return true;
		}
		return false;
	}

	/// <summary>
	/// The country brought up to the entry's share of the officers all its units call for, never down to it, and the divisions
	/// raised given the organisation that leaves them - which the hour would hold them to, its ratio being counted then.
	/// </summary>
	private static void GiveOfficers(CGameState state, CCountry country, CReleasedArmyEntry entry, List<CUnit> raised)
	{
		if (entry.Officers is not { } share)
		{
			return;
		}
		CFixedPoint needed = COfficers.Needed(country, state);
		country.Officers = CFixedPoint.Max(country.Officers, needed * share);
		country.OfficersNeeded = needed;
		country.OfficerRatio = COfficers.Ratio(state, country.Officers, needed);
		foreach (CSubUnit brigade in raised.SelectMany(unit => unit.SubUnits))
		{
			brigade.Organisation = CFixedPoint.Max(CFixedPoint.Zero, COrganisation.Ceiling(state, country, brigade));
		}
	}

	/// <summary>
	/// The division furthest behind its share of those raised so far and the next one, the first of the file's among equals:
	/// a mix by weight with nothing drawn.
	/// </summary>
	private static int Next(List<int> weights, int[] given, int made)
	{
		long total = weights.Sum(weight => (long)weight);
		int best = 0;
		long most = long.MinValue;
		for (int index = 0; index < weights.Count; index++)
		{
			long behind = weights[index] * (made + 1L) - given[index] * total;
			if (behind > most)
			{
				(best, most) = (index, behind);
			}
		}
		return best;
	}

	/// <summary>
	/// The released provinces with industry: the capital first, then by industry, the most first, and in the order given
	/// among equals.
	/// </summary>
	private static List<CProvince> Places(CCountry country, IReadOnlyList<CProvince> provinces)
	{
		return provinces.Where(province => province.Modifier[CRelease.Industry] > CFixedPoint.Zero)
			.OrderByDescending(province => province.Id == country.Capital)
			.ThenByDescending(province => province.Modifier[CRelease.Industry].Raw).ToList();
	}

	/// <summary>
	/// The entry's divisions the country can raise, each with the brigades it has the use of. One whose template it has not,
	/// or whose first brigade it may not use, is passed over.
	/// </summary>
	private static List<(CReleasedDivision, CDivisionTemplate?, List<CSubUnitType>)> Usable(CGameState state, CCountry country, CReleasedArmyEntry entry)
	{
		var usable = new List<(CReleasedDivision, CDivisionTemplate?, List<CSubUnitType>)>();
		foreach (CReleasedDivision division in entry.Divisions)
		{
			CDivisionTemplate? template = division.Template.Length == 0 ? null
				: country.Templates.Find(one => one.Name.Equals(division.Template, StringComparison.OrdinalIgnoreCase));
			var types = new List<CSubUnitType>();
			bool isFirst = true;
			foreach (string key in template?.Brigades ?? division.Brigades)
			{
				if (state.SubUnitTypes.TryGetValue(key, out CSubUnitType? type) && type.Branch == EUnitBranch.Land
					&& CUnitAvailability.MayUse(state, country, type) && CUnitAvailability.PassesTrigger(state, country, type))
				{
					types.Add(type);
				}
				else if (isFirst)
				{
					break;
				}
				isFirst = false;
			}
			if (types.Count > 0)
			{
				usable.Add((division, template, types));
			}
		}
		return usable;
	}

	private static CUnit RaiseOne(CGameState state, CCountry country, CProvince province, CReleasedArmyEntry entry, CDivisionTemplate? template,
		List<CSubUnitType> types)
	{
		var army = new CUnit(EUnitKind.Division, country.Tag) { Id = ++state.LastUnitId, Location = province.Id };
		foreach (CSubUnitType type in types)
		{
			var brigade = new CSubUnit(type) { Id = ++state.LastUnitId, Unit = army };
			brigade.Name = CUnitNames.ForSubUnit(state, country, type);
			CUnitNames.Register(country, brigade.Name);
			if (entry.Technology)
			{
				foreach (CTechnology technology in type.Technologies)
				{
					brigade.TechnologyLevels[technology.Name] = country.TechnologyLevels.GetValueOrDefault(technology.Name);
				}
			}
			// Of its own most, which may be over the 100 a new brigade is made with and the original's rule stops at.
			CUnits.RebuildStats(brigade);
			brigade.Strength = CUnits.MaxStrength(state, country, brigade) * entry.Strength;
			brigade.Highest = brigade.Strength;
			brigade.Organisation = CFixedPoint.Max(CFixedPoint.Zero, COrganisation.Ceiling(state, country, brigade));
			army.AddSubUnit(brigade);
		}
		if (template is { NameScheme.Length: > 0 })
		{
			army.Name = CDivisionNames.Take(state, country, template.NameScheme, types[0]);
		}
		else
		{
			army.Name = CUnitNames.ForDivision(state, country, types[0]);
			CUnitNames.Register(country, army.Name);
		}
		country.Units.Add(army);
		state.ForgetPositions();
		CCombats.CheckForCombat(state, army, province.Id);
		return army;
	}
}
