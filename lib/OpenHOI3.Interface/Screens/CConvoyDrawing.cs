using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The steps of a convoy drawn on the map, with no map: which harbours are lit, what a click on one does and what would
/// become of the convoy. The start says which kind it is, so nobody is asked: one from a harbour at home takes supplies
/// and fuel out, one from any other brings home what the land there yields. See <c>docs/mechanics/ownconvoys.md</c>,
/// section 7.
/// </summary>
public sealed class CConvoyDrawing
{
	/// <summary>The danger the AI goes round, in the <c>military</c> defines: the map's word for a sea is measured by it too.</summary>
	public const string AvoidDefine = "OPENHOI_CONVOY_AI_AVOID";

	private const int AvoidFigure = 300;

	private readonly CGameState _state;
	private readonly CCountryTag _country;
	private readonly Dictionary<int, bool> _lit = new();
	private Dictionary<int, int> _danger = new();

	public CConvoyDrawing(CGameState state, CCountryTag country)
	{
		_state = state;
		_country = country;
		Seas = new CSeaMarking(state, country);
	}

	/// <summary>The marking of seas, which the same tool does.</summary>
	public CSeaMarking Seas { get; }

	public EConvoyDrawing Stage { get; private set; }

	/// <summary>The harbour chosen to start from, or 0.</summary>
	public int Start { get; private set; }

	/// <summary>The number of the convoy shown.</summary>
	public int ShownId { get; private set; }

	/// <summary>The harbours a click may take now, each with whether the convoy carries supplies out or resources home.</summary>
	public IReadOnlyDictionary<int, bool> Lit => _lit;

	/// <summary>Whether the country may draw convoys in this game at all.</summary>
	public static bool IsOffered(CGameState state) => state.Rules.Chooses(EChoice.OwnConvoys);

	/// <summary>Whether the country has anything to do in the convoy map mode, and so has the mode.</summary>
	public static bool HasMode(CGameState state) => IsOffered(state) || CSeaMarking.IsOffered(state);

	/// <summary>The map mode entered, or a tool put down in it.</summary>
	public void Browse()
	{
		Stage = HasMode(_state) ? EConvoyDrawing.Browse : EConvoyDrawing.Off;
		Start = 0;
		Refresh();
	}

	/// <summary>Convoys to be taken away.</summary>
	public void BeginRemove()
	{
		Stage = EConvoyDrawing.Remove;
		Start = 0;
		Refresh();
	}

	/// <summary>The first harbour asked for.</summary>
	public void Begin()
	{
		Stage = EConvoyDrawing.PickStart;
		Start = 0;
		Refresh();
	}

	/// <summary>A convoy of the list shown on the map.</summary>
	public void Show(CConvoy convoy)
	{
		Stage = EConvoyDrawing.Shown;
		ShownId = convoy.Id;
		Start = 0;
		Refresh();
	}

	/// <summary>The brushes taken out.</summary>
	public void BeginSeas()
	{
		Stage = EConvoyDrawing.Seas;
		Start = 0;
		Refresh();
	}

	public void End()
	{
		Stage = EConvoyDrawing.Off;
		Start = 0;
		_lit.Clear();
	}

	/// <summary>A step back: the start let go, or with none the tool put down.</summary>
	public void Back()
	{
		if (Stage == EConvoyDrawing.PickEnd)
		{
			Begin();
			return;
		}
		Browse();
	}

	/// <summary>
	/// What is lit worked out again, as the game goes on under the tool: a start lost is asked for again, and a convoy
	/// shown that is there no more lets the tool go.
	/// </summary>
	public void Refresh()
	{
		_lit.Clear();
		if (Stage == EConvoyDrawing.Off)
		{
			return;
		}
		if (_state.Country(_country) is not { } country || !HasMode(_state))
		{
			End();
			return;
		}
		if (Stage == EConvoyDrawing.Shown && Shown is null
			|| Stage == EConvoyDrawing.Seas && !CSeaMarking.IsOffered(_state)
			|| Stage is EConvoyDrawing.PickStart or EConvoyDrawing.PickEnd or EConvoyDrawing.Remove && !IsOffered(_state))
		{
			Stage = EConvoyDrawing.Browse;
			Start = 0;
		}
		Look(country);
		if (Stage is not (EConvoyDrawing.PickStart or EConvoyDrawing.PickEnd))
		{
			return;
		}
		if (Stage == EConvoyDrawing.PickEnd && StartAt(Start).Refusal != EOwnConvoyRefusal.None)
		{
			Stage = EConvoyDrawing.PickStart;
			Start = 0;
		}
		bool supplies = Stage == EConvoyDrawing.PickEnd && StartAt(Start).Supplies;
		foreach (CProvince province in _state.Provinces)
		{
			if (province.Controller != _country || province.PortSea == 0)
			{
				continue;
			}
			if (Stage == EConvoyDrawing.PickStart)
			{
				(bool kind, EOwnConvoyRefusal refusal) = StartAt(province.Id);
				if (refusal == EOwnConvoyRefusal.None)
				{
					_lit[province.Id] = kind;
				}
			}
			else if (COwnConvoyOrders.Refuse(_state, _country, Start, province.Id, supplies) == EOwnConvoyRefusal.None)
			{
				_lit[province.Id] = supplies;
			}
		}
	}

