using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Supply;

/// <summary>
/// The arrays one making of the supply network works in and lets go of, kept by the game state from one making to the
/// next (<see cref="CSupplyNetworks.Build"/>): a province each, five of them, and three of them over the size at which the
/// runtime puts an array on the heap only a full collection sweeps. Made afresh some 280 times a game day in a long war,
/// they were a large share of what started the full collections (<c>docs/performance.md</c>, section 18).
///
/// Nothing in it outlives a making: each array is cleared or written whole before it is read (<see cref="Take"/>), so a
/// making with it gives what a making with new arrays would. A making that finds it in use - a screen's look beside the
/// game's own - makes its own.
/// </summary>
public sealed class CSupplyScratch
{
	private CSupplyScratch(int provinces)
	{
		MostInfrastructure = new long[provinces];
		Steps = new int[provinces];
		StepVersions = new int[provinces];
		OwnersCapitalArea = new CSupplyArea?[provinces];
		CapitalHolder = new CCountry?[provinces];
		HolderOf = new int[provinces];
	}

	/// <summary>Each province's most infrastructure: written whole by the making.</summary>
	public long[] MostInfrastructure { get; }

	/// <summary>
	/// Each province's step once asked for, nought until then - kept from one making to the next with
	/// <see cref="StepVersions"/>, and not cleared: a step is worked out of the province's modifier and its size alone
	/// (<see cref="CSupplyFigures.Step"/>), the size never changes, and the modifier's <see cref="Modifiers.CModifier.Version"/>
	/// moves on with every change to it. So a step kept where the version is the one it was worked out at is the step a
	/// making would work out now.
	/// </summary>
	public int[] Steps { get; }

	/// <summary>The version of each province's modifier its kept step was worked out at.</summary>
	public int[] StepVersions { get; }

	/// <summary>For each province, the area its owner's capital is in: cleared.</summary>
	public CSupplyArea?[] OwnersCapitalArea { get; }

	/// <summary>For a province that is its holder's acting capital, that holder: cleared.</summary>
	public CCountry?[] CapitalHolder { get; }

	/// <summary>Each province's holder's place among the countries, or -1: written whole by the making.</summary>
	public int[] HolderOf { get; }

	public Stack<(int Province, int Edge)> Walk { get; } = new();
	public Stack<(CSupplyArea Area, int Neighbour)> Waiting { get; } = new();
	public Queue<int> Spreading { get; } = new();

	public int ProvinceCount => Steps.Length;

	/// <summary>The game's kept arrays, made ready, where they are free and the right size; else new ones.</summary>
	public static CSupplyScratch Take(CGameState state)
	{
		int provinces = state.Provinces.Count;
		CSupplyScratch? kept = state.TakeSupplyScratch();
		if (kept is null || kept.ProvinceCount != provinces)
		{
			return new CSupplyScratch(provinces);
		}
		Array.Clear(kept.MostInfrastructure);
		Array.Fill(kept.HolderOf, -1);
		Array.Clear(kept.OwnersCapitalArea);
		Array.Clear(kept.CapitalHolder);
		kept.Walk.Clear();
		kept.Waiting.Clear();
		kept.Spreading.Clear();
		return kept;
	}

	/// <summary>The arrays given back to the game for its next making, holding nothing of this one's areas.</summary>
	public void GiveBack(CGameState state)
	{
		Array.Clear(OwnersCapitalArea);
		Array.Clear(CapitalHolder);
		Walk.Clear();
		Waiting.Clear();
		state.GiveBackSupplyScratch(this);
	}
}
