using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// What may be ordered of an own convoy and what the orders do: what the commands ask as they run, and what the map and
/// the windows ask before, to say why not. See <c>docs/mechanics/ownconvoys.md</c>, section 5.
/// </summary>
public static class COwnConvoyOrders
{
	/// <summary>The most ships of a kind an own convoy can be told to keep.</summary>
	public const int MostKept = 999;

	private const string SameAreaCutoff = "SUPPLY_SAME_AREA_DIST_CUTOFF";

	/// <summary>Why an own convoy of a country's may not start in a harbour, whatever its end.</summary>
	public static EOwnConvoyRefusal RefuseStart(CGameState state, CCountryTag tag, int from, bool supplies)
	{
		if (!state.Rules.Chooses(EChoice.OwnConvoys) || state.Country(tag) is not { } country)
		{
			return EOwnConvoyRefusal.NotInThisGame;
		}
		if (supplies && state.GamePlay.IsArcade)
		{
			return EOwnConvoyRefusal.Arcade;
		}
		CProvince start = state.Province(from);
		if (!CConvoyRules.IsHarbour(state, start))
		{
			return EOwnConvoyRefusal.StartNoHarbour;
		}
		if (start.Controller != tag)
		{
			return EOwnConvoyRefusal.StartNotOurs;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		if (supplies != IsHome(network, country, from))
		{
			return supplies ? EOwnConvoyRefusal.StartNotHome : EOwnConvoyRefusal.StartAtHome;
		}
		return !supplies && HasOwnFrom(state, network, country, from, except: null) ? EOwnConvoyRefusal.BlockHasOne : EOwnConvoyRefusal.None;
	}

	/// <summary>Why an own convoy of a country's may not run between two harbours: what is wrong with the start first, then with the end.</summary>
	public static EOwnConvoyRefusal Refuse(CGameState state, CCountryTag tag, int from, int to, bool supplies)
	{
		if (RefuseStart(state, tag, from, supplies) is var refused and not EOwnConvoyRefusal.None)
		{
			return refused;
		}
		CCountry country = state.Country(tag)!;
		CProvince end = state.Province(to);
		if (!CConvoyRules.IsHarbour(state, end))
		{
			return EOwnConvoyRefusal.EndNoHarbour;
		}
		if (end.Controller != tag)
		{
			return EOwnConvoyRefusal.EndNotOurs;
		}
		if (to == from)
		{
			return EOwnConvoyRefusal.EndIsStart;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		bool home = IsHome(network, country, to);
		if (!supplies)
		{
			return home ? EOwnConvoyRefusal.None : EOwnConvoyRefusal.EndNotHome;
		}
		// A harbour at home far from its depot may be fed along the coast, as in the original's own window (convoywindows.md, section 4).
		if (home && network.HopsOf(to) <= state.Defines[CConvoyRules.MilitarySection, SameAreaCutoff].Raw / CFixedPoint.Scale)
		{
			return EOwnConvoyRefusal.EndTooNearHome;
		}
		return HasOwnTo(state, country, to, except: null) ? EOwnConvoyRefusal.HarbourHasOne : EOwnConvoyRefusal.None;
	}

	/// <summary>Why a number of ships may not be kept.</summary>
	public static EOwnConvoyRefusal RefuseNumbers(int transports, int escorts)
	{
		return transports is >= CConvoy.AsNeeded and <= MostKept && escorts is >= CConvoy.AsNeeded and <= MostKept
			? EOwnConvoyRefusal.None
			: EOwnConvoyRefusal.Number;
	}

	/// <summary>Why a convoy of a country's may not be given the mark of an own one, or have it taken off.</summary>
	public static EOwnConvoyRefusal RefuseMark(CGameState state, CCountryTag tag, int id, bool own)
	{
		if (!state.Rules.Chooses(EChoice.OwnConvoys) || state.Country(tag) is not { } country)
		{
			return EOwnConvoyRefusal.NotInThisGame;
		}
		if (Find(country, id) is not { } convoy)
		{
			return EOwnConvoyRefusal.NoSuchConvoy;
		}
		if (convoy.IsTrade || convoy.IsLendLease)
		{
			return EOwnConvoyRefusal.ServesAnother;
		}
		if (!own)
		{
			return EOwnConvoyRefusal.None;
		}
		if (!convoy.IsSupply)
		{
			return HasOwnFrom(state, CSupplyNetworks.Refresh(state), country, convoy.Start, convoy)
				? EOwnConvoyRefusal.BlockHasOne : EOwnConvoyRefusal.None;
		}
		if (state.GamePlay.IsArcade)
		{
			return EOwnConvoyRefusal.Arcade;
		}
		return HasOwnTo(state, country, convoy.End, convoy) ? EOwnConvoyRefusal.HarbourHasOne : EOwnConvoyRefusal.None;
	}

	/// <summary>Why a convoy of a country's may not be told how many ships to keep.</summary>
	public static EOwnConvoyRefusal RefuseKeep(CGameState state, CCountryTag tag, int id, int transports, int escorts)
	{
		if (!state.Rules.Chooses(EChoice.OwnConvoys) || state.Country(tag) is not { } country)
		{
			return EOwnConvoyRefusal.NotInThisGame;
		}
		if (Find(country, id) is not { } convoy)
		{
			return EOwnConvoyRefusal.NoSuchConvoy;
		}
		return COwnConvoys.IsOwn(state, convoy) ? RefuseNumbers(transports, escorts) : EOwnConvoyRefusal.NotOwn;
	}

	/// <summary>
	/// Makes an own convoy between two harbours <see cref="Refuse"/> has nothing against. An automatic one between the same
	/// two becomes it. The others it stands in for - to the same harbour with supplies, out of the same block of land for
	/// resources - go at once where it can sail, and their ships come over; where no way leads there they stay, as the
	/// upkeep would make them again the same night.
	/// </summary>
	public static CConvoy Make(CGameState state, CCountry country, int from, int to, bool supplies, int transports, int escorts)
	{
		CConvoy own = country.Convoys.Find(convoy => IsAutomatic(state, convoy, supplies) && convoy.Start == from && convoy.End == to)
			?? CConvoyMaker.Create(state, country, from, to, supplies);
		own.IsOwn = true;
		own.KeepTransports = transports;
		own.KeepEscorts = escorts;
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		if (COwnConvoys.CanSail(state, network, own))
		{
			foreach (CConvoy other in country.Convoys.ToArray())
			{
				if (IsAutomatic(state, other, supplies) && COwnConvoys.StandsInFor(network, own, other))
				{
					own.Transports += other.Transports;
					own.Escorts += other.Escorts;
					other.Transports = 0;
					other.Escorts = 0;
					CConvoyMaker.Remove(country, other);
				}
			}
		}
		country.NoteConvoysChanged();
		return own;
	}

	/// <summary>A convoy of a country's by its number.</summary>
	public static CConvoy? Find(CCountry country, int id) => country.Convoys.Find(convoy => convoy.Id == id);

	private static bool IsAutomatic(CGameState state, CConvoy convoy, bool supplies) =>
		convoy.IsSupply == supplies && !convoy.IsTrade && !convoy.IsLendLease && !COwnConvoys.IsOwn(state, convoy);

	private static bool IsHome(CSupplyNetwork network, CCountry country, int province) =>
		network.AreaOf(country.ActingCapital) is { } home && network.AreaOf(province) == home;

	/// <summary>Whether an own supply convoy of the country's ends in a harbour, whether or not it can sail today.</summary>
	private static bool HasOwnTo(CGameState state, CCountry country, int to, CConvoy? except) =>
		country.Convoys.Exists(convoy => convoy != except && convoy.IsSupply && convoy.End == to && COwnConvoys.IsOwn(state, convoy));

	/// <summary>Whether an own resource convoy of the country's loads in a province's block of land, whether or not it can sail today.</summary>
	private static bool HasOwnFrom(CGameState state, CSupplyNetwork network, CCountry country, int from, CConvoy? except) =>
		network.AreaOf(from) is { } area && country.Convoys.Exists(convoy => convoy != except && !convoy.IsSupply
			&& network.AreaOf(convoy.Start) == area && COwnConvoys.IsOwn(state, convoy));
}
