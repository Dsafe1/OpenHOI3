using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// The starting experience of a new brigade, by its service. The original has one kind for it,
/// <c>unit_start_experience</c>, which every new brigade takes, land, naval and air alike. An enhanced game's files may
/// also name a kind for each service - <c>land_starting_experience</c>, <c>naval_starting_experience</c>,
/// <c>air_starting_experience</c> - from a law, a triggered modifier or anything else a modifier comes from, and a
/// brigade takes its service's on top of the original's: where it is made, where its line gathers experience as it is
/// built, and where reinforcements water down what it has. The original logs and drops the three as it does any key it
/// does not know, and so do the loaders of a faithful game, so there they are always nought.
/// See <c>docs/mechanics/units.md</c>, section 6.1.
/// </summary>
public static class CBranchExperience
{
	/// <summary>The kinds of modifier that add to the starting experience of a land, a naval and an air brigade.</summary>
	public const string LandKind = "land_starting_experience";
	public const string NavalKind = "naval_starting_experience";
	public const string AirKind = "air_starting_experience";

	/// <summary>The three kinds, land's first: what an enhanced game's files may name beyond the original's kinds.</summary>
	public static IReadOnlyList<string> Kinds { get; } = new[] { LandKind, NavalKind, AirKind };

	/// <summary>The kind of a service.</summary>
	public static string KindOf(EUnitBranch branch)
	{
		return branch switch
		{
			EUnitBranch.Naval => NavalKind,
			EUnitBranch.Air => AirKind,
			_ => LandKind,
		};
	}

	/// <summary>
	/// What a country gives a new brigade of a service, in thousandths, before a reserve's share and the cap: the
	/// original's kind and the service's.
	/// </summary>
	public static long Of(CCountry country, EUnitBranch branch)
	{
		return country.Modifier[CUnits.UnitStartExperience].Raw + country.Modifier[KindOf(branch)].Raw;
	}
}
