using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OpenHOI3.Sim.Provinces;

/// <summary>
/// How far it is by sea from any port or sea province to any other: what a fleet's range
/// is set against. The original works the whole table out when it builds its map cache;
/// here a row is worked out the first time it is asked for, and a loader has every row
/// measured side by side from the moment it has the map's provinces (<see cref="MeasureAllBeside"/>).
/// See <c>docs/mechanics/fleetsandair.md</c>, section 3:
///
///     the places are the ports and the sea provinces that are not lakes;
///     two of them are joined where their provinces have an edge;
///     a step is as long as the straight line between the two provinces' centres, in
///     quarters of a pixel;
///     the distance is the shortest sum of steps, kept in sixteen bits - and nothing
///     where there is no way at all.
///
/// The table is the map's alone - the provinces' edges, centres and ports, none of which a game changes - so one table
/// may serve every game on the map (<c>docs/performance.md</c>, section 27). It keeps nothing of the provinces it was
/// made from.
///
/// The way back is as long as the way there, so the half of the table up to its diagonal is kept, as the original keeps
/// one half - 34 MB less on BlackICE's map (section 52) - and a pair is looked up from the later of its two places. That
/// rests on every step being there both ways, which is looked at as the steps are made (<see cref="KeepsHalf"/>): on a
/// map where one is not, the whole table is kept and asked from the first place, as before.
/// </summary>
public sealed class CNavalDistances
{
	private readonly int[] _provinceOfIndex;

	/// <summary>Each province's number in the table, by id: -1 where it has none.</summary>
	private readonly int[] _indexOfProvince;

	private readonly Steps _steps;

	private readonly ushort[]?[] _rows;

	/// <summary>Whether half of the table stands for all of it: every step between two places is one both ways, and so every way is.</summary>
	public bool KeepsHalf { get; }

	/// <summary>Every row being measured side by side, once started (<see cref="MeasureAllBeside"/>).</summary>
	private Task<TimeSpan>? _measuring;

	/// <param name="provinces">The provinces by id.</param>
	public CNavalDistances(IReadOnlyList<CProvince> provinces, int mapWidth)
	{
		int count = 0;
		_indexOfProvince = new int[provinces.Count];
		for (int id = 0; id < provinces.Count; id++)
		{
			int index = provinces[id].SeaIndex;
			_indexOfProvince[id] = index;
			if (index >= count)
			{
				count = index + 1;
			}
		}
		_provinceOfIndex = new int[count];
		for (int id = 0; id < provinces.Count; id++)
		{
			if (provinces[id].SeaIndex >= 0)
			{
				_provinceOfIndex[provinces[id].SeaIndex] = provinces[id].Id;
			}
		}
		_rows = new ushort[count][];
		_steps = MakeSteps(provinces, mapWidth, _provinceOfIndex);
		KeepsHalf = GoesBothWays(_steps);
	}

	/// <summary>How many ports and sea provinces the table has.</summary>
	public int Count => _provinceOfIndex.Length;

	/// <summary>
	/// A table measured elsewhere - the map's, measured beside the load - that every row this one measures is set beside,
	/// a difference thrown: what a game whose kept answers are checked asks instead (<see cref="CGameState.CheckKept"/>).
	/// </summary>
	public CNavalDistances? Kept { get; init; }

	/// <summary>The province a number of the table stands for.</summary>
	public int ProvinceOf(int index)
	{
		return _provinceOfIndex[index];
	}

	/// <summary>
	/// The number a province is looked up by: its own, or for a land province with none
	/// that of the sea province its port opens onto. -1 where it has neither.
	/// </summary>
	public int IndexOf(CProvince province)
	{
		if (province.SeaIndex >= 0)
		{
			return province.SeaIndex;
		}
		return province.PortSea > 0 && province.PortSea < _indexOfProvince.Length
			? _indexOfProvince[province.PortSea]
			: -1;
	}

	/// <summary>
	/// How far it is by sea between two provinces, in the units a range is given in:
	/// quarters of a pixel. Nothing where either is no place of the table, or there is
	/// no way between them.
	/// </summary>
	public long Between(CProvince a, CProvince b)
	{
		int from = IndexOf(a);
		int to = IndexOf(b);
		if (from < 0 || to < 0)
		{
			return 0;
		}
		return KeepsHalf && from < to ? Row(to)[from] : Row(from)[to];
	}

	/// <summary>
	/// The distances from one place of the table to every place of it - where half of the table is kept
	/// (<see cref="KeepsHalf"/>) to every place up to itself - measured by whichever thread asks first: a row is the
	/// same whoever measures it, and of two measuring it at once the first to finish is kept.
	/// </summary>
	public ushort[] Row(int index)
	{
		if (Volatile.Read(ref _rows[index]) is { } row)
		{
			return row;
		}
		ushort[] measured = Measure(index);
		if (KeepsHalf)
		{
			Array.Resize(ref measured, index + 1);
		}
		if (Kept is { } kept && !kept.Measured(index, measured.Length).SequenceEqual(measured))
		{
			throw new InvalidOperationException(
				$"the distances by sea from province {ProvinceOf(index)}: the row kept is not the one measured again");
		}
		return Interlocked.CompareExchange(ref _rows[index], measured, null) ?? measured;
	}

