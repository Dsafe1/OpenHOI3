using System;
using System.Collections.Generic;
using System.Threading;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Wars;

/// <summary>
/// Who stands where in the wars, worked out once for every pair of countries: on opposite sides of some war, on one side
/// of some war, and whether a country is on a side of a war whose other side is not empty - what
/// <see cref="CCountryLists.AtWar"/> (and so <see cref="Movement.CMovementRules.IsEnemy"/>),
/// <see cref="CCountryLists.FightingTogether"/> and <see cref="CGameState.IsAtWar"/> asked by walking every war's two
/// sides, for every pair of units that met in a province every hour. Kept until the wars or a side of one change
/// (<see cref="CGameState.WarSidesVersion"/>, moved on by <see cref="CWarList"/> and <see cref="CWarSide"/> themselves).
/// <para>
/// The answers are the walk's exactly: a country is found by its tag as written (<see cref="CGameState.CountryOfTag"/>),
/// which is the sides' own equality, and a tag that is no country's - on a side, or asked - is answered by the walk.
/// Derived from the wars alone and never saved. Made before the passes that run side by side read it
/// (<see cref="Ai.CReadFirst"/>, the unit AI's pass), and never changed once made: a table that is stale is replaced by a
/// new one, published whole.
/// </para>
/// </summary>
public sealed class CWarPairs
{
	private const byte OpposedBit = 1;
	private const byte TogetherBit = 2;

	/// <summary>The <see cref="CGameState.WarSidesVersion"/> it was worked out at.</summary>
	private readonly int _version;

	private readonly int _count;

	/// <summary>For each pair of countries by their places, a row a country: its bits.</summary>
	private readonly byte[] _pairs;

	/// <summary>For each country by its place, whether some war has it on a side whose other side is not empty.</summary>
	private readonly bool[] _atWar;

	private CWarPairs(CGameState state)
	{
		// The version first: a change made while this is worked out - none is, on one thread - would be one after it.
		_version = state.WarSidesVersion;
		_count = state.Countries.Count;
		_pairs = new byte[_count * _count];
		_atWar = new bool[_count];
		var attackers = new List<int>();
		var defenders = new List<int>();
		foreach (CWar war in state.Wars)
		{
			Places(state, war.Attackers, attackers);
			Places(state, war.Defenders, defenders);
			foreach (int a in attackers)
			{
				foreach (int d in defenders)
				{
					_pairs[a * _count + d] |= OpposedBit;
					_pairs[d * _count + a] |= OpposedBit;
				}
			}
			Together(attackers);
			Together(defenders);
			// At war: on a side whose other side is not empty, whatever is on it - a tag that is no country's counts.
			if (war.Defenders.Count > 0)
			{
				foreach (int a in attackers)
				{
					_atWar[a] = true;
				}
			}
			if (war.Attackers.Count > 0)
			{
				foreach (int d in defenders)
				{
					_atWar[d] = true;
				}
			}
		}
	}

	/// <summary>The game's table as its wars stand now: the kept one, or one made where they have changed since.</summary>
	public static CWarPairs Of(CGameState state)
	{
		CWarPairs? kept = Volatile.Read(ref state.WarPairsKept);
		if (kept is not null && kept._version == state.WarSidesVersion)
		{
			return kept;
		}
		var made = new CWarPairs(state);
		Volatile.Write(ref state.WarPairsKept, made);
		return made;
	}

	/// <summary>Whether some war has the one on a side and the other on the other; null where either is no country's.</summary>
	public bool? Opposed(CGameState state, CCountryTag one, CCountryTag other)
	{
		return Pair(state, one, other) is { } bits ? (bits & OpposedBit) != 0 : null;
	}

	/// <summary>Whether some war has the two on one side; null where either is no country's.</summary>
	public bool? Together(CGameState state, CCountryTag one, CCountryTag other)
	{
		return Pair(state, one, other) is { } bits ? (bits & TogetherBit) != 0 : null;
	}

	/// <summary>Whether some war has the country on a side whose other side is not empty; null where it is no country's.</summary>
	public bool? IsAtWar(CGameState state, CCountryTag tag)
	{
		return state.CountryOfTag(tag) is { } country ? _atWar[country.Index] : null;
	}

	/// <summary>Where <see cref="CGameState.CheckKept"/> is set: an answer of the table set beside the walk's, a difference thrown.</summary>
	internal static bool Checked(bool kept, bool walked, string what)
	{
		if (kept != walked)
		{
			throw new InvalidOperationException($"the wars' table says {what} is {kept}, the walk of the wars {walked}");
		}
		return kept;
	}

	private byte? Pair(CGameState state, CCountryTag one, CCountryTag other)
	{
		if (state.CountryOfTag(one) is not { } first || state.CountryOfTag(other) is not { } second)
		{
			return null;
		}
		return _pairs[first.Index * _count + second.Index];
	}

	private static void Places(CGameState state, CWarSide side, List<int> places)
	{
		places.Clear();
		foreach (CCountryTag tag in side)
		{
			if (state.CountryOfTag(tag) is { } country)
			{
				places.Add(country.Index);
			}
		}
	}

	private void Together(List<int> side)
	{
		foreach (int one in side)
		{
			foreach (int other in side)
			{
				_pairs[one * _count + other] |= TogetherBit;
			}
		}
	}
}
