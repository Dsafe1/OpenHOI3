using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// positions.txt with some points written into it (<c>docs/mapeditor.md</c>, section 3): a point it gives has its two numbers
/// changed where they stand, one it does not give is put in at the head of the province's block, and one to be no longer
/// given is taken out. Every other byte stays.
/// </summary>
public sealed class CPositionsText
{
	private readonly byte[] _bytes;
	private readonly Dictionary<int, List<(int Start, int End)>> _blocks = new();

	/// <summary>Where each province's number stands, a block each: what a block taken out is cut from.</summary>
	private readonly Dictionary<int, List<int>> _heads = new();

	public CPositionsText(byte[] bytes)
	{
		_bytes = bytes;
		int at = 0, depth = 0, id = 0, head = 0;
		bool sign = false;
		while (CScriptSpans.Next(bytes, ref at, bytes.Length, out int start, out int end))
		{
			byte first = bytes[start];
			if (first == (byte)'{')
			{
				if (depth++ == 0 && id > 0)
				{
					if (!_blocks.TryGetValue(id, out List<(int, int)>? of))
					{
						_blocks[id] = of = new List<(int, int)>();
						_heads[id] = new List<int>();
					}
					of.Add((end, bytes.Length));
					_heads[id].Add(head);
				}
			}
			else if (first == (byte)'}')
			{
				depth = Math.Max(0, depth - 1);
				if (depth == 0 && id > 0 && _blocks.TryGetValue(id, out List<(int Start, int End)>? of) && of[^1].End == bytes.Length)
				{
					of[^1] = (of[^1].Start, start);
				}
			}
			else if (first == (byte)'=')
			{
				sign = true;
				continue;
			}
			else if (depth == 0 && !sign)
			{
				head = start;
				id = int.TryParse(System.Text.Encoding.Latin1.GetString(bytes, start, end - start), NumberStyles.None, CultureInfo.InvariantCulture, out int read) ? read : 0;
			}
			sign = false;
		}
	}

	private static string KeyOf(EMapPoint kind) => kind switch
	{
		EMapPoint.Units => "unit",
		EMapPoint.Name => "text_position",
		_ => "city",
	};

	/// <summary>Where a point is given, its entry and its two numbers; null where the file does not give it.</summary>
	private (CScriptSpan Entry, CScriptSpan X, CScriptSpan Y)? Find(int province, EMapPoint kind, int nth)
	{
		if (!_blocks.TryGetValue(province, out List<(int Start, int End)>? blocks))
		{
			return null;
		}
		var points = new List<(CScriptSpan, CScriptSpan, CScriptSpan)>();
		foreach (CScriptSpan entry in blocks.SelectMany(block => CScriptSpans.Parse(_bytes, block.Start, block.End)))
		{
			IEnumerable<CScriptSpan> given = kind == EMapPoint.Building ? entry.Key == "building_position" ? entry.Children ?? Array.Empty<CScriptSpan>() : Array.Empty<CScriptSpan>()
				: entry.Key == KeyOf(kind) ? new[] { entry } : Array.Empty<CScriptSpan>();
			foreach (CScriptSpan one in given)
			{
				if (one.Children?.LastOrDefault(child => child.Key == "x" && IsNumber(child.Value)) is { } x
					&& one.Children.LastOrDefault(child => child.Key == "y" && IsNumber(child.Value)) is { } y)
				{
					points.Add((one, x, y));
				}
			}
		}
		// The last of a point's is the one read; of the buildings each is one, in the file's order.
		return kind == EMapPoint.Building ? nth < points.Count ? points[nth] : null : points.Count > 0 ? points[^1] : null;
	}

	private static bool IsNumber(string text) => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

	/// <summary>A point as the file gives it, or null where it does not.</summary>
	public (double X, double Y)? At(int province, EMapPoint kind, int nth = 0) => Find(province, kind, nth) is { } found
		? (double.Parse(found.X.Value, CultureInfo.InvariantCulture), double.Parse(found.Y.Value, CultureInfo.InvariantCulture)) : null;

