using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace OpenHOI3.Content.MapEdit;

/// <summary>definition.csv, a province a row: its number, its three colours and its name (<c>docs/mapshapes.md</c>, section 1).</summary>
public sealed class CDefinitionText
{
	private readonly string _text;
	private readonly string _line;
	private readonly Dictionary<int, (int Start, int End, string[] Cells)> _rows = new();

	public CDefinitionText(byte[] bytes)
	{
		_text = Encoding.Latin1.GetString(bytes);
		_line = CScriptSpans.LineEnd(bytes);
		for (int at = 0; at < _text.Length;)
		{
			int stop = _text.IndexOf('\n', at);
			int next = stop < 0 ? _text.Length : stop + 1, end = stop < 0 ? _text.Length : stop > at && _text[stop - 1] == '\r' ? stop - 1 : stop;
			string[] cells = _text[at..end].Split(';');
			if (cells.Length >= 4 && int.TryParse(cells[0], NumberStyles.None, CultureInfo.InvariantCulture, out int id))
			{
				// The first row of a number is the one that counts.
				_rows.TryAdd(id, (at, end, cells));
			}
			at = next;
		}
	}

	/// <summary>The colour of a province's row, or null where it has none that can be read.</summary>
	public (byte Red, byte Green, byte Blue)? ColourOf(int id) => _rows.TryGetValue(id, out (int, int, string[] Cells) row)
		&& byte.TryParse(row.Cells[1], out byte red) && byte.TryParse(row.Cells[2], out byte green) && byte.TryParse(row.Cells[3], out byte blue) ? (red, green, blue) : null;

	/// <summary>Every colour a row has.</summary>
	public HashSet<(byte, byte, byte)> Colours() => _rows.Keys.Select(ColourOf).Where(colour => colour is not null).Select(colour => colour!.Value).ToHashSet();

	/// <summary>The file with rows for new provinces: at its end, or the name changed in the row a number has already.</summary>
	/// <param name="without">Provinces whose rows are taken out: the last ones, where nothing is left of them.</param>
	public byte[] With(IEnumerable<CNewProvince> provinces, IReadOnlyCollection<int>? without = null)
	{
		string text = _text;
		foreach ((int start, int end, _) in (without ?? Array.Empty<int>()).Where(_rows.ContainsKey).Select(id => _rows[id]).OrderByDescending(row => row.Start))
		{
			// With its line's end, or where it is the last line with the one before it.
			int stop = text.IndexOf('\n', end);
			text = stop >= 0 ? text[..start] + text[(stop + 1)..] : text[..start].TrimEnd('\n').TrimEnd('\r');
		}
		foreach (CNewProvince one in provinces.Where(one => one.Reused).OrderByDescending(one => _rows[one.Id].Start))
		{
			(int start, int end, string[] cells) = _rows[one.Id];
			string[] row = cells.Length > 4 ? cells.ToArray() : cells.Append("").ToArray();
			row[4] = one.Name;
			text = text[..start] + string.Join(";", row) + text[end..];
		}
		foreach (CNewProvince one in provinces.Where(one => !one.Reused).OrderBy(one => one.Id))
		{
			// A file that ends without a line's end keeps that way.
			bool ended = text.Length == 0 || text.EndsWith('\n');
			text += (ended ? "" : _line) + $"{one.Id};{one.Colour.Red};{one.Colour.Green};{one.Colour.Blue};{one.Name};x" + (ended ? _line : "");
		}
		return Encoding.Latin1.GetBytes(text);
	}
}
