using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Diplomacy;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// The playthrough record's pacts and what a war's end gave (<c>docs/mechanics/playthrough.md</c>, sections 2 and 3): every
/// pact between two countries the game holds (<see cref="EPact"/>), set beside the hour before at each hour's look - so that
/// whatever made or ended one, an offer, a script's effect, a declaration of war, an annexation or a puppet made, it is told
/// at the hour it happened in - and, told by the game as it happens, each war goal enforced at a capitulation, each peace
/// accepted and each government going into exile or coming home. Reads the game and changes nothing.
/// </summary>
public sealed class CPlaythroughPacts
{
	private readonly CPlaythroughTable _pact, _warGoal, _peace, _exile;
	private readonly CPlaythroughTable _provinceOwner, _annexed;
	private readonly Func<string?, int> _text;

	/// <summary>A pact: its kind and its two countries, by their tags.</summary>
	public readonly record struct CKey(EPact Kind, string Country, string Other);

	/// <summary>Each pact the last look saw, with its own start where the game keeps one (0 where it does not).</summary>
	private Dictionary<CKey, int> _pacts = new();
	private Dictionary<CKey, int> _pactsNow = new();
	private bool _begun;

	/// <summary>A pact standing as the record began keeping pacts, told then: <c>made</c> 2.</summary>
	public const int Standing = 2;

	/// <summary>
	/// The hour from which the record keeps pacts and what wars' ends gave - its first look, a new game's start or the load
	/// of a save recorded before they were kept - or -1 where it has not begun to. Kept in the save
	/// (<c>pacts_kept</c>): a record with no pact standing as it began has an empty table and still keeps them.
	/// </summary>
	public long KeptFrom { get; private set; } = -1;

	/// <summary>A save's hour from which pacts are kept (<see cref="KeptFrom"/>), -1 where it kept none.</summary>
	public void Reopen(long keptFrom) => KeptFrom = keptFrom;

	/// <summary>
	/// The hour pacts were kept from, as a save written before it kept the hour shows it: its first pact told standing,
	/// else - where it holds a row of pacts or wars' ends - the record's first hour, else -1, a save that kept none.
	/// </summary>
	public long KeptFromRows(long recordBegan)
	{
		for (int row = 0; row < _pact.Count; row++)
		{
			if (_pact[row, _pact.ColumnOf("made")] == Standing)
			{
				return _pact.Hours[row];
			}
		}
		return _pact.Count == 0 && _warGoal.Count == 0 && _peace.Count == 0 && _exile.Count == 0 ? -1 : recordBegan;
	}

	public CPlaythroughPacts(Func<string, string, CPlaythroughTable> table, Func<string?, int> text, CPlaythroughTable provinceOwner,
		CPlaythroughTable annexed)
	{
		_text = text;
		_provinceOwner = provinceOwner;
		_annexed = annexed;
		// made: 1 made, 0 ended, 2 standing as the record began keeping pacts; since: the pact's own start as the game keeps
		// it, an hour - an alliance's, a guarantee's, a NAP's, an embargo's, an influence's, an alignment's and a trade route's
		// (the first of a pair's) - 0 where it keeps none.
		_pact = table("pact", "*$country *$other pact made since");
		// A war goal enforced at a capitulation (CWarGoalEnforcement.Enforce): unasked 1 where the capitulation made it up
		// (a conquer of the victor's where none passed, a puppet of a vassal's); peace 1 where the actor made peace by it;
		// annexed, exiled, puppet what it did to the country; provinces the changes of owner of the country's provinces
		// while it was enforced (province_owner, the same hour); region and third where the goal names them.
		_warGoal = table("war_goal", "*war *$actor *$country $type unasked peace annexed exiled puppet provinces $region *$third");
		// A peace accepted (CPeace.Apply): who offered it, who accepted, and the provinces that changed owner by it.
		_peace = table("peace", "*war *$actor *$recipient provinces");
		// A government going into exile (1) or coming home (0) (CExile.Enter, CExile.Leave).
		_exile = table("exile", "*$country entered");
	}

	/// <summary>Forgets everything, as the record does as a save is loaded.</summary>
	public void Clear()
	{
		_pacts.Clear();
		_pactsNow.Clear();
		_begun = false;
		KeptFrom = -1;
	}

	// ---- Pacts, at each hour's look ------------------------------------------------------------------------------------

	/// <summary>
	/// The first look: the pacts standing now set aside - and told as standing (<see cref="Standing"/>) where the record has
	/// not begun keeping them, a new game's or a save's recorded before pacts were kept - then a save's open hour set back
	/// over them.
	/// </summary>
	public void Begin(CGameState state, CPlaythroughOpenHour? open)
	{
		Look(state, _pacts);
		if (KeptFrom < 0)
		{
			long hour = state.TotalHours;
			KeptFrom = hour;
			foreach ((CKey key, int since) in Ordered(_pacts))
			{
				_pact.Add(hour, _text(key.Country), _text(key.Other), (int)key.Kind, Standing, since);
			}
		}
		if (open is not null)
		{
			foreach ((EPact kind, string country, string other, bool seen, int since) in open.Pacts)
			{
				var key = new CKey(kind, country, other);
				if (seen)
				{
					_pacts[key] = since;
				}
				else
				{
					_pacts.Remove(key);
				}
			}
		}
		_begun = true;
	}

