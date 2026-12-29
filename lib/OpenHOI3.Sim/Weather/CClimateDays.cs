using System;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Weather;

/// <summary>
/// Every province's <see cref="CClimateDay"/>, kept from the first hour of a day that asks for it to the day's end, and
/// the weather defines with them. All are let go of when the day, a define, a rule or the seed changes, so what is kept is
/// what would be worked out again; nothing here is a part of the game, saved or hashed (<c>docs/performance.md</c>,
/// section 34).
/// </summary>
public sealed class CClimateDays
{
	private int _making;
	private bool _known;
	private int _day;
	private int _definesVersion;
	private int _rulesChanges;
	private uint _seed;
	private CWeatherDefines _defines;

	/// <summary>The weather defines, as <see cref="Begin"/> last found them.</summary>
	public ref readonly CWeatherDefines Defines => ref _defines;

	/// <summary>
	/// Before a pass, and from one thread: what is kept let go of where anything it is made from has changed since.
	/// </summary>
	public void Begin(CGameState state)
	{
		int day = state.Date.DayNumber;
		if (_known && day == _day && _definesVersion == state.Defines.Version && _rulesChanges == state.Rules.Changes
			&& _seed == state.Seed)
		{
			return;
		}
		_day = day;
		_definesVersion = state.Defines.Version;
		_rulesChanges = state.Rules.Changes;
		_seed = state.Seed;
		_defines = CWeatherDefines.Of(state);
		_known = true;
		_making++;
	}

	/// <summary>What the climates themselves are made of has changed: the next pass works everything out again.</summary>
	public void Forget() => _known = false;

	/// <summary>
	/// The province's day, worked out where it is not kept. Provinces may be asked for on several threads at once, each
	/// by one of them.
	/// </summary>
	public ref readonly CClimateDay Of(CGameState state, CProvince province)
	{
		CClimateDayKept kept = province.ClimateDay ??= new CClimateDayKept();
		if (kept.Making != _making || !ReferenceEquals(kept.By, this))
		{
			kept.Day = CClimateDay.Of(state, province, _defines);
			kept.By = this;
			kept.Making = _making;
		}
		else if (state.CheckKept && kept.Day != CClimateDay.Of(state, province, _defines))
		{
			throw new InvalidOperationException($"the climate's day kept for province {province.Id} is no longer what it is made from");
		}
		return ref kept.Day;
	}
}
