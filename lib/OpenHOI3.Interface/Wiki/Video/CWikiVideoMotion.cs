using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// Every division's legs over a video of the war, worked out once for the film (<c>docs/mechanics/video.md</c>, section 4,
/// <i>Moving</i>): each move the record tells (<c>unit_moved</c>) from the province it was in to the one it arrived in,
/// with the hour it set out - the record's (<c>unit_set_out</c>) where it keeps it, else estimated as the later of its
/// arrival before and <see cref="EstimateHours"/> before this arrival - and how the counter goes (<see cref="EWikiVideoLeg"/>).
/// Read from the record and the map alone.
/// </summary>
public sealed class CWikiVideoMotion
{
	/// <summary>
	/// A leg's setting out where the record does not keep it: this many hours before its arrival, or its arrival before
	/// where that is later. Measured on the base game's record of September to December 1939, which keeps it: the estimate
	/// exact for 82% of the glides it sets out as the record has them, and within 28 hours for 89%.
	/// </summary>
	public const int EstimateHours = 96;

	/// <summary>
	/// A move between land provinces that do not touch - a strategic redeployment passing several in an hour, which the
	/// record sees only the ends of - is a <b>hop</b> where the two stand at most <see cref="HopReach"/> apart: glided fast,
	/// over this many hours before its arrival (or from its arrival before, where that is later). Farther, it is jumped.
	/// </summary>
	public const int HopHours = 2;

	/// <summary>The farthest apart, in map pixels, the unit points of a hop's two provinces stand (<see cref="HopHours"/>).</summary>
	public const double HopReach = 120;

	/// <summary>The legs a film's last frame may still be on: those arriving this long after it are kept too.</summary>
	private const long After = 31 * 24;

	private static readonly IReadOnlyList<CWikiVideoLeg> None = Array.Empty<CWikiVideoLeg>();

	private readonly Dictionary<int, List<CWikiVideoLeg>> _legs = new();

	/// <summary>The first hour the record keeps a land unit's setting out (<c>unit_set_out</c>'s first row), or <see cref="long.MaxValue"/> where it keeps none.</summary>
	public long SetOutKeptFrom { get; }

	/// <summary>The legs kept, the glides, the jumps and those to or from the sea; and the glides whose setting out is the record's.</summary>
	public int Legs { get; private set; }

	public int Glides { get; private set; }

	public int Jumps { get; private set; }

	public int AtSea { get; private set; }

	public int Recorded { get; private set; }

	/// <param name="from">The film's first hour: legs arriving at or before it are not kept.</param>
	/// <param name="to">The film's last hour.</param>
	public CWikiVideoMotion(CWikiRecord r, CMap map, long from, long to)
	{
		long horizon = to + After;
		var at = new Dictionary<int, (int Province, long Since)>();
		CPlaythroughTable created = r.T("unit_created");
		int cUnit = CWikiRecord.C(created, "unit"), cKind = CWikiRecord.C(created, "kind"), cProvince = CWikiRecord.C(created, "province");
		for (int row = 0; row < created.Count && created.Hours[row] <= horizon; row++)
		{
			if ((EUnitKind)created[row, cKind] == EUnitKind.Division)
			{
				at.TryAdd(created[row, cUnit], (created[row, cProvince], created.Hours[row]));
			}
		}

		// Each division's headings, in time order, to the horizon as every table here is read: one at the horizon itself
		// comes at or after every arrival kept, and SetOutOf passes over those, so either bound gives the same legs.
		CPlaythroughTable setOut = r.T("unit_set_out");
		int sUnit = CWikiRecord.C(setOut, "unit"), sProvince = CWikiRecord.C(setOut, "province");
		SetOutKeptFrom = setOut.Count > 0 ? setOut.Hours[0] : long.MaxValue;
		var headings = new Dictionary<int, List<(long Hour, int Province)>>();
		for (int row = 0; row < setOut.Count && setOut.Hours[row] <= horizon; row++)
		{
			int unit = setOut[row, sUnit];
			if (!at.ContainsKey(unit))
			{
				continue;
			}
			if (!headings.TryGetValue(unit, out var list))
			{
				headings[unit] = list = new List<(long, int)>();
			}
			list.Add((setOut.Hours[row], setOut[row, sProvince]));
		}

		CPlaythroughTable moved = r.T("unit_moved");
		int mUnit = CWikiRecord.C(moved, "unit"), mProvince = CWikiRecord.C(moved, "province");
		for (int row = 0; row < moved.Count && moved.Hours[row] <= horizon; row++)
		{
			int unit = moved[row, mUnit];
			if (!at.TryGetValue(unit, out var was))
			{
				continue;
			}
			int next = moved[row, mProvince];
			long arrival = moved.Hours[row];
			at[unit] = (next, arrival);
			if (arrival <= from || was.Province <= 0 || next <= 0 || was.Province >= map.ProvinceCount || next >= map.ProvinceCount)
			{
				continue;
			}
			EWikiVideoLeg kind = KindOf(map, was.Province, next);
			(long start, bool recorded) = kind != EWikiVideoLeg.Glide ? (arrival, false)
				: Touch(map, was.Province, next) ? SetOutOf(headings.GetValueOrDefault(unit), next, was.Since, arrival, SetOutKeptFrom)
				: (Math.Max(was.Since, arrival - HopHours), false);
			if (!_legs.TryGetValue(unit, out List<CWikiVideoLeg>? legs))
			{
				_legs[unit] = legs = new List<CWikiVideoLeg>();
			}
			legs.Add(new CWikiVideoLeg(was.Province, next, was.Since, start, arrival, kind, recorded));
		}

		// A march going straight on through a province keeps its pace there: eased only where it starts or ends in a stand.
		foreach (List<CWikiVideoLeg> legs in _legs.Values)
		{
			for (int i = 0; i < legs.Count; i++)
			{
				CWikiVideoLeg leg = legs[i];
				bool goesOn = i + 1 < legs.Count && legs[i + 1].Kind == EWikiVideoLeg.Glide && legs[i + 1].SetOut == leg.Arrival;
				bool cameOn = i > 0 && legs[i - 1].Kind == EWikiVideoLeg.Glide && leg.SetOut == legs[i - 1].Arrival;
				legs[i] = leg with { EaseIn = !cameOn, EaseOut = !goesOn };
				Legs++;
				switch (leg.Kind)
				{
					case EWikiVideoLeg.Glide:
						Glides++;
						if (leg.SetOutRecorded)
						{
							Recorded++;
						}
						break;
					case EWikiVideoLeg.Jump:
						Jumps++;
						break;
					default:
						AtSea++;
						break;
				}
			}
		}
	}