	/// <summary>Each hour, after the hour's passes: the pacts ended and made since the last look, in a fixed order.</summary>
	public void Hour(CGameState state)
	{
		Look(state, _pactsNow);
		long hour = state.TotalHours;
		if (!Same(_pacts, _pactsNow))
		{
			foreach ((CKey key, int since) in Ordered(_pacts.Where(pair => !_pactsNow.ContainsKey(pair.Key))))
			{
				_pact.Add(hour, _text(key.Country), _text(key.Other), (int)key.Kind, 0, since);
			}
			foreach ((CKey key, int since) in Ordered(_pactsNow.Where(pair => !_pacts.ContainsKey(pair.Key))))
			{
				_pact.Add(hour, _text(key.Country), _text(key.Other), (int)key.Kind, 1, since);
			}
		}
		(_pacts, _pactsNow) = (_pactsNow, _pacts);
		// Nothing kept between hours but the last look: a game loaded holds the same.
		_pactsNow.Clear();
	}

	/// <summary>
	/// What the next hour's look will set beside the game where it is other now (<see cref="CPlaythroughOpenHour.Pacts"/>):
	/// each pact the last look saw that is gone, and each standing now it did not see.
	/// </summary>
	public void Open(CGameState state, CPlaythroughOpenHour open)
	{
		if (!_begun)
		{
			return;
		}
		var now = new Dictionary<CKey, int>();
		Look(state, now);
		foreach ((CKey key, int since) in Ordered(_pacts.Where(pair => !now.ContainsKey(pair.Key))))
		{
			open.Pacts.Add((key.Kind, key.Country, key.Other, true, since));
		}
		foreach ((CKey key, int since) in Ordered(now.Where(pair => !_pacts.ContainsKey(pair.Key))))
		{
			open.Pacts.Add((key.Kind, key.Country, key.Other, false, since));
		}
	}

	private static bool Same(Dictionary<CKey, int> a, Dictionary<CKey, int> b) => a.Count == b.Count && a.Keys.All(b.ContainsKey);

	/// <summary>By kind, then the two tags, ordinal: the order rows are told in, the same after a load as before it.</summary>
	private static IEnumerable<KeyValuePair<CKey, int>> Ordered(IEnumerable<KeyValuePair<CKey, int>> pacts) => pacts
		.OrderBy(pair => pair.Key.Kind).ThenBy(pair => pair.Key.Country, StringComparer.Ordinal).ThenBy(pair => pair.Key.Other, StringComparer.Ordinal);

	/// <summary>What the hour's look reads, folded into <paramref name="print"/> (<see cref="CPlaythrough"/>'s check of the look read aside).</summary>
	internal static void Print(CGameState state, ref HashCode print)
	{
		var now = new Dictionary<CKey, int>();
		Look(state, now);
		foreach ((CKey key, int since) in now)
		{
			print.Add(key);
			print.Add(since);
		}
	}

	/// <summary>Every pact the game holds now. An alliance's and a NAP's two in tag order, as neither is the one that holds it.</summary>
	private static void Look(CGameState state, Dictionary<CKey, int> into)
	{
		into.Clear();
		void Add(EPact kind, CCountryTag country, CCountryTag other, long? since)
		{
			var key = new CKey(kind, country.Value, other.Value);
			if (!into.ContainsKey(key))
			{
				into[key] = since is { } hour ? (int)Math.Clamp(hour, 0, int.MaxValue) : 0;
			}
		}
		void Both(EPact kind, CCountryTag a, CCountryTag b, long since)
		{
			if (string.CompareOrdinal(a.Value, b.Value) <= 0)
			{
				Add(kind, a, b, since);
			}
			else
			{
				Add(kind, b, a, since);
			}
		}
		foreach (CAlliance alliance in state.Alliances)
		{
			Both(EPact.Alliance, alliance.First, alliance.Second, alliance.Start);
		}
		foreach (Agreements.CNap nap in state.Naps)
		{
			Both(EPact.NonAggression, nap.First, nap.Second, nap.Start);
		}
		foreach (CGuarantee guarantee in state.Guarantees)
		{
			Add(EPact.Guarantee, guarantee.Guarantor, guarantee.Guaranteed, guarantee.Start);
		}
		foreach (Agreements.CEmbargo embargo in state.Embargoes)
		{
			Add(EPact.Embargo, embargo.First, embargo.Second, embargo.Start);
		}
		foreach (Agreements.CInfluence influence in state.Influences)
		{
			Add(EPact.Influence, influence.Influencer, influence.Influenced, influence.Start);
		}
		foreach (Agreements.CAlign align in state.Aligns)
		{
			Add(EPact.Align, align.Aligner, align.Leader, align.Start);
		}
		foreach (Trade.CTradeRoute route in state.TradeRoutes)
		{
			Add(EPact.Trade, route.From, route.To, route.Start);
		}
		foreach (CCountry country in state.Countries)
		{
			foreach (Aid.CLendLeaseGift gift in country.LendLeaseGiving)
			{
				Add(EPact.LendLease, country.Tag, gift.Receiver, null);
			}
			foreach ((CCountry receiver, _) in country.TechnologyShares)
			{
				Add(EPact.TechnologySharing, country.Tag, receiver.Tag, null);
			}
			foreach (CDiplomacyStatus status in country.Diplomacy)
			{
				if (status.HasMilitaryAccess && status.Other != country.Tag)
				{
					Add(EPact.MilitaryAccess, country.Tag, status.Other, null);
				}
				if (status.AllowDebts && status.Other != country.Tag)
				{
					Add(EPact.Debt, country.Tag, status.Other, null);
				}
			}
		}
	}

