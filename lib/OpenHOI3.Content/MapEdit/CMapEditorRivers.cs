using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>Rivers drawn, widened and erased, and the ways of adjacencies.csv (<c>docs/maprivers.md</c>).</summary>
public sealed partial class CMapEditor
{
	/// <summary>The rows two provinces had in adjacencies.csv as it was read, where they were changed since.</summary>
	private readonly Dictionary<(int, int), IReadOnlyList<CExplicitAdjacency>> _waysRead = new();
	private byte[]? _adjacenciesRead;

	/// <summary>What the rows taken out or changed say at their ends, for one put back after it was saved away.</summary>
	private readonly Dictionary<(int, int), string> _comments = new();

	private string AdjacenciesFile => Report.Sources.FileOf("adjacencies", "adjacencies.csv");

	// ---------------------------------------------------------------------------------------------------------- the rivers

	/// <summary>A river drawn made one of the picture, or why not: where the game would follow it, or another because of it, otherwise than drawn.</summary>
	/// <param name="widthAtSource">As rivers.bmp numbers it: 2, the narrowest, to 11.</param>
	public (CMapTouched? Touched, string? Problem) Draw(CRiverDraft draft, int widthAtSource, int widthAtEnd)
	{
		if (!draft.MayFinish)
		{
			return (null, "That is too short to be a river.");
		}
		HashSet<CRiverFault> before = Facts.Rivers.Faults.ToHashSet();
		List<(int Place, byte Number)> painted = draft.Painted(widthAtSource, widthAtEnd);
		CMapTouched touched = Do(Painting($"draw a river of {CMapChecks.Count(painted.Count, "pixel")}", painted));
		// One that only stops short of another may be gone on with.
		if (Facts.Rivers.Faults.Where(fault => fault.Kind != ERiverFault.StopsShort && !before.Contains(fault)).Cast<CRiverFault?>().FirstOrDefault() is not { } fault)
		{
			return (touched, null);
		}
		Undo();
		_undone.RemoveAt(_undone.Count - 1);
		return (null, fault.Kind switch
		{
			ERiverFault.Ring => "That would close a ring, which the original would follow for ever.",
			_ => "The game would not follow the rivers as they are drawn there. Keep it further from the other.",
		});
	}

	private CPaintChange Painting(string title, IEnumerable<(int Place, byte Number)> painted) => new(title, EMapPicture.Rivers,
		painted.Select(one => new CPaintedPixel(one.Place, Facts.Rivers.At(one.Place), one.Number)).Where(one => one.Was != one.Now).ToList());

	/// <summary>A stretch of a river given a width, growing evenly from one to the other.</summary>
	public CMapTouched? Widen(CRiverCourse river, int first, int last, int widthAtFirst, int widthAtLast)
	{
		CPaintChange change = Painting($"widen {CMapChecks.Count(last - first + 1, "pixel")} of a river", Enumerable.Range(first, last - first + 1)
			.Select(nth => (Place: river.Places[nth], Was: Facts.Rivers.At(river.Places[nth]), Now: CRiverDraft.Number(nth - first, last - first + 1, widthAtFirst, widthAtLast)))
			.Where(one => one.Was >= CRiverFacts.First && one.Was <= CRiverFacts.LastRiver)
			// 12 to 22 are the same widths with a picture of a mouth.
			.Select(one => (one.Place, (byte)(one.Was > CRiverFacts.Widest ? one.Now + CRiverFacts.Widest - CRiverFacts.First + 1 : one.Now))));
		return change.Pixels.Count == 0 ? null : Do(change);
	}

	/// <summary>
	/// A stretch of a river taken out. What is left of it below gets a source, and what is too short to be a river goes with it. A river that
	/// ran into the stretch keeps its junction, so that one drawn there again takes it up.
	/// </summary>
	public CMapTouched Erase(CRiverCourse river, int first, int last)
	{
		IReadOnlyList<int> places = river.Places;
		byte None(int place) => Facts.IsWaterAt(place) ? CRiverFacts.Water : CRiverFacts.Land;
		// A source alone is no river.
		first = first == 1 ? 0 : first;
		var painted = new List<(int, byte)>();
		List<int> rest = places.Skip(last + 1).ToList();
		bool fed = rest.Count > 0 && Facts.Rivers.Courses.Any(other => !ReferenceEquals(other, river) && other.Places.Contains(rest[0]) && !other.Places.Contains(places[last]));
		if (!fed && rest.Count(place => Facts.Rivers.At(place) >= CRiverFacts.First) < 2)
		{
			last = places.Count - 1;
		}
		else if (!fed)
		{
			painted.Add((rest[0], CRiverFacts.Source));
		}
		painted.AddRange(Enumerable.Range(first, last - first + 1).Select(nth => (places[nth], None(places[nth]))));
		return Do(Painting($"erase {CMapChecks.Count(last - first + 1, "pixel")} of a river", painted));
	}

	private CMapTouched ToldRivers(IReadOnlyList<int> places)
	{
		CRiverUpdate rivers = Facts.Rivers.Painted(places);
		Report.CheckAgain(rivers.Provinces);
		return new CMapTouched(rivers.Provinces, EMapPicture.Rivers, places, null) { Crossings = rivers.Changes };
	}

	// ------------------------------------------------------------------------------------------------------------ the ways

	/// <summary>The types a row may give a way, and what each is called.</summary>
	public static readonly IReadOnlyList<string> WayTypes = new[] { "river", "sea", "canal", "impassable" };

