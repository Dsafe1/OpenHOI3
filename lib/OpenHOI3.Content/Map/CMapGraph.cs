using System;
using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.Map;

/// <summary>
/// Works out the ways between provinces: which there are and in what order, what kind
/// each is, and how far it is. All of it is the original's, which does this once and
/// keeps the answer in a cache file; here it is done on every start. See
/// <c>docs/mechanics/movement.md</c>, section 2.
/// </summary>
public static class CMapGraph
{
	/// <summary>A river pixel is any byte of the river bitmap under this.</summary>
	private const byte NoRiver = 0xFE;

	/// <summary>What a pixel costs where the terrain bitmap paints nothing the definition knows.</summary>
	private static readonly CFixedPoint UnknownCost = CFixedPoint.Zero;

	/// <summary>
	/// The edges of every province, indexed by province id.
	/// </summary>
	/// <param name="raster"><c>[y * width + x]</c> with y counting north.</param>
	/// <param name="terrain">The terrain bitmap, or null: then every distance is zero.</param>
	/// <param name="rivers">The river bitmap, or null: then no edge is a river from it.</param>
	/// <param name="kinds">An enhanced game's kinds of river, or null for a faithful one (section 2a).</param>
	public static CProvinceEdge[][] Build(ReadOnlySpan<ushort> raster, int width, int height,
		int provinceCount, IReadOnlyList<CExplicitAdjacency> explicitAdjacencies, Func<int, bool> isSea,
		CMapPositions positions, CBitmapFile? terrain, CTerrainReader.Definition terrainDefinition,
		CBitmapFile? rivers, CRiverKinds? kinds = null)
	{
		List<CProvinceEdge>[] edges = FromRaster(raster, width, height, provinceCount);
		ApplyExplicit(edges, explicitAdjacencies);

		var result = new CProvinceEdge[provinceCount][];
		for (int id = 0; id < provinceCount; id++)
		{
			List<CProvinceEdge> list = edges[id];
			if (terrain is not null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					list[i] = Measure(id, list[i], width, isSea, positions, terrain, terrainDefinition, rivers);
				}
			}
			result[id] = list.ToArray();
		}
		if (kinds is not null)
		{
			ApplyKinds(result, kinds, explicitAdjacencies, isSea, width, positions, rivers);
		}
		return result;
	}

	/// <summary>
	/// The borders between land provinces in an enhanced game. With no kinds declared only those a row calls land are
	/// changed; with some, each is a river both ways or neither, and of one kind.
	/// </summary>
	private static void ApplyKinds(CProvinceEdge[][] edges, CRiverKinds kinds, IReadOnlyList<CExplicitAdjacency> rows,
		Func<int, bool> isSea, int width, CMapPositions positions, CBitmapFile? rivers)
	{
		// Of several rows for two provinces the last stays, as it does in the original.
		var said = new Dictionary<(int, int), string>();
		foreach (CExplicitAdjacency row in rows)
		{
			said[(Math.Min(row.From, row.To), Math.Max(row.From, row.To))] = row.Kind;
		}
		for (int id = 1; id < edges.Length; id++)
		{
			for (int i = 0; i < edges[id].Length; i++)
			{
				CProvinceEdge edge = edges[id][i];
				string? row = said.GetValueOrDefault((Math.Min(id, edge.To), Math.Max(id, edge.To)));
				if (edge.Kind is not (EProvinceEdgeKind.Plain or EProvinceEdgeKind.River) || isSea(id) || isSea(edge.To)
					|| kinds.All.Count == 0 && row != CRiverKinds.Land)
				{
					continue;
				}
				int widest = rivers is null ? 0 : WidestBetween(positions.Unit[id], positions.Unit[edge.To], width, rivers);
				(bool isRiver, CRiverKind? kind) = kinds.Judge(row, widest);
				edges[id][i] = edge with { Kind = isRiver ? EProvinceEdgeKind.River : EProvinceEdgeKind.Plain, RiverKind = kind };
			}
		}
	}

	/// <summary>
	/// The widest river the walks between two points meet, there and back; nought for none. Where all they meet is a source or
	/// a junction, which has no width, it is the widest of the river beside it, and the narrowest where none is.
	/// </summary>
	public static int WidestBetween(CMapPosition one, CMapPosition other, int width, CBitmapFile rivers)
	{
		int met = 0, beside = 0;
		WidestMet(one, other, width, rivers, ref met, ref beside);
		WidestMet(other, one, width, rivers, ref met, ref beside);
		return met > 0 ? met : beside;
	}

	private static void WidestMet(CMapPosition start, CMapPosition end, int width, CBitmapFile rivers, ref int met, ref int beside)
	{
		for (var walk = new CMapWalk(start, end, width); !walk.Ended; walk.Step())
		{
			if (!IsRiver(rivers, walk.X, walk.Y))
			{
				continue;
			}
			if (CRiverKinds.WidthOf(NumberAt(rivers, walk.X, walk.Y)) is { } wide)
			{
				met = Math.Max(met, wide);
			}
			else
			{
				beside = Math.Max(beside, WidestBeside(rivers, walk.X, walk.Y, width));
			}
		}
	}

	/// <summary>The widest river on the four pixels about one, the last column beside the first; the narrowest where none has a width.</summary>
	private static int WidestBeside(CBitmapFile rivers, int x, int y, int width)
	{
		int widest = CRiverKinds.Narrowest;
		foreach ((int nearX, int nearY) in new[] { ((x + 1) % width, y), ((x + width - 1) % width, y), (x, y + 1), (x, y - 1) })
		{
			if (IsRiver(rivers, nearX, nearY) && CRiverKinds.WidthOf(NumberAt(rivers, nearX, nearY)) is { } wide)
			{
				widest = Math.Max(widest, wide);
			}
		}
		return widest;
	}

	private static byte NumberAt(CBitmapFile rivers, int x, int y) => rivers.StoredRow(rivers.Height - 1 - y)[x];

	/// <summary>
	/// Two provinces are joined when two of their pixels sit side by side or one above
	/// the other, the last column counting as beside the first. The order is the
	/// original's: a province's edges are first those to lower-numbered neighbours,
	/// ascending, and then those to higher-numbered ones in the order its own pixels
	/// meet them - going through the map row by row from the south, and at each pixel
	/// looking east, west, north and south.
	/// </summary>
	private static List<CProvinceEdge>[] FromRaster(ReadOnlySpan<ushort> raster, int width, int height,
		int provinceCount)
	{
		var higher = new List<int>[provinceCount];
		var lower = new List<int>[provinceCount];
		var seen = new HashSet<long>();
		for (int id = 0; id < provinceCount; id++)
		{
			higher[id] = new List<int>();
			lower[id] = new List<int>();
		}

		int lastHere = 0;
		int lastOther = 0;
		void Touch(int here, int other)
		{
			if (other <= here || here == 0 || other >= provinceCount || (here == lastHere && other == lastOther))
			{
				return;
			}
			lastHere = here;
			lastOther = other;
			if (seen.Add(((long)here << 32) | (uint)other))
			{
				higher[here].Add(other);
			}
		}

		for (int y = 0; y < height; y++)
		{
			int row = y * width;
			for (int x = 0; x < width; x++)
			{
				int here = raster[row + x];
				if (here == 0 || here >= provinceCount)
				{
					continue;
				}
				Touch(here, raster[row + (x + 1 == width ? 0 : x + 1)]);
				Touch(here, raster[row + (x == 0 ? width - 1 : x - 1)]);
				if (y + 1 < height)
				{
					Touch(here, raster[row + width + x]);
				}
				if (y > 0)
				{
					Touch(here, raster[row - width + x]);
				}
			}
		}

		for (int id = 1; id < provinceCount; id++)
		{
			foreach (int other in higher[id])
			{
				lower[other].Add(id);                         // filled in ascending order of id
			}
		}

		var edges = new List<CProvinceEdge>[provinceCount];
		for (int id = 0; id < provinceCount; id++)
		{
			var list = new List<CProvinceEdge>(lower[id].Count + higher[id].Count);
			foreach (int other in lower[id])
			{
				list.Add(new CProvinceEdge(other, EProvinceEdgeKind.Plain, 0, CFixedPoint.Zero));
			}
			foreach (int other in higher[id])
			{
				list.Add(new CProvinceEdge(other, EProvinceEdgeKind.Plain, 0, CFixedPoint.Zero));
			}
			edges[id] = list;
		}
		return edges;
	}

	/// <summary>
	/// The adjacency file, a row at a time: where the two already have an edge its kind
	/// and the province it goes through are written over, both ways; where they have
	/// none, one is added each way.
	/// </summary>
	private static void ApplyExplicit(List<CProvinceEdge>[] edges, IReadOnlyList<CExplicitAdjacency> rows)
	{
		foreach (CExplicitAdjacency row in rows)
		{
			EProvinceEdgeKind kind = KindOf(row.Kind);
			if (!Overwrite(edges[row.From], row.To, kind, row.Through))
			{
				edges[row.From].Add(new CProvinceEdge(row.To, kind, row.Through, CFixedPoint.Zero));
				edges[row.To].Add(new CProvinceEdge(row.From, kind, row.Through, CFixedPoint.Zero));
				continue;
			}
			Overwrite(edges[row.To], row.From, kind, row.Through);
		}
	}

	/// <summary>The kind a row's third column names. Anything not listed, <c>canal</c> included, is plain.</summary>
	public static EProvinceEdgeKind KindOf(string type)
	{
		return type switch
		{
			"river" => EProvinceEdgeKind.River,
			"sea" => EProvinceEdgeKind.Crossing,
			"impassable" => EProvinceEdgeKind.Impassable,
			_ => EProvinceEdgeKind.Plain,
		};
	}

	private static bool Overwrite(List<CProvinceEdge> list, int to, EProvinceEdgeKind kind, int through)
	{
		bool found = false;
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].To == to)
			{
				list[i] = list[i] with { Kind = kind, Through = through };
				found = true;
			}
		}
		return found;
	}

	/// <summary>
	/// How far it is along one edge, and whether a river is crossed on the way. A walk
	/// goes from this province's point to the neighbour's a pixel at a time - east or
	/// west and north or south in the same step, the short way round the map - and each
	/// pixel left behind adds the movement cost of the terrain painted on it. Between
	/// land and sea the land end is the province's port and not its unit point.
	/// </summary>
	private static CProvinceEdge Measure(int from, CProvinceEdge edge, int width, Func<int, bool> isSea,
		CMapPositions positions, CBitmapFile terrain, CTerrainReader.Definition definition, CBitmapFile? rivers)
	{
		bool fromSea = isSea(from);
		bool toSea = isSea(edge.To);
		CMapPosition start = !fromSea && toSea ? positions.NavalBase[from] : positions.Unit[from];
		CMapPosition end = fromSea && !toSea ? positions.NavalBase[edge.To] : positions.Unit[edge.To];

		long distance = 0;
		EProvinceEdgeKind kind = edge.Kind;
		for (var walk = new CMapWalk(start, end, width); !walk.Ended; walk.Step())
		{
			int category = CTerrainReader.CategoryAt(terrain, definition, walk.X, walk.Y);
			distance += (category < 0 ? UnknownCost : definition.Categories[category].MovementCost).Raw;
			if (kind == EProvinceEdgeKind.Plain && rivers is not null && IsRiver(rivers, walk.X, walk.Y))
			{
				kind = EProvinceEdgeKind.River;
			}
		}
		int bearing = Bearing(start, end);
		return edge with
		{
			Kind = kind, Distance = new CFixedPoint(distance), Bearing = bearing, BearingOff = ShortBearing(start, end, width) - bearing,
		};
	}

	/// <summary>Whether a pixel of the river bitmap is a river's to a walk: any number under 254, y counting north.</summary>
	public static bool IsRiver(CBitmapFile rivers, int x, int y) => x >= 0 && y >= 0 && x < rivers.Width && y < rivers.Height
		&& rivers.StoredRow(rivers.Height - 1 - y)[x] < NoRiver;

	/// <summary>The first river pixel the walk from one point to another meets, or null.</summary>
	public static (int X, int Y)? RiverMet(CMapPosition start, CMapPosition end, int width, CBitmapFile rivers)
	{
		for (var walk = new CMapWalk(start, end, width); !walk.Ended; walk.Step())
		{
			if (IsRiver(rivers, walk.X, walk.Y))
			{
				return (walk.X, walk.Y);
			}
		}
		return null;
	}

	/// <summary>
	/// Which way one point lies from another, in thousandths of a turn, as the original works it out in single precision
	/// from the two points the distance is walked between: the angle of the rise against the step east turned about, a
	/// half turn added, and a thousandth's half, and floored - so due west is 1000. Nothing is wrapped round the map, so
	/// an edge across the seam points the long way round (<c>docs/mechanics/weather.md</c>, section 3).
	/// </summary>
	public static int Bearing(CMapPosition from, CMapPosition to) => BearingOf(to.X - from.X, from.Y - to.Y);

	/// <summary>
	/// The same, by the short way round a map <paramref name="width"/> pixels wide, which no part of the original's works
	/// out: the enhanced fix <c>date_line_fronts</c> has the fronts go by it.
	/// </summary>
	public static int ShortBearing(CMapPosition from, CMapPosition to, int width)
	{
		int x = to.X - from.X;
		if (width > 0 && 2 * System.Math.Abs(x) > width)
		{
			x -= System.Math.Sign(x) * width;
		}
		return BearingOf(x, from.Y - to.Y);
	}

	private static int BearingOf(float x, float y)
	{
		float angle = (float)Math.Atan2(y, x);
		float turn = (float)(angle / 6.2831854820251465);
		float half = (float)(turn + 0.5);
		float thousandths = (float)((float)(half + 0.0005000000237487257) * 1000.0);
		return (int)MathF.Floor(thousandths);
	}
}
