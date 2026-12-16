using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// terrain.txt with what some palette numbers mean written into it: the entry's <c>type</c> and <c>priority</c> changed where they
/// stand, a comment saying what it was, and every other byte kept (<c>docs/mapeditor.md</c>, section 4).
/// </summary>
public sealed class CTerrainText
{
	private readonly byte[] _bytes;
	private readonly Dictionary<int, CScriptSpan> _entries = new();

	public CTerrainText(byte[] bytes)
	{
		_bytes = bytes;
		foreach (CScriptSpan entry in CScriptSpans.Parse(bytes, 0, bytes.Length).Where(one => one.Children is not null && one.Key != "categories"))
		{
			foreach (CScriptSpan number in entry.Children!.LastOrDefault(child => child.Key == "color")?.Children ?? Array.Empty<CScriptSpan>())
			{
				// A later entry of the same number is the one read.
				if (int.TryParse(number.Key, NumberStyles.None, CultureInfo.InvariantCulture, out int index))
				{
					_entries[index] = entry;
				}
			}
		}
	}

	/// <summary>What an entry of a palette number is called, or null where there is none.</summary>
	public string? NameOf(int index) => _entries.GetValueOrDefault(index)?.Key;

	/// <summary>How many palette numbers the entry of one has: more than one cannot be changed for it alone.</summary>
	public int Shared(int index) => _entries.TryGetValue(index, out CScriptSpan? entry) ? _entries.Values.Count(other => ReferenceEquals(other, entry)) : 0;

	/// <summary>The file with palette numbers given a terrain and a look.</summary>
	/// <param name="marks">The pictures saved with it, <c>climate</c> or <c>rivers</c>, each with what marks its contents; one not named keeps its mark (<see cref="WithMark"/>).</param>
	public byte[] With(IEnumerable<(int Index, string Type, int Priority)> colours, IEnumerable<(string Picture, string Mark)>? marks = null)
	{
		string line = CScriptSpans.LineEnd(_bytes);
		var edits = new List<(int, int, string)>();
		foreach ((int index, string type, int priority) in colours)
		{
			if (!_entries.TryGetValue(index, out CScriptSpan? entry) || entry.Children!.LastOrDefault(child => child.Key == "type") is not { } written)
			{
				throw new InvalidOperationException($"terrain.txt has no entry of colour {index} to change");
			}
			if (written.Value != type)
			{
				int end = written.ValueEnd, stop = _bytes.AsSpan(end).IndexOf((byte)'\n');
				bool last = stop >= 0 && _bytes.AsSpan(end, stop).IndexOfAnyExcept((byte)' ', (byte)'\t', (byte)'\r') < 0;
				edits.Add((written.ValueStart, end, type + (last ? $" # was {written.Value}" : "")));
			}
			if (entry.Children.LastOrDefault(child => child.Key == "priority") is { } look)
			{
				if (look.Value != priority.ToString(CultureInfo.InvariantCulture))
				{
					edits.Add((look.ValueStart, look.ValueEnd, priority.ToString(CultureInfo.InvariantCulture)));
				}
			}
			else
			{
				edits.Add((entry.ValueEnd, entry.ValueEnd, $"\tpriority = {priority}{line}"));
			}
		}
		byte[] made = CScriptSpans.With(_bytes, edits);
		return (marks ?? Array.Empty<(string, string)>()).Aggregate(made, (bytes, one) => WithMark(bytes, one.Picture, one.Mark));
	}

	/// <summary>
	/// A line at the file's end that says which climate.bmp or rivers.bmp it goes with. The original makes its map cache again only where one
	/// of seven files changed and neither is one of them, terrain.txt is (<c>mechanics/map.md</c>, section 6): without a
	/// change here a painted climate does nothing there, and a river drawn is no crossing.
	/// </summary>
	private static byte[] WithMark(byte[] bytes, string picture, string mark)
	{
		var before = new Regex($@"^#[ \t]*{picture}\.bmp as of [0-9a-f]+[^\r\n]*\r?\n?", RegexOptions.Multiline | RegexOptions.CultureInvariant);
		string line = CScriptSpans.LineEnd(bytes), text = before.Replace(System.Text.Encoding.Latin1.GetString(bytes), "");
		string end = text.Length == 0 || text.EndsWith('\n') ? "" : line;
		return System.Text.Encoding.Latin1.GetBytes($"{text}{end}# {picture}.bmp as of {mark}: changed with it, so that the game reads the {picture} again{line}");
	}
}
