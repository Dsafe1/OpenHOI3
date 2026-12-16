using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.MapCheck;

/// <summary>
/// The map check (<c>docs/mapinspector.md</c>, section 5): what looks wrong in a map's files, each told in a sentence for
/// whoever paints the map, with the place to mend it. Every figure here is ours; section 2 of the document has what each
/// finds in BlackICE and in the base game, which they were chosen by.
/// </summary>
public static class CMapChecks
{
	/// <summary>How many degrees off its neighbours a province's paint has to make it.</summary>
	public const double Apart = 10;

	/// <summary>And how near them its history's terrain would have kept it.</summary>
	public const double Near = Apart / 2;

	/// <summary>How far outside the box about its pixels a building of a province may stand, in pixels.</summary>
	public const double BuildingReach = 10;

	/// <summary>A piece of fewer pixels than this, apart from the rest, is a slip of the brush.</summary>
	public const int Stray = 4;

	/// <summary>A check's name as the silencing file and the command line write it: <c>painted_temperature</c>.</summary>
	public static string Name(EMapCheck check) => Regex.Replace(check.ToString(), "(?<!^)([A-Z])", "_$1").ToLowerInvariant();

	/// <summary>The check of a name, or null.</summary>
	public static EMapCheck? Named(string name) =>
		Enum.GetValues<EMapCheck>().Cast<EMapCheck?>().FirstOrDefault(check => Name(check!.Value).Equals(name, StringComparison.OrdinalIgnoreCase));

	/// <summary>A kind of finding as the list heads it.</summary>
	public static string Title(EMapCheck check) => check switch
	{
		EMapCheck.PaintedTemperature => "Painted too cold or too warm",
		EMapCheck.UnknownTerrain => "Unknown terrain in the history file",
		EMapCheck.BuildingFarAway => "Building far from its province",
		EMapCheck.UnitsOutside => "Units stand outside the province",
		EMapCheck.NameOutside => "Name written outside the province",
		EMapCheck.StrayPixels => "Stray pixels",
		EMapCheck.NoPixels => "No pixels on the map",
		EMapCheck.NoRegion => "In no region",
		EMapCheck.NoContinent => "On no continent",
		EMapCheck.NoHistory => "No history file",
		EMapCheck.SeveralHistories => "Several history files",
		EMapCheck.SeaPaintedAsLand => "Sea painted as land",
		EMapCheck.CoastDiffers => "Coast painted elsewhere",
		EMapCheck.PortOnLand => "Port on land",
		EMapCheck.RiverPaint => "River painted wrongly",
		EMapCheck.UnitsOnRiver => "Units stand on a river",
		EMapCheck.RiverOneWay => "River crossing one way only",
		EMapCheck.RiverElsewhere => "River crossing with no river on the border",
		EMapCheck.RiverUncounted => "River along a border that is no crossing",
		_ => "Faults in the map files",
	};

	/// <summary>Everything found, kind by kind and within a kind by the province's number.</summary>
	public static List<CMapFinding> Run(CMapFacts facts, CMapSources sources)
	{
		List<CMapFinding> found = Of(facts, sources, Enumerable.Range(1, Math.Max(0, facts.Count - 1)));
		found.AddRange(facts.Problems.Select(said => Located(facts, sources, FromLoader(said))));
		return InOrder(found);
	}

	/// <summary>Findings as they are listed.</summary>
	internal static List<CMapFinding> InOrder(IEnumerable<CMapFinding> found) => found.OrderBy(one => one.Check).ThenBy(one => one.Province).ToList();

