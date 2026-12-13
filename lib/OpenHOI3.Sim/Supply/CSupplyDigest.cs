using System.Collections.Generic;

namespace OpenHOI3.Sim.Supply;

/// <summary>
/// Everything a making of the supply network gives, written out as numbers: each province's depot, distance, hops and
/// area; each area's holder, provinces, ports, neighbours, flags, group and region group, in the network's order; each
/// group's depot and areas. Two makings that agree on all of it are the same network to everything that reads one. What
/// a check of a kept making sets beside one made from nothing (<see cref="CSupplyNetworks.Build"/>, under
/// <see cref="CGameState.CheckKept"/>), and what the savegame tool's <c>supplybench</c> digests. An area's fronts, made
/// when first asked for, are not a making's and are left out.
/// </summary>
public static class CSupplyDigest
{
	/// <summary>The network's numbers folded into one (FNV-1a over 64 bits): equal for two makings that agree.</summary>
	public static ulong Of(CSupplyNetwork network)
	{
		ulong hash = 14695981039346656037UL;
		foreach (long value in Written(network).Values)
		{
			ulong bits = (ulong)value;
			for (int at = 0; at < 8; at++)
			{
				hash ^= (byte)(bits >> (at * 8));
				hash *= 1099511628211UL;
			}
		}
		return hash;
	}

	/// <summary>Where two makings first part, said in words; null where they agree in everything.</summary>
	public static string? Difference(CSupplyNetwork one, CSupplyNetwork other)
	{
		CWritten a = Written(one);
		CWritten b = Written(other);
		int count = System.Math.Min(a.Values.Count, b.Values.Count);
		for (int at = 0; at < count; at++)
		{
			if (a.Values[at] != b.Values[at])
			{
				return $"{a.Where(at)}: {a.Values[at]} against {b.Values[at]}";
			}
		}
		return a.Values.Count == b.Values.Count ? null : $"{a.Values.Count} numbers against {b.Values.Count}";
	}

	private static CWritten Written(CSupplyNetwork network)
	{
		var written = new CWritten();
		var groupOf = new Dictionary<CSupplyGroup, int>(ReferenceEqualityComparer.Instance);
		foreach (CSupplyGroup group in network.Groups)
		{
			groupOf[group] = groupOf.Count;
		}
		written.Mark("provinces: depot, distance, hops and area of each, in fours");
		written.Add(network.ProvinceCount);
		for (int id = 0; id < network.ProvinceCount; id++)
		{
			written.Add(network.DepotOf(id));
			written.Add(network.DistanceOf(id));
			written.Add(network.HopsOf(id));
			written.Add(network.AreaOf(id)?.Number ?? -1);
		}
		written.Mark("areas: how many");
		written.Add(network.Areas.Count);
		foreach (CSupplyArea area in network.Areas)
		{
			written.Mark($"area {area.Number} ({area})");
			written.Add(area.Number);
			written.Add(Letters(area.Controller));
			written.Add(area.IsLandlocked ? 1 : 0);
			written.Add(area.MayHoldDepot ? 1 : 0);
			written.Add(area.Group is { } group ? groupOf.GetValueOrDefault(group, -2) : -1);
			written.Add(area.RegionGroup?.Order ?? -1);
			written.AddAll(area.Provinces);
			written.AddAll(area.Ports);
			written.Add(area.Neighbours.Count);
			foreach (CSupplyArea next in area.Neighbours)
			{
				written.Add(next.Number);
			}
			if (area.RegionGroup is { } region)
			{
				written.Add(region.Areas.Count);
				foreach (CSupplyArea member in region.Areas)
				{
					written.Add(member.Number);
				}
			}
		}
		written.Mark("groups: how many");
		written.Add(network.Groups.Count);
		for (int at = 0; at < network.Groups.Count; at++)
		{
			CSupplyGroup group = network.Groups[at];
			written.Mark($"group {at}");
			written.Add(group.Depot);
			written.Add(group.Areas.Count);
			foreach (CSupplyArea area in group.Areas)
			{
				written.Add(area.Number);
			}
		}
		return written;
	}

	/// <summary>A tag's letters as one number, the same in every process (a string's own hash is not).</summary>
	private static long Letters(Countries.CCountryTag tag)
	{
		long letters = 0;
		foreach (char letter in tag.Value ?? "")
		{
			letters = letters * 65599 + letter;
		}
		return letters;
	}

	/// <summary>The numbers, and where each part of them begins, to say where two makings part.</summary>
	private sealed class CWritten
	{
		public List<long> Values { get; } = new();

		private readonly List<(int At, string What)> _marks = new();

		public void Mark(string what) => _marks.Add((Values.Count, what));

		public void Add(long value) => Values.Add(value);

		public void AddAll(List<int> values)
		{
			Values.Add(values.Count);
			foreach (int value in values)
			{
				Values.Add(value);
			}
		}

		public string Where(int at)
		{
			(int At, string What) mark = (0, "");
			foreach ((int At, string What) each in _marks)
			{
				if (each.At > at)
				{
					break;
				}
				mark = each;
			}
			return $"{mark.What}, number {at - mark.At}";
		}
	}
}
