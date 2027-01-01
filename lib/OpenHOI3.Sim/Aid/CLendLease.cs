using System.Linq;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Aid;

/// <summary>
/// Lend-lease between two countries: who may and by which way, beginning and ending it, and the hour's
/// look at every giving - ended where it may no longer be, and its effectiveness set where it may: 1000
/// over land, the receiver's convoy's efficiency by sea. See <c>docs/mechanics/aid.md</c>, section 3.
/// </summary>
public static class CLendLease
{
	public const string NeutralityLimitDefine = "LEND_LEASE_NEUTRALITY_LIMIT";

	/// <summary>Why lend-lease may not go from a giver to a receiver, in the original's order; none where it may.</summary>
	public enum ERefusal
	{
		None,
		InExile,
		GiverNeutrality,
		ReceiverAtPeace,
		AtWarWithEachOther,
		NoWay,
	}

	/// <summary>The first reason lend-lease may not go from the giver to the receiver, or none.</summary>
	public static ERefusal Refusal(CGameState state, CCountry giver, CCountry receiver)
	{
		if (giver.InExile || receiver.InExile)
		{
			return ERefusal.InExile;
		}
		if (giver.EffectiveNeutrality > state.Defines[Agreements.COfferRules.Section, NeutralityLimitDefine])
		{
			return ERefusal.GiverNeutrality;
		}
		if (!state.IsAtWar(receiver.Tag))
		{
			return ERefusal.ReceiverAtPeace;
		}
		if (CCountryLists.AtWar(state, giver.Tag, receiver.Tag))
		{
			return ERefusal.AtWarWithEachOther;
		}
		return Way(state, giver, receiver) == ELendLeaseRoute.Refused ? ERefusal.NoWay : ERefusal.None;
	}

	/// <summary>
	/// The way, past the refusals: over land where they are neighbours or the giver holds land beside the
	/// receiver's; at once where their capitals are on one continent; by sea where both have a harbour.
	/// </summary>
	public static ELendLeaseRoute Way(CGameState state, CCountry giver, CCountry receiver)
	{
		CCountryFacts facts = CCountryFacts.Of(state);
		if (facts.AreNeighbours(giver.Tag, receiver.Tag) || facts.AreControllerNeighbours(receiver.Tag, giver.Tag))
		{
			return ELendLeaseRoute.Neighbour;
		}
		if (giver.Capital > 0 && receiver.Capital > 0
			&& state.Province(giver.Capital).Continent is { Length: > 0 } continent
			&& continent == state.Province(receiver.Capital).Continent)
		{
			return ELendLeaseRoute.Teleport;
		}
		return facts.HasHarbour(giver.Tag) && facts.HasHarbour(receiver.Tag) ? ELendLeaseRoute.Convoy : ELendLeaseRoute.Refused;
	}

	/// <summary>Whether the giver gives the receiver lend-lease.</summary>
	public static bool Gives(CCountry giver, CCountry receiver) => giver.LendLeaseGiving.Exists(g => g.Receiver == receiver.Tag);

	/// <summary>
	/// The lend-lease a country may give as a share of its IC: nought where it gives none; else the low define and its
	/// effective neutrality's part of the way to the high one, a neutrality at the limit or more giving the low
	/// (<c>reversing/findings/FINDINGS-tradeaid.md</c>, the cap; the Lua's <c>GetMaxLendLeaseFraction</c>).
	/// </summary>
	public static CFixedPoint MaxFraction(CGameState state, CCountry country)
	{
		if (country.LendLeaseGiving.Count == 0)
		{
			return CFixedPoint.Zero;
		}
		const string section = Agreements.COfferRules.Section;
		long limit = state.Defines[section, NeutralityLimitDefine].Raw;
		if (limit == 0)
		{
			limit = 10;
		}
		long n = System.Math.Clamp(country.EffectiveNeutrality.Raw * CFixedPoint.Scale / limit, 0, CFixedPoint.Scale);
		long low = state.Defines[section, "LEND_LEASE_MAX_IC_LOW"].Raw;
		long high = state.Defines[section, "LEND_LEASE_MAX_IC_HIGH"].Raw;
		return new CFixedPoint(low + (high - low) * (CFixedPoint.Scale - n) / CFixedPoint.Scale);
	}

	/// <summary>
	/// The most IC the production screen lets the lend-lease slider hold: nought where the country gives lend-lease to
	/// nobody, else its IC times <see cref="MaxFraction"/>, to the thousandth (<c>reversing/findings/FINDINGS-lendleaseslider.md</c>,
	/// section 3.1). The game's own share is not held to it: only the screen does that.
	/// </summary>
	public static CFixedPoint SliderLimit(CGameState state, CCountry country)
	{
		return country.LendLeaseGiving.Count == 0
			? CFixedPoint.Zero
			: new CFixedPoint((long)country.TotalIc * MaxFraction(state, country).Raw);
	}