	/// <summary>The convoy shown, or null.</summary>
	public CConvoy? Shown => Stage == EConvoyDrawing.Shown && _state.Country(_country) is { } country ? COwnConvoyOrders.Find(country, ShownId) : null;

	/// <summary>Whether the automatic upkeep sees to a convoy's kind in its owner's country.</summary>
	public static bool IsSeenTo(CGameState state, CConvoy convoy) =>
		state.Country(convoy.Owner) is { } owner && (convoy.IsSupply ? owner.AutoSupplyConvoys : owner.AutoResourceConvoys);

	/// <summary>
	/// Whether the player may take a convoy away: his own, and with the automatic upkeep of its kind off any he made in the
	/// original's window. One the upkeep made would be made again the same night.
	/// </summary>
	public static EConvoyRemoval MayRemove(CGameState state, CConvoy convoy) =>
		convoy.IsTrade || convoy.IsLendLease ? EConvoyRemoval.Anothers
		: COwnConvoys.IsOwn(state, convoy) || !IsSeenTo(state, convoy) ? EConvoyRemoval.May : EConvoyRemoval.Automatic;

	/// <summary>The convoys a click may take now: those that may be taken away while that is the tool, otherwise every one.</summary>
	public List<CConvoy> Pickable => Stage is not (EConvoyDrawing.Browse or EConvoyDrawing.Shown or EConvoyDrawing.Remove)
		|| _state.Country(_country) is not { } country ? new List<CConvoy>()
		: country.Convoys.Where(convoy => Stage != EConvoyDrawing.Remove || MayRemove(_state, convoy) == EConvoyRemoval.May).ToList();

	/// <summary>The end of a convoy that is not at home, which tells it from the others: where supplies go to or resources come from.</summary>
	public static int FarEnd(CConvoy convoy) => convoy.IsSupply ? convoy.End : convoy.Start;

	/// <summary>The order that takes a convoy away, or null where it may not be.</summary>
	public CCommand? Remove(int id) => _state.Country(_country) is { } country && COwnConvoyOrders.Find(country, id) is { } convoy
		&& MayRemove(_state, convoy) == EConvoyRemoval.May ? new CCancelConvoyCommand(_country, id) : null;

	/// <summary>What a convoy from a harbour carries, and why none may start there.</summary>
	public (bool Supplies, EOwnConvoyRefusal Refusal) StartAt(int province)
	{
		EOwnConvoyRefusal supplies = COwnConvoyOrders.RefuseStart(_state, _country, province, supplies: true);
		if (supplies is not (EOwnConvoyRefusal.StartNotHome or EOwnConvoyRefusal.Arcade))
		{
			return (true, supplies);
		}
		// Out of the home block, or a game with no supply convoys: resources, unless the harbour is at home after all.
		EOwnConvoyRefusal resources = COwnConvoyOrders.RefuseStart(_state, _country, province, supplies: false);
		return resources == EOwnConvoyRefusal.StartAtHome ? (true, supplies) : (false, resources);
	}

	/// <summary>
	/// The harbour meant by a province pointed at: itself, or for a sea the one lit harbour that opens onto it. 0 for
	/// none.
	/// </summary>
	public int HarbourAt(int province)
	{
		if (province <= 0 || province >= _state.Provinces.Count)
		{
			return 0;
		}
		CProvince here = _state.Province(province);
		if (!here.IsSea)
		{
			return here.PortSea != 0 ? province : 0;
		}
		int only = 0;
		foreach (int port in _lit.Keys)
		{
			if (_state.Province(port).PortSea == province)
			{
				if (only != 0)
				{
					return 0;
				}
				only = port;
			}
		}
		return only;
	}

	/// <summary>
	/// A click on a harbour: the start taken, or with one taken the order that makes the convoy, after which the next
	/// one's start is asked for. Null where there is nothing to order; a harbour that is refused changes nothing.
	/// </summary>
	public CCommand? Click(int harbour)
	{
		if (Stage == EConvoyDrawing.PickStart && _lit.ContainsKey(harbour))
		{
			Stage = EConvoyDrawing.PickEnd;
			Start = harbour;
			Refresh();
			return null;
		}
		if (Stage != EConvoyDrawing.PickEnd || LookAt(harbour) is not { MayMake: true } look)
		{
			return null;
		}
		var command = new COwnConvoyCommand(_country, look.From, look.To, look.Supplies);
		Begin();
		return command;
	}

