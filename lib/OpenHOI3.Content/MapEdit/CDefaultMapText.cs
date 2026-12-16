using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpenHOI3.Content.MapEdit;

/// <summary>default.map with another count of provinces, and more of them sea (<c>docs/mapshapes.md</c>, section 1).</summary>
public static class CDefaultMapText
{
	/// <param name="count">One more than the last province's number, which <c>max_provinces</c> is.</param>
	/// <param name="sea">New provinces of the sea, for <c>sea_starts</c>.</param>
	/// <param name="dry">Provinces taken out of <c>sea_starts</c>.</param>
	public static byte[] With(byte[] bytes, int count, IReadOnlyCollection<int> sea, IReadOnlyCollection<int>? dry = null)
	{
		List<CScriptSpan> entries = CScriptSpans.Parse(bytes, 0, bytes.Length);
		var edits = new List<(int, int, string)>();
		if (entries.LastOrDefault(entry => entry.Key == "max_provinces") is { Children: null } last && last.Value != count.ToString(CultureInfo.InvariantCulture))
		{
			edits.Add((last.ValueStart, last.ValueEnd, count.ToString(CultureInfo.InvariantCulture)));
		}
		if (sea.Count > 0)
		{
			CScriptSpan starts = entries.LastOrDefault(entry => entry.Key == "sea_starts" && entry.Children is not null)
				?? throw new InvalidOperationException("default.map has no sea_starts to name a new sea province in");
			int at = starts.Children!.Count > 0 ? starts.Children[^1].End : starts.ValueStart;
			edits.Add((at, at, string.Concat(sea.Order().Select(id => $" {id}"))));
		}
		foreach (CScriptSpan entry in entries.Where(entry => entry.Key == "sea_starts" && entry.Children is not null).SelectMany(entry => entry.Children!))
		{
			if (dry?.Contains(int.TryParse(entry.Key, NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? id : 0) == true)
			{
				int start = entry.Start > 0 && bytes[entry.Start - 1] is (byte)' ' or (byte)'\t' ? entry.Start - 1 : entry.Start;
				edits.Add((start, entry.End, ""));
			}
		}
		return CScriptSpans.With(bytes, edits);
	}
}