	/// <summary>Begins it: the receiver at weight 500 and effectiveness nought, and the giver among the receiver's.</summary>
	public static void Add(CCountry giver, CCountry receiver)
	{
		if (Gives(giver, receiver))
		{
			return;
		}
		giver.LendLeaseGiving.Add(new CLendLeaseGift(receiver.Tag));
		if (!receiver.LendLeaseReceived.Exists(r => r.Giver == giver.Tag))
		{
			receiver.LendLeaseReceived.Add(new CLendLeaseReceipt(giver.Tag));
		}
	}

	/// <summary>Ends it, and scraps the receiver's lend-lease convoy from the giver, its ships back in the receiver's pool.</summary>
	public static void Remove(CCountry giver, CCountry receiver)
	{
		giver.LendLeaseGiving.RemoveAll(g => g.Receiver == receiver.Tag);
		// What the giver had sent and was not yet IC comes off the receiver's income, never below nought.
		foreach (CLendLeaseReceipt receipt in receiver.LendLeaseReceived.Where(r => r.Giver == giver.Tag))
		{
			receiver.LendLeaseIncome = System.Math.Max(0, receiver.LendLeaseIncome - receipt.Amount);
		}
		receiver.LendLeaseReceived.RemoveAll(r => r.Giver == giver.Tag);
		foreach (CConvoy convoy in receiver.Convoys.Where(c => c.IsLendLease && c.LendLeaseFrom == giver.Tag).ToArray())
		{
			CConvoyMaker.Remove(receiver, convoy);
			receiver.NoteConvoysChanged();
		}
	}

	/// <summary>
	/// The hour's look, for each giver of each receiver: ended - the receiver told the giver "revoked" it -
	/// where it may no longer be; else its effectiveness, 1000 over land, the receiver's convoy's efficiency
	/// by sea, the convoy made where it has none, and nought where no convoy can be made. Where the way is not
	/// by sea - over land, at once, or none, the ending's command posted - the receiver's lend-lease convoy from
	/// the giver is scrapped at once, its ships back in his pool (<c>docs/mechanics/aid.md</c>, section 3).
	/// </summary>
	public static void RunHourly(CGameState state)
	{
		CSupplyNetwork? network = null;
		foreach (CCountry receiver in state.Countries)
		{
			foreach (CLendLeaseReceipt receipt in receiver.LendLeaseReceived.ToArray())
			{
				if (state.Country(receipt.Giver) is not { } giver
					|| giver.LendLeaseGiving.Find(g => g.Receiver == receiver.Tag) is not { } gift)
				{
					continue;
				}
				if (Refusal(state, giver, receiver) != ERefusal.None)
				{
					state.Outbox.Add(new Commands.CRemoveLendLeaseCommand(giver.Tag, receiver.Tag));
					ScrapConvoy(receiver, giver.Tag);
					continue;
				}
				if (Way(state, giver, receiver) != ELendLeaseRoute.Convoy)
				{
					gift.Effectiveness = CFixedPoint.Scale;
					ScrapConvoy(receiver, giver.Tag);
					continue;
				}
				network ??= CSupplyNetworks.Refresh(state);
				CConvoy? convoy = receiver.Convoys.Find(c => c.IsLendLease && c.LendLeaseFrom == giver.Tag);
				if (convoy is null && ConvoyEnds(state, network, giver, receiver) is (int start, int end))
				{
					convoy = CConvoyHarbours.SettleNew(state, network, receiver, CConvoyMaker.CreateLendLease(state, receiver, giver.Tag, start, end));
				}
				gift.Effectiveness = convoy is null ? 0 : CConvoyRules.Efficiency(state, convoy);
			}
		}
	}

	/// <summary>
	/// Takes the receiver's first lend-lease convoy from the giver away, as stopping the giving does, and marks his
	/// convoys changed; nothing where he has none.
	/// </summary>
	private static void ScrapConvoy(CCountry receiver, CCountryTag giver)
	{
		if (receiver.Convoys.Find(c => c.IsLendLease && c.LendLeaseFrom == giver) is { } convoy)
		{
			CConvoyMaker.Remove(receiver, convoy);
			receiver.NoteConvoysChanged();
		}
	}

	/// <summary>
	/// A lend-lease convoy's two harbours: the receiver's capital area's first, and the giver's harbour in its
	/// capital's area nearest it. None where either is wanting.
	/// </summary>
	public static (int Start, int End)? ConvoyEnds(CGameState state, CSupplyNetwork network, CCountry giver, CCountry receiver)
	{
		if (network.AreaOf(receiver.ActingCapital) is not { } home || home.Ports.Count == 0
			|| network.AreaOf(giver.ActingCapital) is not { } theirs)
		{
			return null;
		}
		int end = home.Ports[0];
		int start = CConvoyRules.NearestPort(state, giver, theirs, end);
		if (start == 0 || !CConvoyRules.IsHarbour(state, state.Province(start)) || !CConvoyRules.IsHarbour(state, state.Province(end)))
		{
			return null;
		}
		return (start, end);
	}
}