	/// <summary>What is found of some provinces alone, the files' own faults left out.</summary>
	internal static List<CMapFinding> Of(CMapFacts facts, CMapSources sources, IEnumerable<int> provinces)
	{
		var found = new List<CMapFinding>();
		CMap map = facts.Map;
		HashSet<int> all = provinces.ToHashSet();
		Rivers(facts, sources, all, found);
		foreach (int id in all)
		{
			if (!facts.OnMap(id))
			{
				// A number definition.csv skips is the loader's to report.
				if (facts.Defined(id).Line > 0)
				{
					found.Add(new CMapFinding(EMapCheck.NoPixels, id, "definition.csv has a colour for it, but no pixel of provinces.bmp is that colour. A province split off takes its number.",
						sources.Definition(id)));
				}
				continue;
			}
			if (facts.OffCoast(id) is { Count: > 0 } off)
			{
				found.Add(new CMapFinding(EMapCheck.CoastDiffers, id, $"{Count(off.Count, "pixel")} of it {(off.Count == 1 ? "is" : "are")} {(facts.IsSea(id) ? "sea in provinces.bmp and land" : "land in provinces.bmp and water")} in terrain.bmp.",
					sources.Picture("terrain", "terrain.bmp", off.First % map.Width, off.First / map.Width)));
			}
			if (facts.IsSea(id))
			{
				if (facts.Terrain(id) is { IsWater: false } ground)
				{
					CMapPosition unit = facts.Unit(id);
					found.Add(new CMapFinding(EMapCheck.SeaPaintedAsLand, id, $"It is sea, but the terrain painted where its units stand is {ground.Name}.",
						sources.Picture("terrain", "terrain.bmp", unit.X, unit.Y)));
				}
				continue;
			}
			// A province the editor made is in no file yet: what its files say of it is looked at once they are written.
			bool written = id < map.ProvinceCount;
			Temperature(facts, sources, id, found);
			if (written)
			{
				History(facts, sources, id, found);
			}
			Places(facts, sources, id, found);
			foreach (CMapPiece piece in facts.Pieces(id).Skip(1).Where(piece => piece.Pixels < Stray))
			{
				found.Add(new CMapFinding(EMapCheck.StrayPixels, id, $"{Count(piece.Pixels, "pixel")} of its colour {(piece.Pixels == 1 ? "lies" : "lie")} apart from it.",
					sources.Picture("provinces", "provinces.bmp", piece.X, piece.Y), $"{piece.X},{piece.Y}"));
			}
			if (written && sources.Regions(id).Count == 0)
			{
				found.Add(new CMapFinding(EMapCheck.NoRegion, id, "No region lists it.", sources.RegionFile));
			}
			if (written && map.Continents[id].Length == 0)
			{
				found.Add(new CMapFinding(EMapCheck.NoContinent, id, "No continent lists it.", sources.Continent(id)));
			}
		}
		return found;
	}

	/// <summary>The rivers (<c>docs/maprivers.md</c>, section 2): a border's finding is the province's the crossing is from, or of the lower number.</summary>
	private static void Rivers(CMapFacts facts, CMapSources sources, HashSet<int> provinces, List<CMapFinding> found)
	{
		int width = facts.Map.Width;
		CFilePlace At(int x, int y) => sources.Picture("rivers", "rivers.bmp", x, y);
		foreach (CRiverFault fault in facts.Rivers.Faults.Where(fault => provinces.Contains(facts.Raster[fault.At])))
		{
			(int x, int y) = (fault.At % width, fault.At / width);
			found.Add(new CMapFinding(EMapCheck.RiverPaint, facts.Raster[fault.At], fault.Kind switch
			{
				ERiverFault.Ring => "A river goes round in a ring here. The original would follow it for ever and never finish loading.",
				ERiverFault.NoSource => $"{Count(fault.Pixels, "river pixel")} here that no source leads to: not drawn, but whoever walks over {(fault.Pixels == 1 ? "it" : "them")} crosses a river.",
				ERiverFault.LoneSource => "A river's source with no river beside it: nothing is drawn.",
				ERiverFault.StopsShort => "A river ends here a pixel or two short of another, with no junction to join them.",
				_ => "A river's junction here has no river beyond it.",
			}, At(x, y), $"{x},{y}"));
		}
		foreach (int id in provinces.Where(id => id < facts.Count))
		{
			if (facts.Rivers.UnitsOnRiver(id))
			{
				CMapPosition unit = facts.Unit(id);
				found.Add(new CMapFinding(EMapCheck.UnitsOnRiver, id, "Its units stand on a river pixel, so every way out of it is a river crossing.", sources.Position(id, "unit") ?? At(unit.X, unit.Y)));
			}
			foreach (int other in facts.IsLand(id) ? facts.Neighbours(id) : Array.Empty<int>())
			{
				if (facts.Rivers.Border(id, other) is not { } border)
				{
					continue;
				}
				CProvinceWay way = border.From(id);
				(EMapCheck Check, string Text)? said = border.Kind switch
				{
					ERiverBorder.OneWay when way.IsRiver => (EMapCheck.RiverOneWay, $"The way to {Where(facts, other)} is a river crossing, the way back is none."),
					ERiverBorder.Elsewhere when id < other => (EMapCheck.RiverElsewhere, $"The way to {Where(facts, other)} is a river crossing, and back, but no river touches their border."),
					ERiverBorder.Uncounted when id < other => (EMapCheck.RiverUncounted, $"A river runs all along the border with {Where(facts, other)}, but no way over it is a crossing."),
					_ => null,
				};
				if (said is { } one)
				{
					// A row that makes it a crossing has no pixel, and is none of these.
					CMapPosition unit = facts.Unit(id);
					found.Add(new CMapFinding(one.Check, id, one.Text, way.Met is { } met ? At(met.X, met.Y) : At(unit.X, unit.Y), other.ToString(CultureInfo.InvariantCulture)));
				}
			}
		}
	}

