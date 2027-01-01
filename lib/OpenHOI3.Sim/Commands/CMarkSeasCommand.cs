using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A country marking sea provinces for its convoys to avoid or never to enter, or taking the marks off - as many at once as
/// a box drawn on the map holds. What is no sea, or a lake, is passed over. Where a mark changes, the ways of the convoys
/// it concerns are looked for again at once. An enhanced game's with <see cref="EChoice.ConvoySeaMarks"/>; see
/// <c>docs/mechanics/ownconvoys.md</c>, sections 3 to 5.
///
/// **Who marks is part of the order**: what a player marked the AI's order passes over, and what the AI marked a player may
/// change, mark again as his or take off (section 9).
///
/// Refused without the choice, for a country that is not there, and where no province named can be marked.
/// </summary>
public sealed class CMarkSeasCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int[] _provinces;
	private readonly ESeaMark _mark;
	private readonly bool _byAi;

	/// <param name="mark"><see cref="ESeaMark.None"/> takes the marks off.</param>
	/// <param name="byAi">The AI gives it, and not a player.</param>
	public CMarkSeasCommand(CCountryTag country, IEnumerable<int> provinces, ESeaMark mark, bool byAi = false)
	{
		_country = country;
		_provinces = provinces.ToArray();
		_mark = mark;
		_byAi = byAi;
	}

	public override string ToString() => $"{_country} marks {_provinces.Length} seas: {_mark}";

	public override bool MayExecute(CGameState state)
	{
		return state.Rules.Chooses(EChoice.ConvoySeaMarks) && state.Country(_country) is not null
			&& System.Enum.IsDefined(_mark) && _provinces.Any(id => CanMark(state, id));
	}

	public override void Execute(CGameState state)
	{
		if (!MayExecute(state) || state.Country(_country) is not { } country)
		{
			return;
		}
		var marked = new HashSet<int>();
		var opened = new HashSet<int>();
		foreach (int id in _provinces)
		{
			if (!CanMark(state, id) || (_byAi && country.SeaMarksByHand.Contains(id)))
			{
				continue;
			}
			if (!_byAi && _mark != ESeaMark.None)
			{
				country.SeaMarksByHand.Add(id);
			}
			if (CSeaMarks.At(state, _country, id) == _mark)
			{
				continue;
			}
			// From never to avoid is a sea opened again.
			if (_mark == ESeaMark.None || CSeaMarks.At(state, _country, id) == ESeaMark.Never)
			{
				opened.Add(id);
			}
			if (_mark == ESeaMark.None)
			{
				country.SeaMarks.Remove(id);
				country.SeaMarksByHand.Remove(id);
			}
			else
			{
				country.SeaMarks[id] = _mark;
				marked.Add(id);
			}
		}
		if (opened.Count > 0 || marked.Count > 0)
		{
			CConvoyLookAgain.AfterMarks(state, CSupplyNetworks.Refresh(state), country, marked, opened);
		}
	}

	private static bool CanMark(CGameState state, int id)
	{
		return id > 0 && id < state.Provinces.Count && CSeaMarks.CanMark(state.Province(id));
	}
}