	// ---- What a war's end gave, told by the game ------------------------------------------------------------------------

	/// <summary>
	/// Told by <see cref="CWarGoalEnforcement.Enforce"/> before a goal is enforced: what the row will set beside the game
	/// after - the war, whether the goal is the war's own, the country's exile and overlord, and the record's rows so far.
	/// Null where the game does not record.
	/// </summary>
	public (int War, bool Unasked, bool InExile, CCountryTag? Overlord, int Owners, int Annexed)? Enforcing(CGameState state, CWarGoal goal)
	{
		if (!_begun || !CPlaythrough.IsRecording(state) || state.Country(goal.Recipient) is not { } country)
		{
			return null;
		}
		CWar? war = CWarSides.Between(state, goal.Actor, goal.Recipient);
		bool own = war is not null && war.GoalsOf(goal.Actor).Contains(goal);
		return (war is null ? 0 : state.Wars.IndexOf(war) + 1, !own, country.InExile, country.Overlord, _provinceOwner.Count, _annexed.Count);
	}

	/// <summary>Told by <see cref="CWarGoalEnforcement.Enforce"/> after: the goal's row (<c>war_goal</c>).</summary>
	public void Enforced(CGameState state, CWarGoal goal, (int War, bool Unasked, bool InExile, CCountryTag? Overlord, int Owners, int Annexed)? before,
		bool madePeace)
	{
		if (before is not { } was || state.Country(goal.Recipient) is not { } country)
		{
			return;
		}
		int code = _text(goal.Recipient.Value);
		bool annexed = false;
		for (int row = was.Annexed; row < _annexed.Count; row++)
		{
			annexed |= _annexed[row, _annexed.ColumnOf("country")] == code;
		}
		int provinces = 0;
		for (int row = was.Owners; row < _provinceOwner.Count; row++)
		{
			provinces += _provinceOwner[row, _provinceOwner.ColumnOf("from")] == code ? 1 : 0;
		}
		bool exiled = country.InExile && !was.InExile;
		bool puppet = country.Overlord == goal.Actor && was.Overlord != goal.Actor;
		_warGoal.Add(state.TotalHours, was.War, _text(goal.Actor.Value), code, _text(goal.Type.Name), was.Unasked ? 1 : 0, madePeace ? 1 : 0,
			annexed ? 1 : 0, exiled ? 1 : 0, puppet ? 1 : 0, provinces, _text(goal.Region?.Name), _text(goal.Country?.Value));
	}

	/// <summary>Told by <see cref="CPeace.Apply"/> as an accepted peace begins: the rows of changes of owner so far, or -1.</summary>
	public int PeaceMaking(CGameState state) => _begun && CPlaythrough.IsRecording(state) ? _provinceOwner.Count : -1;

	/// <summary>Told by <see cref="CPeace.Apply"/> once an accepted peace is made: its row (<c>peace</c>).</summary>
	public void PeaceMade(CGameState state, CWar war, CCountryTag actor, CCountryTag recipient, int owners)
	{
		if (owners < 0)
		{
			return;
		}
		_peace.Add(state.TotalHours, state.Wars.IndexOf(war) + 1, _text(actor.Value), _text(recipient.Value), _provinceOwner.Count - owners);
	}

	/// <summary>Told by <see cref="CExile.Enter"/> and <see cref="CExile.Leave"/> as a government goes into exile or comes home.</summary>
	public void Exiled(CGameState state, CCountry country, bool entered)
	{
		if (_begun && CPlaythrough.IsRecording(state))
		{
			_exile.Add(state.TotalHours, _text(country.Tag.Value), entered ? 1 : 0);
		}
	}
}