	private static void Temperature(CMapFacts facts, CMapSources sources, int id, List<CMapFinding> found)
	{
		if (!facts.TerrainsDiffer(id) || facts.NeighbourBase(id) is not { } about)
		{
			return;
		}
		double off = facts.Base(id) - about;
		if (Math.Abs(off) < Apart || Math.Abs(facts.BaseByHistory(id) - about) >= Near)
		{
			return;
		}
		IReadOnlyList<CPaintShare> painted = facts.Painted(id);
		CTerrain? paint = facts.Terrain(id);
		CTerrain said = facts.HistoryTerrain(id)!;
		string shares = painted.Count == 0 ? "" : " (" + string.Join(", ", painted.Take(3).Select(share => $"{share.Terrain.Name} {share.Pixels}")) + " pixels)";
		string text = $"Its paint makes it {Math.Round(Math.Abs(off)):0} degrees {(off < 0 ? "colder" : "warmer")} than its neighbours: " +
			$"it is painted {paint?.Name ?? "with no terrain"}{shares}, while its history file says {said.Name}. The weather goes by the paint.";
		CFilePlace place = painted.Count > 0 ? sources.Paint(painted[0].Index).Place : sources.Terrain(paint?.Name ?? "");
		found.Add(new CMapFinding(EMapCheck.PaintedTemperature, id, text, place));
	}

	private static void History(CMapFacts facts, CMapSources sources, int id, List<CMapFinding> found)
	{
		if (facts.HistoryFile(id) is not { } file)
		{
			string? left = facts.LeftOut.FirstOrDefault(path => CMapFacts.LeadingId(Path.GetFileName(path)) == id);
			found.Add(left is null
				? new CMapFinding(EMapCheck.NoHistory, id, "It has no file in history/provinces, so nobody owns it.", sources.Definition(id))
				: new CMapFinding(EMapCheck.NoHistory, id, $"The game does not read its file '{Path.GetFileName(left)}', so nobody owns it: " +
					"a file name may hold plain letters only, no accents.", new CFilePlace(left)));
			return;
		}
		if (file.Others.Count > 0)
		{
			found.Add(new CMapFinding(EMapCheck.SeveralHistories, id, $"The game reads more than one file for it: {string.Join(", ", file.Others.Append(file.Relative))}.",
				new CFilePlace(file.Path)));
		}
		if (file.Terrain is { } terrain && facts.HistoryTerrain(id) is null)
		{
			found.Add(new CMapFinding(EMapCheck.UnknownTerrain, id, $"Its history file gives it the terrain '{terrain}', which terrain.txt does not have.",
				new CFilePlace(file.Path, file.TerrainLine)));
		}
	}

