using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// What marking seas as never to be entered would do, asked before it is done: the convoys of a country that sail today
/// and would find no way any more from any harbour they may use, and those that would sail between others instead. It asks
/// what the command will ask (<see cref="CConvoyHarbours"/>) and changes nothing. See <c>docs/mechanics/ownconvoys.md</c>,
/// section 7.
/// </summary>
public static class CSeaMarkLook
{
	/// <summary>The convoys that would stop, and those that would have another harbour, each in the order of the country's list.</summary>
	public static (List<CConvoy> Stopped, List<CConvoy> Elsewhere) Of(CGameState state, CCountry country, IEnumerable<int> seas)
	{
		var marks = CSeaMarks.Of(state, country.Tag) is { } made
			? new SortedDictionary<int, ESeaMark>(made) : new SortedDictionary<int, ESeaMark>();
		var added = new HashSet<int>();
		foreach (int sea in seas)
		{
			if (marks.GetValueOrDefault(sea) != ESeaMark.Never)
			{
				marks[sea] = ESeaMark.Never;
				added.Add(sea);
			}
		}
		var stopped = new List<CConvoy>();
		var elsewhere = new List<CConvoy>();
		if (added.Count == 0)
		{
			return (stopped, elsewhere);
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		foreach (CConvoy convoy in country.Convoys)
		{
			// One whose way does not go there keeps it, and one that stands still already is not stopped by this.
			if (!convoy.Path.Exists(added.Contains)
				&& !CSeaMarks.ClosesHarbour(state, marks, convoy.Start) && !CSeaMarks.ClosesHarbour(state, marks, convoy.End)
				|| !COwnConvoys.CanSail(state, network, convoy))
			{
				continue;
			}
			(int start, int end, List<int>? way) = CConvoyHarbours.By(state, network, country, convoy, marks);
			if (way is null)
			{
				stopped.Add(convoy);
			}
			else if (start != convoy.Start || end != convoy.End)
			{
				elsewhere.Add(convoy);
			}
		}
		return (stopped, elsewhere);
	}
}
