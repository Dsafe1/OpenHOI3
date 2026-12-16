using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// adjacencies.csv, a way between two provinces a row - <c>From;To;Type;Through;Comment</c> - and at its end a row of minus ones, after which the
/// original reads no more. Every row not changed is kept byte for byte (<c>docs/maprivers.md</c>, section 4).
/// </summary>
public sealed class CAdjacenciesText
{
	private readonly string _line;
	private readonly List<string> _lines;

	public CAdjacenciesText(byte[] bytes)
	{
		_line = CScriptSpans.LineEnd(bytes);
		_lines = Encoding.Latin1.GetString(bytes).Split('\n').ToList();
	}

	private static (int From, int To)? Read(string line)
	{
		string[] cells = line.Split(';');
		return cells.Length >= 3 && int.TryParse(cells[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int from)
			&& int.TryParse(cells[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int to) ? (from, to) : null;
	}

	/// <summary>What the row of two provinces says at its end, or null with no row or nothing there.</summary>
	public string? CommentOf(int a, int b)
	{
		string? line = _lines.Skip(1).LastOrDefault(line => Read(line) is { } read && (read == (a, b) || read == (b, a)));
		string[] cells = line?.TrimEnd('\r').Split(';', 5) ?? System.Array.Empty<string>();
		return cells.Length == 5 && cells[4].Length > 0 ? cells[4] : null;
	}

	/// <summary>The file with some ways changed.</summary>
	/// <param name="ways">The two provinces, and the row they are to have: null for none.</param>
	public byte[] With(IEnumerable<(int A, int B, (string Type, int Through, string Comment)? Row)> ways)
	{
		List<string> lines = _lines.ToList();
		if (lines.Count == 0 || lines.Count == 1 && lines[0].Length == 0)
		{
			lines = new List<string> { "From;To;Type;Through;Comment" + _line.TrimEnd('\n'), "-1;-1;;-1;-1" };
		}
		foreach ((int a, int b, (string Type, int Through, string Comment)? row) in ways)
		{
			List<int> at = Enumerable.Range(1, Math.Max(0, lines.Count - 1)).Where(nth => Read(lines[nth]) is { } read && (read == (a, b) || read == (b, a))).ToList();
			if (row is not { } wanted)
			{
				foreach (int nth in at.OrderDescending())
				{
					lines.RemoveAt(nth);
				}
				continue;
			}
			string through = wanted.Through > 0 ? wanted.Through.ToString(CultureInfo.InvariantCulture) : "";
			foreach (int nth in at)
			{
				bool returned = lines[nth].EndsWith('\r');
				List<string> cells = lines[nth].TrimEnd('\r').Split(';').ToList();
				while (cells.Count < 5)
				{
					cells.Add("");
				}
				(cells[2], cells[3]) = (wanted.Type, through);
				lines[nth] = string.Join(";", cells) + (returned ? "\r" : "");
			}
			if (at.Count > 0)
			{
				continue;
			}
			string added = $"{a};{b};{wanted.Type};{through};{wanted.Comment}";
			int end = Enumerable.Range(1, Math.Max(0, lines.Count - 1)).FirstOrDefault(nth => Read(lines[nth]) is { From: < 0, To: < 0 });
			if (end > 0)
			{
				lines.Insert(end, added + _line.TrimEnd('\n'));
			}
			else if (lines[^1].Length == 0)
			{
				lines.Insert(lines.Count - 1, added + _line.TrimEnd('\n'));
			}
			else
			{
				// A last line without an end is given one.
				lines[^1] += _line.TrimEnd('\n');
				lines.Add(added);
			}
		}
		return Encoding.Latin1.GetBytes(string.Join("\n", lines));
	}
}
