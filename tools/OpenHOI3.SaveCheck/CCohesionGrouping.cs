using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Things standing on the map and the command each belongs to, and how close together each command's are. The same
/// places can be measured with the commands dealt out at random and with them sorted as tidily as swaps get them, which
/// is what the figure of the game itself is set beside. For <see cref="CCohesionLook"/>.
/// </summary>
internal sealed class CCohesionGrouping
{
	private readonly double[,] _distances;
	private readonly int[] _groups;
	private readonly int[] _pools;

	/// <param name="points">Where each stands, in the game's kilometres.</param>
	/// <param name="groups">The command each belongs to.</param>
	/// <param name="pools">What each may be swapped within: its theatre.</param>
	/// <param name="width">The map's width in the same measure.</param>
	public CCohesionGrouping(IReadOnlyList<(double X, double Y)> points, int[] groups, int[] pools, double width)
	{
		_groups = groups;
		_pools = pools;
		_distances = new double[points.Count, points.Count];
		for (int i = 0; i < points.Count; i++)
		{
			for (int j = 0; j < points.Count; j++)
			{
				double across = Math.Abs(points[i].X - points[j].X);
				across = Math.Min(across, width - across);
				_distances[i, j] = Math.Sqrt(across * across + Math.Pow(points[i].Y - points[j].Y, 2));
			}
		}
	}

	public int Count => _groups.Length;

	public CCohesionFigures AsItIs() => Measure(_groups);

	/// <summary>The mean of some deals at random, each command keeping its size and its theatre.</summary>
	public CCohesionFigures AtRandom(int deals)
	{
		var random = new Random(1);
		var all = new List<CCohesionFigures>();
		for (int deal = 0; deal < deals; deal++)
		{
			int[] dealt = (int[])_groups.Clone();
			foreach (int[] pool in Pools())
			{
				for (int i = pool.Length - 1; i > 0; i--)
				{
					int other = random.Next(i + 1);
					(dealt[pool[i]], dealt[pool[other]]) = (dealt[pool[other]], dealt[pool[i]]);
				}
			}
			all.Add(Measure(dealt));
		}
		return new CCohesionFigures(all.Average(f => f.Median), all.Average(f => f.Worst), all.Average(f => f.Beside));
	}

	/// <summary>
	/// Two exchanged between commands of one theatre for as long as that brings sisters closer. Where it stops no single
	/// exchange helps: a figure that can be reached, not the best there is.
	/// </summary>
	public CCohesionFigures Sorted()
	{
		int[] sorted = (int[])_groups.Clone();
		foreach (int[] pool in Pools())
		{
			// What each would add to each command, kept up as they are exchanged.
			int[] names = pool.Select(i => sorted[i]).Distinct().ToArray();
			var place = names.Select((name, at) => (name, at)).ToDictionary(pair => pair.name, pair => pair.at);
			var sums = new double[_groups.Length, names.Length];
			foreach (int i in pool)
			{
				foreach (int j in pool)
				{
					sums[i, place[sorted[j]]] += _distances[i, j];
				}
			}
			bool better = true;
			for (int round = 0; better && round < 200; round++)
			{
				better = false;
				foreach (int i in pool)
				{
					foreach (int j in pool)
					{
						int a = place[sorted[i]], b = place[sorted[j]];
						if (a == b || sums[i, b] + sums[j, a] - 2 * _distances[i, j] - sums[i, a] - sums[j, b] > -0.001)
						{
							continue;
						}
						foreach (int k in pool)
						{
							double change = _distances[k, j] - _distances[k, i];
							sums[k, a] += change;
							sums[k, b] -= change;
						}
						(sorted[i], sorted[j]) = (sorted[j], sorted[i]);
						better = true;
					}
				}
			}
		}
		return Measure(sorted);
	}

	private IEnumerable<int[]> Pools()
	{
		return Enumerable.Range(0, Count).GroupBy(i => _pools[i]).Select(pool => pool.ToArray());
	}

	private CCohesionFigures Measure(int[] groups)
	{
		var spreads = new List<double>();
		var shares = new List<double>();
		for (int i = 0; i < Count; i++)
		{
			var others = Enumerable.Range(0, Count).Where(j => j != i && _pools[j] == _pools[i])
				.Select(j => (Distance: _distances[i, j], Sister: groups[j] == groups[i])).OrderBy(o => o.Distance).ToArray();
			int sisters = others.Count(o => o.Sister);
			if (sisters == 0)
			{
				continue;
			}
			spreads.Add(others.Where(o => o.Sister).Average(o => o.Distance));

			// Of as many nearest as it has sisters, how many are sisters - those as far off as the last of them each in part.
			double last = others[sisters - 1].Distance;
			int nearer = others.Count(o => o.Distance < last);
			var level = others.Where(o => o.Distance == last).ToArray();
			double found = others.Count(o => o.Distance < last && o.Sister)
				+ (double)(sisters - nearer) * level.Count(o => o.Sister) / level.Length;
			shares.Add(found / sisters);
		}
		if (spreads.Count == 0)
		{
			return new CCohesionFigures(0, 0, 0);
		}
		spreads.Sort();
		return new CCohesionFigures(spreads[spreads.Count / 2], spreads[spreads.Count * 9 / 10], shares.Average());
	}
}
