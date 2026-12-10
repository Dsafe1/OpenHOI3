using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// What a country's unit-AI pass works out once and keeps until the pass ends (<see cref="CUnitAi.Kept"/>): figures of the
/// country's own that the pass asks again and again and cannot change, since a pass only reads the game and posts its
/// orders (<c>docs/mechanics/agents.md</c>, section 12). Made as the pass begins and dropped as it ends, so nothing that
/// happens between two passes can leave a figure stale; never saved, and a game saved and loaded makes it again the same.
/// It answers only its own pass - its country, asked on the pass's thread: another pass running beside it that asks of
/// this country works the figure out itself.
/// </summary>
public sealed class CUnitAiPassKept
{
	private readonly CCountry _country;

	private readonly int _thread = Environment.CurrentManagedThreadId;

	private long _lift = -1;

	private Dictionary<CCountryTag, bool>? _warCandidates;

	private Dictionary<CCountryTag, bool>? _frontWorthy;

	private Dictionary<(CUnit, CTerrain), (long, long, long)>? _ground;

	/// <param name="country">The country whose pass it is.</param>
	/// <param name="check">Each figure worked out again at every ask and set beside the kept one (<see cref="CGameState.CheckKept"/>).</param>
	public CUnitAiPassKept(CCountry country, bool check)
	{
		_country = country;
		Check = check;
	}

	private bool Check { get; }

	/// <summary>The kept figures of the country's pass running on this thread, or null: what an ask about it may read.</summary>
	public static CUnitAiPassKept? For(CCountry country)
	{
		return country.UnitAi.Kept is { } kept && ReferenceEquals(kept._country, country) && kept._thread == Environment.CurrentManagedThreadId
			? kept : null;
	}

	/// <summary>
	/// What all the country's transports can carry together (<see cref="CSealift.SumCapacity"/>), worked out at the pass's
	/// first ask. It moves only where a fleet is built, placed, sunk, scrapped or given away, a ship is lost from one, a
	/// unit is removed or a technology or modifier moves <c>transport_capability</c> - each a command's, a battle's or a
	/// day's work, none of them inside a unit-AI pass. A land unit going aboard or ashore moves nothing: the figure is what
	/// the ships carry, not what is left of it. Asked for every agent and every unit the land block weighs for the sea,
	/// it walked every unit and brigade of the country each time.
	/// </summary>
	public long Lift()
	{
		if (_lift < 0)
		{
			_lift = CSealift.SumCapacityNow(_country);
		}
		else if (Check && CSealift.SumCapacityNow(_country) is var now && now != _lift)
		{
			throw new InvalidOperationException($"{_country.Tag}'s lift kept for its pass {_lift}, worked out again {now}");
		}
		return _lift;
	}

	/// <summary>
	/// Whether the other is a war candidate of the country's (<see cref="CFrontWorthy.IsWarCandidate"/>), worked out at the
	/// pass's first ask about it. What it reads - the wars and their sides, alliances, factions, overlords, military access
	/// and the country's prepared wars - moves only by a declaration, a peace, a surrender, a diplomatic command or the
	/// strategy AI's step, none of them inside a unit-AI pass. The land block asks it for every neighbour of every province
	/// it weighs for every unit.
	/// </summary>
	public bool WarCandidate(CGameState state, CCountryTag other)
	{
		return Answer(ref _warCandidates, state, other, CFrontWorthy.IsWarCandidateNow, "war candidate");
	}

	/// <summary>
	/// Whether the other is a front-worthy enemy of the country's (<see cref="CFrontWorthy.Is"/>), worked out at the pass's
	/// first ask about it: the war candidate's reading, and besides the other's overlord, the country's own overlord's
	/// alliances, its faction and the other's, its alignment and Germany's land - none of which a unit-AI pass moves.
	/// </summary>
	public bool FrontWorthy(CGameState state, CCountryTag other)
	{
		return Answer(ref _frontWorthy, state, other, CFrontWorthy.IsNow, "front-worthy enemy");
	}

	/// <summary>
	/// A unit's attack, movement and defence on a ground (<see cref="CUnitRatings.Ground"/>), worked out at the pass's first
	/// ask about that unit and ground: its brigades' terrain figures, which move only by research, an upgrade, a brigade
	/// added, lost or changed - none of them inside a unit-AI pass. The line's fill rates every unit it weighs for every
	/// position, and each rating read every brigade's figures three times over.
	/// </summary>
	public (long Attack, long Movement, long Defence) Ground(CUnit unit, CTerrain terrain)
	{
		_ground ??= new Dictionary<(CUnit, CTerrain), (long, long, long)>();
		if (!_ground.TryGetValue((unit, terrain), out (long, long, long) kept))
		{
			kept = CUnitRatings.Ground(unit, terrain);
			_ground[(unit, terrain)] = kept;
		}
		else if (Check && CUnitRatings.Ground(unit, terrain) != kept)
		{
			throw new InvalidOperationException($"{_country.Tag}'s {unit.Name}#{unit.Id} on {terrain.Name} kept for its pass as {kept}, worked out again otherwise");
		}
		return kept;
	}

	private bool Answer(ref Dictionary<CCountryTag, bool>? answers, CGameState state, CCountryTag other,
		Func<CGameState, CCountry, CCountryTag, bool> now, string what)
	{
		answers ??= new Dictionary<CCountryTag, bool>();
		if (!answers.TryGetValue(other, out bool kept))
		{
			kept = now(state, _country, other);
			answers[other] = kept;
		}
		else if (Check && now(state, _country, other) != kept)
		{
			throw new InvalidOperationException($"{_country.Tag}'s {what} {other} kept for its pass as {kept}, worked out again otherwise");
		}
		return kept;
	}
}
