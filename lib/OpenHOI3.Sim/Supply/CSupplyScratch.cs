using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Supply;

/// <summary>
/// The arrays one making of the supply network works in, and what the last making worked out, kept by the game state from
/// one making to the next (<see cref="CSupplyNetworks.Build"/>). A making with them gives what a making from nothing gives:
/// where what is kept is checked (<see cref="CGameState.CheckKept"/>), every making is set beside one from nothing and a
/// difference thrown.
///
/// The working arrays are a province each, and three of them over the size at which the runtime puts an array on the
/// heap only a full collection sweeps. Made afresh some 280 times a game day in a long war, they were a large share of
/// what started the full collections (<c>docs/performance.md</c>, section 16). Each is cleared or written whole before it
/// is read (<see cref="Take"/>).
///
/// What the last making worked out is taken again where nothing it was worked out from can have moved
/// (<c>docs/performance.md</c>, section 28; <c>supply.md</c>, section 2):
/// <list type="bullet">
/// <item>each province's most infrastructure, and the most a province that is no capital can be worth as a depot, while
/// no road (<see cref="CSupplyFigures.Roads"/>) and no naval base has been built anywhere, by the game's count of each
/// (<see cref="CGameState.BuiltChangesOf"/>) - nothing else moves what is built;</item>
/// <item>a country's areas, where the provinces an area can start from at its place among the countries are the last
/// making's, one for one in their order, and province nought's holder is too - an area's walk crosses only provinces of
/// its own country's place, so they and the map's edges, which never move, are all it reads;</item>
/// <item>a group's depot no capital decided, where its areas are, in the same order, areas taken from the last making
/// whole, and nothing else that scoring every province reads has moved - what is built (it is forgotten with it), which
/// area is each area's owner's home and whether it may hold a depot, and for each province its holder's capital term
/// and whether its owner's capital is in its own area (<see cref="DepotsOf"/>);</item>
/// <item>a depot's distances and hops, where the provinces drawing on it are the last making's and none of their steps
/// has moved - its spread crosses only those, and reads nothing else of them;</item>
/// <item>each province's step, beside the version of its modifier it was worked out at (<see cref="Steps"/>).</item>
/// </list>
/// Nothing of it is saved: a loaded game's first making is one from nothing. A making that finds it in use - a screen's
/// look beside the game's own - makes its own, which remembers what that making worked out.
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
		Depot = new int[provinces];
		Distance = new int[provinces];
		Hops = new int[provinces];
		FirstDrawing = new int[provinces];
		NextDrawing = new int[provinces];
		Drawing = new int[provinces];
	}

	/// <summary>
	/// Each province's most infrastructure: written whole by a making that works it out, kept by one that takes the last
	/// making's (<see cref="RoadsBuilt"/>).
	/// </summary>
	public long[] MostInfrastructure { get; }

	/// <summary>
	/// The game's count of roads built (<see cref="CGameState.BuiltChangesOf"/>) <see cref="MostInfrastructure"/> and
	/// <see cref="MostWithoutCapital"/> were worked out at; -1 before any making.
	/// </summary>
	public int RoadsBuilt { get; set; } = -1;

	/// <summary>The game's count of naval bases built <see cref="MostWithoutCapital"/> was worked out at; -1 before any making.</summary>
	public int PortsBuilt { get; set; } = -1;

	/// <summary>The most a province that is no capital can be worth as a depot, as last worked out.</summary>
	public long MostWithoutCapital { get; set; }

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

	/// <summary>Whether a making ran to its end in these arrays, leaving what it worked out below for the next.</summary>
	public bool Remembers { get; set; }

	/// <summary>
	/// The provinces an area could start from at the last making, country by country in each one's list's order, each
	/// country's run from <see cref="HeldStarts"/> at its place up to the next place's.
	/// </summary>
	public CProvince[] Held { get; set; } = Array.Empty<CProvince>();

	/// <inheritdoc cref="Held"/>
	public int[] HeldStarts { get; set; } = Array.Empty<int>();

	/// <summary>Province nought's holder's place at the last making, as <see cref="HolderOf"/> has it.</summary>
	public int HolderOfNought { get; set; } = -1;

	/// <summary>Each country's areas the last making found, by its place: each area's provinces in the area's order.</summary>
	public List<int[]>?[] AreasOf { get; set; } = Array.Empty<List<int[]>?>();

	/// <summary>
	/// The depots of the groups the last making scored province by province - those no capital decided - by the array
	/// the provinces of the group's first area were found in: with the group's areas and everything else the scoring
	/// reads but what is built, which are set beside the next making's before its depot is taken
	/// (<see cref="CSupplyNetworks"/>). Kept while no road or naval base is built, as <see cref="MostInfrastructure"/> is.
	/// </summary>
	public Dictionary<int[], (int[][] Areas, long[] Facts, int Depot)>? DepotsOf { get; set; }

	/// <summary>The depot each province drew on at the last making, nought for none.</summary>
	public int[] Depot { get; }

	/// <summary>Each province's distance from its depot at the last making.</summary>
	public int[] Distance { get; }

	/// <summary>Each province's hops from its depot at the last making.</summary>
	public int[] Hops { get; }

	/// <summary>
	/// The provinces drawing on each depot, chained in the order of their numbers: <see cref="FirstDrawing"/> at the depot,
	/// then <see cref="NextDrawing"/> at each until nought; written whole by the making.
	/// </summary>
	public int[] FirstDrawing { get; }

	/// <inheritdoc cref="FirstDrawing"/>
	public int[] NextDrawing { get; }

	/// <summary>How many provinces draw on each depot now, less how many drew on it at the last making: written whole.</summary>
	public int[] Drawing { get; }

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
		Array.Fill(kept.HolderOf, -1);
		Array.Clear(kept.OwnersCapitalArea);
		Array.Clear(kept.CapitalHolder);
		kept.Walk.Clear();
		kept.Waiting.Clear();
		kept.Spreading.Clear();
		return kept;
	}

	/// <summary>New arrays that remember nothing, never the game's: what a making from nothing is made in, to check one.</summary>
	public static CSupplyScratch Unkept(CGameState state)
	{
		return new CSupplyScratch(state.Provinces.Count);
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
