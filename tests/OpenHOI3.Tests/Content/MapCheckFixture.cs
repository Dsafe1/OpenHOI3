using System;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Mods;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// A map of six squares of ten pixels, three east by two north, north at the top:
///
///     4 5 6
///     1 2 3        6 is sea
///
/// all painted plains in the base game. The mod paints most of 2 as arctic forest, as a swamp of BlackICE's was. For the
/// tests of the map check and of the map inspector's views (<c>docs/mapinspector.md</c>).
/// </summary>
public abstract class MapCheckFixture : IDisposable
{
	protected const int Side = 10;
	protected const byte Plains = 7, Marsh = 8, Arctic = 9, Water = 254;

	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-mapcheck-" + Guid.NewGuid().ToString("N"));
	protected readonly string GameFolder;
	protected readonly string ModFolder;

	protected static (byte, byte, byte) ColourOf(int id) => ((byte)(id * 10), 0, 0);

	protected MapCheckFixture()
	{
		GameFolder = Path.Combine(_root, "game");
		ModFolder = Path.Combine(GameFolder, "tfh", "mod", "mine");
		Write(GameFolder, "map/default.map", "max_provinces = 7\nsea_starts = { 6 }\ndefinitions = \"definition.csv\"\nprovinces = \"provinces.bmp\"\n" +
			"adjacencies = \"adjacencies.csv\"\ncontinent = \"continent.txt\"\nregion = \"region.txt\"\nclimate = \"climate.bmp\"\n");
		Write(GameFolder, "map/definition.csv", "province;red;green;blue;x;x\n" + string.Concat(Enumerable.Range(1, 6).Select(id => $"{id};{id * 10};0;0;Row{id};x\n")));
		Write(GameFolder, "map/adjacencies.csv", "From;To;Type;Through;Comment\n1;3;sea;6;a strait\n-1;-1;;-1;-1\n");
		Write(GameFolder, "map/continent.txt", "land = {\n\t1 2 3\n\t4 5\n}\n");
		Write(GameFolder, "map/region.txt", "south = { 1 2 3 }\nnorth = {\n\t4\n\t5\n}\neverything = { 1 2 3 4 5 }\n");
		Write(GameFolder, "map/coastlines.txt", "strategic_resource_coastlines = { }\n");
		Write(GameFolder, "map/trees.txt", "");
		Write(GameFolder, "map/positions.txt", "1 = {\n\tbuilding_position = {\n\t\tair_base = { x=4.0 y=4.0 }\n\t}\n}\n");
		Write(GameFolder, "map/terrain.txt", "terrain = 256\ncategories = {\n\tocean = { is_water = yes }\n\tplains = { movement_cost = 1.0 }\n\tmarsh = { movement_cost = 2.0 }\n" +
			"\tarctic_forest = { temperature = -20 }\n}\nocean1 = { type = ocean color = { 254 } }\nplains1 = { type = plains color = { 7 } }\n" +
			"marsh1 = { type = marsh color = { 8 } }\narcticforest1 = {\n\ttype = arctic_forest\n\tcolor = { 9 }\n}\n");
		Picture(GameFolder, "map/provinces.bmp", (x, y) => ColourOf(Province(x, y)));
		Indexed(GameFolder, "map/terrain.bmp", (x, y) => Province(x, y) == 6 ? Water : Plains);
		Indexed(GameFolder, "map/rivers.bmp", (_, _) => 255);
		Indexed(GameFolder, "map/climate.bmp", (_, _) => 110);
		foreach (int id in new[] { 1, 2, 3, 4, 5 })
		{
			Write(GameFolder, $"history/provinces/{id} - Place{id}.txt", $"owner = GER\ncontroller = GER\nterrain = plains\n");
		}
	}

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	protected static int Province(int x, int y) => x / Side + 1 + (y / Side) * 3;

	protected static void Write(string folder, string relative, string text)
	{
		string path = Path.Combine(folder, relative.Replace('/', Path.DirectorySeparatorChar));
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllBytes(path, Encoding.Latin1.GetBytes(text));
	}

	/// <summary>A picture by what stands at each pixel, y counting north: stored with the north first, as the game's are.</summary>
	protected static void Picture(string folder, string relative, Func<int, int, (byte, byte, byte)> at)
	{
		Write(folder, relative, "");
		File.WriteAllBytes(Path.Combine(folder, relative), TestBitmap.Rgb24(3 * Side,
			Enumerable.Range(0, 2 * Side).Select(row => Enumerable.Range(0, 3 * Side).Select(x => at(x, 2 * Side - 1 - row)).ToArray()).ToArray()));
	}

	protected static void Indexed(string folder, string relative, Func<int, int, byte> at)
	{
		Write(folder, relative, "");
		File.WriteAllBytes(Path.Combine(folder, relative), TestBitmap.Indexed8(3 * Side,
			Enumerable.Range(0, 2 * Side).Select(row => Enumerable.Range(0, 3 * Side).Select(x => at(x, 2 * Side - 1 - row)).ToArray()).ToArray()));
	}

	protected CDirectorySettings Game() => CDirectorySettings.At(GameFolder);

	/// <summary>The mod laid over the game: its folder is in place once a test has written into it.</summary>
	protected CDirectorySettings Modded()
	{
		Write(ModFolder, "readme.txt", "mine");
		Write(GameFolder, "tfh/mod/mine.mod", "name = \"Mine\"\npath = \"tfh/mod/mine\"\n");
		return Game().WithMod("Mine") ?? throw new InvalidOperationException("the mod was not found");
	}

	/// <summary>Most of 2 painted arctic forest, the rest marsh, and its history saying marsh.</summary>
	protected void PaintTheSwamp()
	{
		Indexed(ModFolder, "map/terrain.bmp", (x, y) => Province(x, y) switch { 6 => Water, 2 => x < 16 ? Arctic : Marsh, _ => Plains });
		Write(ModFolder, "history/provinces/2 - Place2.txt", "owner = GER\n\nterrain = marsh\n");
	}
}