	/// <summary>What the convoy from the start taken to a harbour would be.</summary>
	public CConvoyLook LookAt(int to)
	{
		bool supplies = StartAt(Start).Supplies;
		EOwnConvoyRefusal refusal = COwnConvoyOrders.Refuse(_state, _country, Start, to, supplies);
		if (refusal != EOwnConvoyRefusal.None || _state.Country(_country) is not { } country)
		{
			return new CConvoyLook { From = Start, To = to, Supplies = supplies, Refusal = refusal };
		}
		// A convoy the game never sees, for the same rules to reckon with that it will.
		CConvoy thought = Thought(Start, to, supplies);
		if (CConvoyWays.Find(_state, Start, to, _country) is not { } path)
		{
			return new CConvoyLook { From = Start, To = to, Supplies = supplies };
		}
		thought.Path.AddRange(path);
		thought.Transports = CConvoyRules.DesiredTransports(_state, thought);
		int avoided = 0;
		int dangerous = 0;
		var worst = EConvoyDanger.None;
		foreach (int id in path)
		{
			avoided += CSeaMarks.At(_state, _country, id) == ESeaMark.Avoid ? 1 : 0;
			EConvoyDanger danger = DangerAt(id);
			dangerous += danger == EConvoyDanger.None ? 0 : 1;
			worst = danger > worst ? danger : worst;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(_state);
		return new CConvoyLook
		{
			From = Start,
			To = to,
			Supplies = supplies,
			Path = path,
			Needed = thought.Transports,
			Escorts = CConvoyRules.DesiredEscorts(_state, thought),
			Lands = new CFixedPoint(CConvoyRules.PortCapacity(_state, _state.Province(to))),
			Avoided = avoided,
			Dangerous = dangerous,
			Danger = worst,
			Replaces = country.Convoys.Find(convoy => !convoy.IsTrade && !convoy.IsLendLease && !COwnConvoys.IsOwn(_state, convoy)
				&& COwnConvoys.StandsInFor(network, thought, convoy)),
		};
	}

	/// <summary>The danger known today, and whether a sea is darkened for it at all: none is in peace.</summary>
	private void Look(CCountry country)
	{
		_danger = CConvoyDanger.Known(_state, country);
		_nearHarbours = CConvoyDanger.AroundEnemyPorts(_state, country);
		AnyDanger = _danger.Keys.Any(sea => DangerAt(sea) != EConvoyDanger.None);
	}

	private Dictionary<int, int> _nearHarbours = new();

	public bool AnyDanger { get; private set; }

	/// <summary>What makes a sea dangerous: an enemy's harbour near, and ships lost or an enemy fleet seen there or beside it.</summary>
	public (bool Harbour, bool Met) DangerFrom(int province) => DangerAt(province) == EConvoyDanger.None ? (false, false)
		: (_nearHarbours.ContainsKey(province), _state.Country(_country)?.ConvoyDanger.ContainsKey(province) == true);

	/// <summary>How dangerous a sea is known to be.</summary>
	public EConvoyDanger DangerAt(int province)
	{
		int danger = _danger.GetValueOrDefault(province);
		int high = _state.Defines.Has(CConvoyRules.MilitarySection, AvoidDefine)
			? (int)(_state.Defines[CConvoyRules.MilitarySection, AvoidDefine].Raw / CFixedPoint.Scale) : AvoidFigure;
		return danger <= 0 || danger * 2 < high ? EConvoyDanger.None : danger < high ? EConvoyDanger.Some : EConvoyDanger.High;
	}

	/// <summary>What the block of land a harbour stands on yields in a day: what a convoy from it has to bring.</summary>
	public CGoodsPool YieldAt(int harbour)
	{
		var yield = new CGoodsPool();
		if (CSupplyNetworks.Refresh(_state).AreaOf(harbour) is { } area)
		{
			foreach (int id in area.Provinces)
			{
				yield.Add(_state.Province(id).CurrentProducing);
			}
		}
		return yield;
	}

	private CConvoy Thought(int from, int to, bool supplies)
	{
		var convoy = new CConvoy { Id = 0, Owner = _country, Start = from, End = to };
		convoy.Carries[(int)EGoods.Supplies] = supplies;
		convoy.Carries[(int)EGoods.Fuel] = supplies;
		convoy.Carries[(int)EGoods.Metal] = !supplies;
		return convoy;
	}
}
