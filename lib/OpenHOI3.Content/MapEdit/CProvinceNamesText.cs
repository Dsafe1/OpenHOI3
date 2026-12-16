using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OpenHOI3.Content.MapEdit;

/// <summary>A table of localisation with the names of new provinces, a row <c>PROV14201;Bir el Gubi;...;x</c> each (<c>docs/mapshapes.md</c>, section 1).</summary>
public static class CProvinceNamesText
{
	/// <summary>Whether a table has a row for a province.</summary>
	public static bool Has(byte[] bytes, int id) => Row(Encoding.Latin1.GetString(bytes), id) is not null;

	private static (int Start, int End)? Row(string text, int id)
	{
		string key = $"PROV{id};";
		int at = text.StartsWith(key, StringComparison.OrdinalIgnoreCase) ? 0 : text.IndexOf("\n" + key, StringComparison.OrdinalIgnoreCase) is >= 0 and var found ? found + 1 : -1;
		if (at < 0)
		{
			return null;
		}
		int stop = text.IndexOf('\n', at);
		int end = stop < 0 ? text.Length : stop > at && text[stop - 1] == '\r' ? stop - 1 : stop;
		return (at, end);
	}

	/// <summary>The table with rows for new provinces, as wide as the row of the province each was split off; a row a number has already is written anew.</summary>
	/// <param name="without">Provinces whose rows are taken out.</param>
	public static byte[] With(byte[] bytes, IEnumerable<CNewProvince> provinces, IReadOnlyCollection<int>? without = null)
	{
		string text = Encoding.Latin1.GetString(bytes), line = bytes.Length == 0 ? "\r\n" : CScriptSpans.LineEnd(bytes);
		foreach (int id in without ?? Array.Empty<int>())
		{
			if (Row(text, id) is { } gone)
			{
				int stop = text.IndexOf('\n', gone.End);
				text = stop >= 0 ? text[..gone.Start] + text[(stop + 1)..] : text[..gone.Start].TrimEnd('\n').TrimEnd('\r');
			}
		}
		foreach (CNewProvince one in provinces)
		{
			int columns = Row(text, one.From) is { } from ? text[from.Start..from.End].Count(letter => letter == ';') : 15;
			string row = $"PROV{one.Id};{one.Name}{new string(';', Math.Max(1, columns - 1))}x";
			if (Row(text, one.Id) is { } had)
			{
				text = text[..had.Start] + row + text[had.End..];
			}
			else
			{
				bool ended = text.Length == 0 || text.EndsWith('\n');
				text += (ended ? "" : line) + row + (ended ? line : "");
			}
		}
		return Encoding.Latin1.GetBytes(text);
	}
}
