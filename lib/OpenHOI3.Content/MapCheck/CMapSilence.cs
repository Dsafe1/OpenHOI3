using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.MapCheck;

/// <summary>
/// What a mod says is meant so, and the map check is not to report (<c>docs/mapinspector.md</c>, section 5): its file
/// <c>map/openhoi/mapcheck.txt</c>, a folder the original never opens, a line a check and province -
/// <c>painted_temperature = 7192</c>. Only read here; whoever keeps the mod writes it.
/// </summary>
public sealed class CMapSilence
{
	public const string RelativePath = "map/openhoi/mapcheck.txt";

	private readonly HashSet<(EMapCheck, int)> _quiet = new();

	/// <summary>What of the file could not be understood, each with its place.</summary>
	public List<string> Problems { get; } = new();

	public int Count => _quiet.Count;

	public static CMapSilence Read(CDirectorySettings directories)
	{
		string path = directories.Resolve(RelativePath);
		return File.Exists(path) ? Parse(ClausewitzParser.ParseFile(path), path) : new CMapSilence();
	}

	public static CMapSilence Parse(ClausewitzNode root, string path)
	{
		var silence = new CMapSilence();
		foreach (ClausewitzNode entry in root.Children)
		{
			if (entry.Key is { } key && CMapChecks.Named(key) is { } check
				&& int.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) && id > 0)
			{
				silence._quiet.Add((check, id));
				continue;
			}
			silence.Problems.Add(CDiagnostics.Located(path, entry.Line, $"'{entry.Key ?? entry.Value}' is no check and province: a line is as " +
				$"{CMapChecks.Name(EMapCheck.PaintedTemperature)} = 7192, the checks being " +
				string.Join(", ", Enum.GetValues<EMapCheck>().Where(one => one != EMapCheck.MapFiles).Select(CMapChecks.Name))));
		}
		return silence;
	}

	public bool Silences(CMapFinding finding) => finding.Province > 0 && _quiet.Contains((finding.Check, finding.Province));

	/// <summary>The line that would silence a finding, or null for one of a file as a whole, which none can.</summary>
	public static string? LineFor(CMapFinding finding) => finding.Province > 0 ? $"{CMapChecks.Name(finding.Check)} = {finding.Province}" : null;

	/// <summary>The lines that silence nothing any more: what they were for is mended.</summary>
	public IEnumerable<string> Idle(IEnumerable<CMapFinding> found)
	{
		var still = found.Select(one => (one.Check, one.Province)).ToHashSet();
		return _quiet.Where(one => !still.Contains(one)).OrderBy(one => one).Select(one => $"{CMapChecks.Name(one.Item1)} = {one.Item2}");
	}
}