	/// <summary>The file with points given, or - for null - given no longer.</summary>
	/// <param name="added">Blocks of provinces new to the file: a name above each, the name's point and the buildings'.</param>
	/// <param name="gone">Provinces whose blocks are taken out.</param>
	public byte[] With(IEnumerable<(int Province, EMapPoint Kind, int Nth, (double X, double Y)? At)> points,
		IReadOnlyList<(int Id, string Name, (double X, double Y) At, IReadOnlyList<CBuildingPosition> Buildings)>? added = null, IReadOnlyCollection<int>? gone = null)
	{
		string line = CScriptSpans.LineEnd(_bytes);
		var edits = new List<(int, int, string)>();
		string written = "";
		foreach ((int province, EMapPoint kind, int nth, (double X, double Y)? at) in points)
		{
			if (Find(province, kind, nth) is { } found)
			{
				if (at is { } to)
				{
					edits.Add((found.X.ValueStart, found.X.ValueEnd, Number(to.X)));
					edits.Add((found.Y.ValueStart, found.Y.ValueEnd, Number(to.Y)));
				}
				else
				{
					// The entry's whole lines, where nothing else is on them.
					int start = CScriptSpans.LineStart(_bytes, found.Entry.Start), end = found.Entry.End;
					while (end < _bytes.Length && _bytes[end] is (byte)' ' or (byte)'\t' or (byte)'\r')
					{
						end++;
					}
					bool whole = _bytes.AsSpan(start, found.Entry.Start - start).IndexOfAnyExcept((byte)' ', (byte)'\t') < 0 && end < _bytes.Length && _bytes[end] == (byte)'\n';
					edits.Add(whole ? (start, end + 1, "") : (found.Entry.Start, found.Entry.End, ""));
				}
			}
			else if (at is { } to && kind != EMapPoint.Building)
			{
				string entry = $"{KeyOf(kind)} = {line}\t{{{line}\t\tx={Number(to.X)}{line}\t\ty={Number(to.Y)}{line}\t}}{line}";
				if (_blocks.TryGetValue(province, out List<(int Start, int End)>? blocks))
				{
					// After the opening brace's line, where that brace is the last thing on it.
					int put = blocks[^1].Start, next = _bytes.AsSpan(put).IndexOf((byte)'\n');
					bool alone = next >= 0 && _bytes.AsSpan(put, next).IndexOfAnyExcept((byte)' ', (byte)'\t', (byte)'\r') < 0;
					edits.Add(alone ? (put + next + 1, put + next + 1, entry) : (put, put, line + entry));
				}
				else
				{
					written += $"{province} = {line}{{{line}{entry}}}{line}";
				}
			}
		}
		foreach ((int id, string name, (double X, double Y) at, IReadOnlyList<CBuildingPosition> buildings) in added ?? Array.Empty<(int, string, (double, double), IReadOnlyList<CBuildingPosition>)>())
		{
			written += $"#{name}{line}{id} = {line}{{{line}\ttext_position={line}\t{{{line}\t\tx={Number(at.X)}{line}\t\ty={Number(at.Y)}{line}\t}}{line}";
			if (buildings.Count > 0)
			{
				written += $"building_position = {line}\t{{{line}" + string.Concat(buildings.Select(one =>
					$"{one.Building}={line}\t\t{{{line}\t\t\tx={Number(one.X)}{line}\t\t\ty={Number(one.Y)}{line}\t\t}}{line}{line}")) + $"\t}}{line}";
			}
			// Empty, as the file's own tool leaves it in every block.
			written += $"building_nudge = {line}\t{{{line}\t}}{line}}}{line}";
		}
		foreach (int id in gone ?? Array.Empty<int>())
		{
			for (int block = 0; _blocks.TryGetValue(id, out List<(int Start, int End)>? of) && block < of.Count; block++)
			{
				edits.Add(Whole(_heads[id][block], Math.Min(of[block].End + 1, _bytes.Length)));
			}
		}
		if (written.Length > 0)
		{
			bool ended = _bytes.Length == 0 || _bytes[^1] == (byte)'\n';
			edits.Add((_bytes.Length, _bytes.Length, (ended ? "" : line) + written));
		}
		return CScriptSpans.With(_bytes, edits);
	}

	/// <summary>A block from its number to its closing brace, with the name's comment right above it and the end of its line.</summary>
	private (int, int, string) Whole(int start, int end)
	{
		int from = CScriptSpans.LineStart(_bytes, start);
		if (_bytes.AsSpan(from, start - from).IndexOfAnyExcept((byte)' ', (byte)'\t') >= 0)
		{
			return (start, end, "");
		}
		int above = from > 0 ? CScriptSpans.LineStart(_bytes, from - 1) : from;
		if (above < from && _bytes[above] == (byte)'#')
		{
			from = above;
		}
		int stop = _bytes.AsSpan(end).IndexOf((byte)'\n');
		return (from, stop >= 0 && _bytes.AsSpan(end, stop).IndexOfAnyExcept((byte)' ', (byte)'\t', (byte)'\r') < 0 ? end + stop + 1 : end, "");
	}

	/// <summary>A number as the file's own tool writes it.</summary>
	private static string Number(double value) => ((float)value).ToString("F6", CultureInfo.InvariantCulture);
}
