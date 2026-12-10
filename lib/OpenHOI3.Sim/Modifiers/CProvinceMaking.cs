using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Modifiers;

/// <summary>
/// What a making of provinces' modifiers works out once and asks again (<see cref="CProvinceModifiers"/>): the static
/// modifiers by name, the provinces joined to each controller's capital, and whether each area found has an open port.
///
/// A making of every province makes one and lets it go. A province made alone keeps one on the game state
/// (<see cref="CGameState.ProvinceMaking"/>) for the next, which a run of them - a decision's effects building in every
/// province, a day's provinces made one by one - would otherwise each work out again: BlackICE's
/// <c>omg_extra_infra_recalc</c> walked every controller's capital area once for each of thousands of provinces, 0.93 s in
/// one order (<c>docs/performance.md</c>, section 17). It is kept while nothing it was worked out from has moved, and that
/// is all of:
///
/// <list type="bullet">
/// <item>who owns and controls each province - <see cref="CGameState.ControlChanges"/>: an area is its controller's land,
/// and a port needs an owner;</item>
/// <item>the infrastructure built in each province, by the building areas are cut by (<see cref="CSupplyFigures.Roads"/>) -
/// <see cref="CGameState.BuiltChangesOf"/>;</item>
/// <item>the naval base built in each province, by the building with the role - the same;</item>
/// <item>each port's blockade - <see cref="CGameState.BlockadeChanges"/>;</item>
/// <item>the map's provinces - their count;</item>
/// <item>each controller's acting capital - kept beside its area and asked again each time (<see cref="IsJoined"/>).</item>
/// </list>
///
/// Every other input is fixed for a game: the provinces' edges and ports, the buildings and the static modifiers. Any
/// other building built, any modifier given, any event modifier ending moves nothing here. A test sets the kept answer
/// beside a fresh one after each of these changes (<c>ProvinceModifierTests</c>).
/// </summary>
public sealed class CProvinceMaking
{
	private readonly Dictionary<CCountryTag, (int Capital, HashSet<int> Joined)> _joined = new();
	private readonly CBuilding? _roads;
	private readonly CBuilding? _navalBase;
	private readonly int _controlChanges;
	private readonly int _roadsBuilt;
	private readonly int _navalBasesBuilt;
	private readonly int _blockades;
	private readonly int _provinceCount;

	public CProvinceMaking(CGameState state, bool countriesMade = true)
	{
		State = state;
		CountriesMade = countriesMade;
		Overseas = state.FindStaticModifier(CProvinceModifiers.Overseas);
		NonCore = state.FindStaticModifier(CProvinceModifiers.NonCore);
		Blockaded = state.FindStaticModifier(CProvinceModifiers.Blockaded);
		Coastal = state.FindStaticModifier(CProvinceModifiers.Coastal);
		NonCoastal = state.FindStaticModifier(CProvinceModifiers.NonCoastal);
		CoastalSea = state.FindStaticModifier(CProvinceModifiers.CoastalSea);
		NoAdjacent = state.FindStaticModifier(CProvinceModifiers.NoAdjacentControlled);
		Land = state.FindStaticModifier(CProvinceModifiers.LandProvince);
		Sea = state.FindStaticModifier(CProvinceModifiers.SeaZone);
		Manpower = state.FindStaticModifier(CProvinceModifiers.Manpower);
		Nationalism = state.FindStaticModifier(CProvinceModifiers.Nationalism);
		RevoltRisk = state.FindStaticModifier(CProvinceModifiers.RevoltRisk);
		_roads = CSupplyFigures.Roads(state);
		_navalBase = CBuildingRoles.Find(state, Movement.CMovementRules.NavalBase);
		_controlChanges = state.ControlChanges;
		_roadsBuilt = state.BuiltChangesOf(_roads);
		_navalBasesBuilt = state.BuiltChangesOf(_navalBase);
		_blockades = state.BlockadeChanges;
		_provinceCount = state.Provinces.Count;
	}

	public CGameState State { get; }

	/// <summary>False for a making as a game is entered: no country's modifier is in the revolt risk.</summary>
	public bool CountriesMade { get; }

	public CModifier? Overseas { get; }
	public CModifier? NonCore { get; }
	public CModifier? Blockaded { get; }
	public CModifier? Coastal { get; }
	public CModifier? NonCoastal { get; }
	public CModifier? CoastalSea { get; }
	public CModifier? NoAdjacent { get; }
	public CModifier? Land { get; }
	public CModifier? Sea { get; }
	public CModifier? Manpower { get; }
	public CModifier? Nationalism { get; }
	public CModifier? RevoltRisk { get; }

	/// <summary>
	/// Whether each area found has an open port, by its provinces: the area is walked alone and not taken from the
	/// supply network, whose cache this must not fill while a game is being made.
	/// </summary>
	public Dictionary<int, bool> OpenPorts { get; } = new();

	/// <summary>Whether nothing this was worked out from has moved since: whether a province made now may ask it.</summary>
	public bool IsCurrent(CGameState state)
	{
		return ReferenceEquals(state, State) && CountriesMade
			&& _controlChanges == state.ControlChanges
			&& _roadsBuilt == state.BuiltChangesOf(_roads)
			&& _navalBasesBuilt == state.BuiltChangesOf(_navalBase)
			&& _blockades == state.BlockadeChanges
			&& _provinceCount == state.Provinces.Count;
	}

	/// <summary>
	/// The game's kept making where it is current, and otherwise a new one, kept: what a province made alone is made with.
	/// </summary>
	public static CProvinceMaking Kept(CGameState state)
	{
		if (state.ProvinceMaking is { } kept && kept.IsCurrent(state))
		{
			return kept;
		}
		return state.ProvinceMaking = new CProvinceMaking(state);
	}

	/// <summary>
	/// Whether the province is in the area of its controller's capital, the controller's area found once - and again where
	/// its acting capital has moved since.
	/// </summary>
	public bool IsJoined(CProvince province)
	{
		if (State.Country(province.Controller) is not { } controller)
		{
			return false;
		}
		if (!_joined.TryGetValue(controller.Tag, out (int Capital, HashSet<int> Joined) found) || found.Capital != controller.ActingCapital)
		{
			found = (controller.ActingCapital, new HashSet<int>(CResources.ProvincesJoinedToCapital(State, controller)));
			_joined[controller.Tag] = found;
		}
		return found.Joined.Contains(province.Id);
	}
}
