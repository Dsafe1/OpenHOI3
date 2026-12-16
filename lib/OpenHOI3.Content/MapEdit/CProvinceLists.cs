using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// A file of named lists of provinces - continent.txt, region.txt - with provinces put in beside others and taken out
/// (<c>docs/mapshapes.md</c>, section 1), every other byte kept.
/// </summary>
public static class CProvinceLists
{
	/// <param name="added">A new province and the one it goes behind, in every list that has that one.</param>
	/// <param name="gone">A province taken out and the one that took it in, which stands for it where a list would be left empty.</param>
	public static byte[] With(byte[] bytes, IReadOnlyList<(int Id, int Behind)> added, IReadOnlyList<(int Id, int Into)> gone)
	{
		var edits = new List<(int, int, string)>();
		foreach (CScriptSpan list in CScriptSpans.Parse(bytes, 0, bytes.Length).Where(entry => entry.Children is not null))
		{
			var listed = list.Children!.Where(entry => entry.Children is null && entry.Value.Length == 0)
				.Select(entry => (Entry: entry, Id: int.TryParse(entry.Key, NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? id : 0))
				.Where(one => one.Id > 0).ToList();
			Dictionary<int, int> out_ = gone.ToDictionary(one => one.Id, one => one.Into);
			bool empties = listed.Count > 0 && listed.All(one => out_.ContainsKey(one.Id));
			bool stands = false;
			foreach ((CScriptSpan entry, int id) in listed)
			{
				// Those split off it behind it, and those split off them behind them.
				string behind = string.Concat(Behind(id, added).Select(one => $" {one}"));
				if (!out_.TryGetValue(id, out int into))
				{
					if (behind.Length > 0)
					{
						edits.Add((entry.End, entry.End, behind));
					}
				}
				else if (empties && !stands)
				{
					stands = true;
					edits.Add((entry.Start, entry.End, into.ToString(CultureInfo.InvariantCulture) + behind));
				}
				else
				{
					// The blank before it goes with it, but not the line's end.
					int start = entry.Start;
					if (start > 0 && bytes[start - 1] is (byte)' ' or (byte)'\t' && start > 1 && bytes[start - 2] > (byte)' ')
					{
						start--;
					}
					edits.Add((start, entry.End, behind));
				}
			}
		}
		return CScriptSpans.With(bytes, edits);
	}

	private static IEnumerable<int> Behind(int id, IReadOnlyList<(int Id, int Behind)> added) =>
		added.Where(one => one.Behind == id).SelectMany(one => Behind(one.Id, added).Prepend(one.Id));
}