	/// <summary>A row of this table up to a length, for one that is checked against it: what it keeps of it, or measured again where it keeps less.</summary>
	private ReadOnlySpan<ushort> Measured(int index, int length)
	{
		ushort[] row = Row(index);
		return (row.Length < length ? Measure(index) : row).AsSpan(0, length);
	}

	/// <summary>How many rows have been measured so far.</summary>
	public int MeasuredRows
	{
		get
		{
			int measured = 0;
			for (int index = 0; index < _rows.Length; index++)
			{
				if (Volatile.Read(ref _rows[index]) is not null)
				{
					measured++;
				}
			}
			return measured;
		}
	}

	/// <summary>
	/// Every row not yet measured, measured side by side on the thread pool from now on, beside whatever the caller goes on
	/// to do - on every core but one, which is left to whatever runs beside: a loader starts it as soon as it has the map's
	/// provinces, so that a game's first hours find the table whole where they once measured over two thousand rows as
	/// their sea targets asked - three quarters of a second in the second hour after a load of BlackICE's 1960
	/// (<c>docs/performance.md</c>, section 27). A row asked for meanwhile is measured by the asker where it is not yet, the
	/// same. Started once; a second call does nothing. A failure is handed to <paramref name="failed"/> on the thread it
	/// came on - the rows left unmeasured are measured as they are asked, which meets it again where it is the table's.
	/// </summary>
	public void MeasureAllBeside(Action<Exception> failed)
	{
		if (Volatile.Read(ref _measuring) is null)
		{
			var measuring = new Task<TimeSpan>(() =>
			{
				long start = System.Diagnostics.Stopwatch.GetTimestamp();
				try
				{
					var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) };
					Parallel.For(0, _rows.Length, options, index => Row(index));
				}
				catch (Exception failure)
				{
					failed(failure is AggregateException { InnerExceptions.Count: > 0 } all ? all.InnerExceptions[0] : failure);
				}
				return System.Diagnostics.Stopwatch.GetElapsedTime(start);
			});
			if (Interlocked.CompareExchange(ref _measuring, measuring, null) is null)
			{
				measuring.Start(TaskScheduler.Default);
			}
		}
	}

	/// <summary>
	/// Waits until the rows <see cref="MeasureAllBeside"/> began measuring are measured, and answers how long that took -
	/// nothing where it was never called: a figure for a profile.
	/// </summary>
	public TimeSpan WaitMeasured()
	{
		return Volatile.Read(ref _measuring)?.Result ?? TimeSpan.Zero;
	}

	/// <summary>
	/// The steps between the places, made with the table: for each place, where its steps begin in <see cref="Steps.To"/>
	/// and <see cref="Steps.Length"/>, in the order of its province's edges. The map does not change in a game, so neither
	/// do they; a row is a walk over them alone.
	/// </summary>
	private sealed record Steps(int[] First, int[] To, long[] Length);

	private static Steps MakeSteps(IReadOnlyList<CProvince> provinces, int mapWidth, int[] provinceOfIndex)
	{
		int count = provinceOfIndex.Length;
		var first = new int[count + 1];
		var to = new List<int>();
		var length = new List<long>();
		for (int index = 0; index < count; index++)
		{
			first[index] = to.Count;
			CProvince here = provinces[provinceOfIndex[index]];
			foreach (CProvinceEdge edge in here.Edges)
			{
				if (edge.To <= 0 || edge.To >= provinces.Count)
				{
					continue;
				}
				CProvince there = provinces[edge.To];
				if (there.SeaIndex < 0)
				{
					continue;
				}
				to.Add(there.SeaIndex);
				length.Add(CMapDistance.Between(here, there, mapWidth));
			}
		}
		first[count] = to.Count;
		return new Steps(first, to.ToArray(), length.ToArray());
	}

	/// <summary>
	/// Whether each step has its like the other way. A step is as long from either end, the straight line between two centres,
	/// so that is all there is to ask for the way back to be as long as the way there, sixteen bits or not.
	/// </summary>
	private static bool GoesBothWays(Steps steps)
	{
		var there = new HashSet<(int From, int To)>(steps.To.Length);
		for (int from = 0; from + 1 < steps.First.Length; from++)
		{
			for (int k = steps.First[from]; k < steps.First[from + 1]; k++)
			{
				there.Add((from, steps.To[k]));
			}
		}
		foreach ((int from, int to) in there)
		{
			if (!there.Contains((to, from)))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>The distances from one place to every place of the table, worked out now and not kept.</summary>
	public ushort[] Measure(int from)
	{
		Steps steps = _steps;
		int count = _provinceOfIndex.Length;
		var distance = new long[count];
		Array.Fill(distance, long.MaxValue);
		distance[from] = 0;
		var open = new PriorityQueue<int, long>();
		open.Enqueue(from, 0);
		while (open.TryDequeue(out int current, out long reached))
		{
			if (reached > distance[current])
			{
				continue;
			}
			for (int k = steps.First[current]; k < steps.First[current + 1]; k++)
			{
				int there = steps.To[k];
				long further = reached + steps.Length[k];
				if (further < distance[there])
				{
					distance[there] = further;
					open.Enqueue(there, further);
				}
			}
		}

		var row = new ushort[count];
		for (int i = 0; i < count; i++)
		{
			// Sixteen bits, as the original keeps them; no way at all reads as nothing.
			row[i] = i == from || distance[i] == long.MaxValue ? (ushort)0 : unchecked((ushort)distance[i]);
		}
		return row;
	}
}
