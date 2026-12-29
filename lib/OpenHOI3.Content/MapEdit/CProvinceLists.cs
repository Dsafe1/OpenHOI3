using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// A file of named lists of provinces - continent.txt, region.txt - with provinces put in beside others and taken out
/// (<c>docs/mapshapes.md</c>, section 1), every other byte kept. The weather regions of an enhanced mod are such lists one block deeper.
/// </summary>
public static class CProvinceLists
{
	/// <param name="added">A new province and the one it goes behind, in every list that has that one.</param>
	/// <param name="gone">A province taken out and the one that took it in, which stands for it where a list would be left empty.</param>
	public static byte[] With(byte[] bytes, IReadOnlyList<(int Id, int Behind)> added, IReadOnlyList<(int Id, int Into)> gone)
	{
		return With(bytes, CScriptSpans.Parse(bytes, 0, bytes.Length), added, gone, onlyOne: false);
	}

	/// <summary>
	/// The same for <c>map/openhoi_weather_regions.txt</c>, whose regions each have a <c>provinces</c> list and where a province is in
	/// one region at most: nothing stands for one taken out, which has a region of its own or none, and a new province's number is
	/// taken out wherever a province that had it before was left.
	/// </summary>
	public static byte[] WithRegions(byte[] bytes, IReadOnlyList<(int Id, int Behind)> added, IReadOnlyList<(int Id, int Into)> gone) =>
		With(bytes, CScriptSpans.Parse(bytes, 0, bytes.Length).Where(region => region.Children is not null).SelectMany(region => region.Children!)
			.Where(entry => entry.Key.Equals(CWeatherRegionReader.ProvincesKey, StringComparison.OrdinalIgnoreCase)), added, gone, onlyOne: true);

	private static byte[] With(byte[] bytes, IEnumerable<CScriptSpan> lists, IReadOnlyList<(int Id, int Behind)> added, IReadOnlyList<(int Id, int Into)> gone, bool onlyOne)
	{
		var edits = new List<(int, int, string)>();
		HashSet<int> left = onlyOne ? added.Select(one => one.Id).ToHashSet() : new HashSet<int>();
		foreach (CScriptSpan list in lists.Where(entry => entry.Children is not null))
		{
			var listed = list.Children!.Where(entry => entry.Children is null && entry.Value.Length == 0)
				.Select(entry => (Entry: entry, Id: int.TryParse(entry.Key, NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? id : 0))
				.Where(one => one.Id > 0).ToList();
			Dictionary<int, int> out_ = gone.ToDictionary(one => one.Id, one => one.Into);
			bool empties = !onlyOne && listed.Count > 0 && listed.All(one => out_.ContainsKey(one.Id));
			bool stands = false;
			foreach ((CScriptSpan entry, int id) in listed)
			{
				// Those split off it behind it, and those split off them behind them.
				string behind = left.Contains(id) ? "" : string.Concat(Behind(id, added).Select(one => $" {one}"));
				if (!out_.TryGetValue(id, out int into) && !left.Contains(id))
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