	/// <summary>Every leg kept, each division's in the order of their arrivals.</summary>
	public IEnumerable<CWikiVideoLeg> AllLegs => _legs.Values.SelectMany(l => l);

	/// <summary>A division's legs kept, in the order of their arrivals.</summary>
	public IReadOnlyList<CWikiVideoLeg> LegsOf(int division) => _legs.TryGetValue(division, out List<CWikiVideoLeg>? legs) ? legs : None;

	/// <summary>The leg a division is gliding along at an hour, a fraction of an hour where a frame falls between two; none where it stands.</summary>
	public CWikiVideoLeg? MovingAt(int division, double hour)
	{
		if (!_legs.TryGetValue(division, out List<CWikiVideoLeg>? legs))
		{
			return null;
		}
		// The first leg arriving after the hour.
		int low = 0, high = legs.Count;
		while (low < high)
		{
			int middle = (low + high) >>> 1;
			if (legs[middle].Arrival <= hour)
			{
				low = middle + 1;
			}
			else
			{
				high = middle;
			}
		}
		return low < legs.Count && legs[low].MovingAt(hour) ? legs[low] : null;
	}

	/// <summary>Whether two provinces touch, by the raster or an explicit adjacency.</summary>
	private static bool Touch(CMap map, int a, int b) => a < map.Neighbours.Count && Array.BinarySearch(map.Neighbours[a], b) >= 0;

	/// <summary>
	/// How a move from one province to another goes: to or from the sea, none drawn; between land provinces that touch,
	/// glided; between two that do not, glided where it is a hop - the two at most <see cref="HopReach"/> apart, as a strategic
	/// redeployment passes several provinces in an hour - else jumped.
	/// </summary>
	public static EWikiVideoLeg KindOf(CMap map, int from, int to)
	{
		if (map.IsSea(from) || map.IsSea(to))
		{
			return EWikiVideoLeg.Sea;
		}
		if (Touch(map, from, to))
		{
			return EWikiVideoLeg.Glide;
		}
		CMapPosition a = map.Positions[from], b = map.Positions[to];
		double dx = a.X - b.X, dy = a.Y - b.Y;
		return dx * dx + dy * dy <= HopReach * HopReach ? EWikiVideoLeg.Glide : EWikiVideoLeg.Jump;
	}

	/// <summary>
	/// When a division set out on a leg toward <paramref name="to"/>, having arrived where it set out from at
	/// <paramref name="arrived"/>, and arriving at <paramref name="arrival"/>; and whether that is the record's. The last
	/// heading set toward <paramref name="to"/> after its arrival, where the record has one; else, where it kept the headings
	/// over the whole stay (from <paramref name="keptFrom"/>) and none was set, its arrival itself, as a march going straight
	/// on from an arrival is no row. Otherwise - the record keeping no headings then, or those it set none toward
	/// <paramref name="to"/>, turned there in the hour it arrived - estimated: the later of its arrival and
	/// <see cref="EstimateHours"/> before this one.
	/// </summary>
	public static (long SetOut, bool Recorded) SetOutOf(List<(long Hour, int Province)>? headings, int to, long arrived, long arrival, long keptFrom)
	{
		bool any = false;
		long toward = -1;
		if (headings is not null)
		{
			foreach ((long hour, int province) in headings)
			{
				if (hour < arrived)
				{
					continue;
				}
				if (hour >= arrival)
				{
					break;
				}
				any = true;
				toward = province == to ? hour : toward;
			}
		}
		if (toward >= 0)
		{
			return (toward, true);
		}
		if (!any && arrived >= keptFrom)
		{
			return (arrived, true);
		}
		return (Math.Max(arrived, arrival - EstimateHours), false);
	}
}
