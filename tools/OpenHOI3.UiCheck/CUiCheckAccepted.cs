using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OpenHOI3.UiCheck;

/// <summary>
/// The findings of a mod's that are accepted (<c>docs/uicheck.md</c>, section 6): a text file the mod keeps, a line each -
/// how many, the kind, the window, the file and the finding with every figure written <c>#</c>, tabs between them, and why
/// where somebody said so. A line's number is not in it, so that a file edited above a finding is still the same finding;
/// the count is, so that one more of a kind already accepted is new. What it holds gates nothing; what is not in it does.
/// </summary>
internal sealed class CUiCheckAccepted
{
	private readonly Dictionary<string, (int Count, string Why)> _lines = new(StringComparer.Ordinal);

	/// <summary>The file read; empty where it is not there yet.</summary>
	public static CUiCheckAccepted Read(string path)
	{
		var accepted = new CUiCheckAccepted();
		foreach (string line in File.Exists(path) ? File.ReadLines(path) : Enumerable.Empty<string>())
		{
			string[] parts = line.Split('\t');
			if (!line.StartsWith('#') && parts.Length >= 5 && int.TryParse(parts[0], out int count))
			{
				accepted._lines[string.Join('\t', parts[1..5])] = (count, parts.Length > 5 ? parts[5] : "");
			}
		}
		return accepted;
	}

	private static string KeyOf(CUiCheckEntry entry) =>
		string.Join('\t', entry.Kind, entry.Window, CUiCheckReport.Short(entry.File), CUiCheckReport.WithoutFigures(entry.Message));

	/// <summary>
	/// Marks each finding the file has, as many of one kind as it says; answers the lines whose findings are gone or fewer, to
	/// be taken out of the file.
	/// </summary>
	public List<string> Take(IEnumerable<CUiCheckEntry> entries)
	{
		var found = new Dictionary<string, int>(StringComparer.Ordinal);
		foreach (CUiCheckEntry entry in entries.Where(entry => !entry.Note && entry.Kind != "report"))
		{
			string key = KeyOf(entry);
			int nth = found[key] = found.GetValueOrDefault(key) + 1;
			entry.Accepted = _lines.TryGetValue(key, out (int Count, string) line) && nth <= line.Count;
		}
		return _lines.Where(line => found.GetValueOrDefault(line.Key) < line.Value.Count)
			.Select(line => $"{line.Key.Replace('\t', ' ')}: {line.Value.Count} accepted, {found.GetValueOrDefault(line.Key)} found").ToList();
	}

	/// <summary>Everything a run found written as accepted, what was said of a line already there kept.</summary>
	public void Write(string path, IEnumerable<CUiCheckEntry> entries)
	{
		var lines = entries.Where(entry => !entry.Note && entry.Kind != "report").GroupBy(KeyOf).OrderBy(group => group.Key, StringComparer.Ordinal)
			.Select(group => $"{group.Count()}\t{group.Key}" + (_lines.TryGetValue(group.Key, out (int, string Why) known) && known.Why.Length > 0 ? "\t" + known.Why : ""));
		File.WriteAllText(path, "# What OpenHOI3.UiCheck finds in this mod and is accepted: how many, kind, window, file, finding, why.\n"
			+ "# A run with accepted=<this file> tells what is not here; accept=<this file> writes it anew, every reason kept.\n"
			+ string.Concat(lines.Select(line => line + "\n")));
	}
}