	private static void Places(CMapFacts facts, CMapSources sources, int id, List<CMapFinding> found)
	{
		CMap map = facts.Map;
		CMapPosition unit = facts.Unit(id);
		if (facts.ProvinceAt(unit.X, unit.Y) is var under && (under != id || Outside(map, unit.Y)))
		{
			found.Add(new CMapFinding(EMapCheck.UnitsOutside, id, $"Its units stand in {Where(facts, under)}, not in it.{Centre(sources, id, "unit")}",
				sources.Position(id, "unit") ?? sources.Definition(id)));
		}
		// A small island's name is written in the sea beside it on purpose: told of only where no land of the province is left
		// in the square its terrain is counted in, so that the terrain comes from one pixel instead.
		CMapPosition text = facts.Text(id);
		if (facts.ProvinceAt(text.X, text.Y) != id && facts.TerrainBitmap is not null && facts.Painted(id).Count == 0)
		{
			found.Add(new CMapFinding(EMapCheck.NameOutside, id, $"Its name is written so far from it, in {Where(facts, facts.ProvinceAt(text.X, text.Y))}, that none of its " +
				$"land is in the square around the name its terrain is counted in.{Centre(sources, id, "text_position")}",
				sources.Position(id, "text_position") ?? sources.Definition(id)));
		}
		CProvinceShape shape = facts.Shape(id);
		foreach (CBuildingPosition building in facts.Buildings(id))
		{
			// The water its point falls on is the sea a port opens onto; far from the province it is another finding's.
			if (building.Building == "naval_base" && Away(shape, building.X, building.Y) <= BuildingReach && !facts.IsSea(facts.ProvinceAt((int)building.X, (int)building.Y))
				&& facts.Neighbours(id).Any(facts.IsSea))
			{
				found.Add(new CMapFinding(EMapCheck.PortOnLand, id, "Its naval_base stands on land, so its port opens onto no sea.", sources.Position(id, building.Building) ?? sources.Definition(id)));
			}
			double away = Away(shape, building.X, building.Y);
			if (away > BuildingReach)
			{
				found.Add(new CMapFinding(EMapCheck.BuildingFarAway, id, $"Its {building.Building} is drawn {away.ToString("N0", CultureInfo.InvariantCulture)} pixels away from it.",
					sources.Position(id, building.Building) ?? sources.Definition(id), building.Building));
			}
		}
	}

	/// <summary>Said where a point is the middle of the province's box because positions.txt gives none.</summary>
	private static string Centre(CMapSources sources, int id, string key) =>
		sources.Position(id, key) is null ? $" positions.txt gives it no {key}, so the middle of the box about it is taken." : "";

	private static bool Outside(CMap map, int y) => y < 0 || y >= map.Height;

	private static string Where(CMapFacts facts, int id) => id == 0 ? "no province" : $"{id} {facts.Name(id)}";

	/// <summary>How far a point is from the box about a province's pixels.</summary>
	public static double Away(CProvinceShape shape, double x, double y)
	{
		double east = Math.Max(0, Math.Max(shape.MinX - x, x - shape.MaxX)), north = Math.Max(0, Math.Max(shape.MinY - y, y - shape.MaxY));
		return Math.Sqrt(east * east + north * north);
	}

	/// <summary>A colour no province has, given the first pixel of it: the loader says only how many there are.</summary>
	private static CMapFinding Located(CMapFacts facts, CMapSources sources, CMapFinding finding)
	{
		Match colour = Regex.Match(finding.Text, @"pixels? of colour (\d+) (\d+) (\d+) match");
		if (!colour.Success || !File.Exists(finding.Place.Path))
		{
			return finding;
		}
		byte red = byte.Parse(colour.Groups[1].Value, CultureInfo.InvariantCulture), green = byte.Parse(colour.Groups[2].Value, CultureInfo.InvariantCulture),
			blue = byte.Parse(colour.Groups[3].Value, CultureInfo.InvariantCulture);
		return facts.FirstPixel(red, green, blue) is { } at ? finding with { Place = sources.Picture("provinces", "provinces.bmp", at.X, at.Y) } : finding;
	}

	internal static string Count(int number, string what) => $"{number} {what}{(number == 1 ? "" : "s")}";

	/// <summary>
	/// A line of the loader's as a finding: its file and line taken off its front. What tells two maps' apart leaves out how
	/// many pixels it speaks of, which a border moved anywhere changes.
	/// </summary>
	internal static CMapFinding FromLoader(string said)
	{
		Match place = Regex.Match(said, @"^((?:[A-Za-z]:)?[^:]*?)(?::(\d+))?: (.*)$", RegexOptions.Singleline);
		string path = place.Success ? place.Groups[1].Value : "";
		string text = place.Success ? place.Groups[3].Value : said;
		int line = place.Success && place.Groups[2].Success ? int.Parse(place.Groups[2].Value, CultureInfo.InvariantCulture) : 0;
		text = Regex.Replace(text, @"^1 pixels of (.*) match no row (.*) belong to", "1 pixel of $1 matches no row $2 belongs to");
		string shown = text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;
		return new CMapFinding(EMapCheck.MapFiles, 0, shown.TrimEnd('.') + ".", new CFilePlace(path, line),
			Path.GetFileName(path) + ": " + Regex.Replace(Regex.Match(text, @"of colour [\d ]+") is { Success: true } colour ? colour.Value : text, @"^\d+ pixels", "pixels"));
	}
}