	/// <summary>The types an enhanced game's rows may give beside those: each kind of river the mod declares, and open land.</summary>
	public IReadOnlyList<string> MoreWayTypes => Facts.Map.RiverKinds is { } kinds
		? kinds.All.Select(kind => kind.Name).Where(name => name != CRiverKinds.River).Append(CRiverKinds.Land).ToArray() : Array.Empty<string>();

	/// <summary>Why a way between two provinces cannot be given a type, or null.</summary>
	/// <param name="type">One of <see cref="WayTypes"/>; null for no row, so that the map decides.</param>
	public string? MaySetWay(int a, int b, string? type, int through)
	{
		if (!Facts.OnMap(a) || !Facts.OnMap(b) || a == b)
		{
			return "Choose two provinces.";
		}
		if (type is not null && !WayTypes.Contains(type) && !MoreWayTypes.Contains(type))
		{
			return "The mod has no such kind of river.";
		}
		if (type is not (null or "sea" or "canal" or "impassable") && (Facts.IsSea(a) || Facts.IsSea(b)))
		{
			return type == CRiverKinds.Land ? "Only a border between two land provinces can be made open land." : "A river lies between two land provinces.";
		}
		return type == "sea" && (!Facts.OnMap(through) || through == a || through == b) ? "A strait needs the province it goes through." : null;
	}

	/// <summary>A way between two provinces given a row of adjacencies.csv, or - for no type - its row taken out; null where that changes nothing.</summary>
	public CMapTouched? SetWay(int a, int b, string? type, int through = 0)
	{
		if (MaySetWay(a, b, type, through) is { } why)
		{
			throw new InvalidOperationException(why);
		}
		List<CExplicitAdjacency> was = RowsOf(a, b), now = type is null ? new List<CExplicitAdjacency>() : new List<CExplicitAdjacency> { new(a, b, type, through) };
		return was.Count == now.Count && (was.Count == 0 || was[0].Kind == type && was[0].Through == through) ? null
			: Do(new CWayChange(type is null ? $"take out the row of {a} and {b}" : $"make {a} - {b} {WayName(type)}", a, b, was, now));
	}

	/// <summary>A type of way in words.</summary>
	public static string WayName(string type) => type switch { "river" => "a river", "sea" => "a strait", "canal" => "a canal", "impassable" => "impassable", CRiverKinds.Land => "open land", _ => type };

	private List<CExplicitAdjacency> RowsOf(int a, int b) => Facts.Ways.Where(way => way.From == a && way.To == b || way.From == b && way.To == a).ToList();

	private CMapTouched ApplyWay(CWayChange change, bool forward)
	{
		var key = (Math.Min(change.A, change.B), Math.Max(change.A, change.B));
		_waysRead.TryAdd(key, RowsOf(change.A, change.B));
		_adjacenciesRead ??= Read(AdjacenciesFile);
		if (new CAdjacenciesText(_adjacenciesRead).CommentOf(change.A, change.B) is { } comment)
		{
			_comments.TryAdd(key, comment);
		}
		Facts.SetWays(change.A, change.B, forward ? change.Now : change.Was);
		var two = new HashSet<int> { change.A, change.B };
		Facts.Reshape(two);
		CRiverUpdate rivers = Facts.Rivers.Changed(two);
		return Told(two, null, Array.Empty<int>(), null) with { Crossings = rivers.Changes };
	}

	/// <summary>The provinces a strait between two may go through, the sea beside both first; none where no sea is beside either.</summary>
	public List<int> Throughs(int a, int b)
	{
		bool sea = !Facts.IsSea(a) || !Facts.IsSea(b);
		HashSet<int> ofA = Facts.Neighbours(a).Where(id => Facts.IsSea(id) == sea && id != b).ToHashSet(), ofB = Facts.Neighbours(b).Where(id => Facts.IsSea(id) == sea && id != a).ToHashSet();
		return ofA.Intersect(ofB).Order().Concat(ofA.Union(ofB).Except(ofA.Intersect(ofB)).Order()).ToList();
	}

	/// <summary>Whether a way of a province's was given or taken here and is not saved.</summary>
	private bool WaysUnsaved(int id) => ChangedWays().Any(way => way.A == id || way.B == id);

	private IEnumerable<(int A, int B, (string Type, int Through, string Comment)? Row)> ChangedWays() => _waysRead.Select(one => (one.Key, one.Value, Now: RowsOf(one.Key.Item1, one.Key.Item2)))
		.Where(one => !one.Value.SequenceEqual(one.Now))
		.Select(one => one.Now.Count == 0 ? (one.Key.Item1, one.Key.Item2, ((string, int, string)?)null)
			: (one.Now[^1].From, one.Now[^1].To, (one.Now[^1].Kind, one.Now[^1].Through, Comment(one.Now[^1]))));

	/// <summary>What a new row says at its end, for who reads the file: the two names, as the rows there are have them.</summary>
	private string Comment(CExplicitAdjacency way)
	{
		if (_comments.TryGetValue((Math.Min(way.From, way.To), Math.Max(way.From, way.To)), out string? before))
		{
			return before;
		}
		string Plain(int id) => new(Facts.Name(id).Where(letter => letter is not (';' or '\r' or '\n') && letter <= 0xFF).ToArray());
		return $"{Plain(way.From)}-{Plain(way.To)}";
	}

	private IEnumerable<CPendingFile> WayFiles()
	{
		List<(int, int, (string, int, string)?)> changed = ChangedWays().ToList();
		if (changed.Count == 0 || _adjacenciesRead is not { } read)
		{
			yield break;
		}
		byte[] now = new CAdjacenciesText(read).With(changed);
		yield return new CPendingFile(AdjacenciesFile, SHA256.HashData(read), now, () =>
		{
			_adjacenciesRead = now;
			_waysRead.Clear();
		});
	}
}
