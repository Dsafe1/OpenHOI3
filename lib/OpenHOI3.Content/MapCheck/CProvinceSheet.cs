using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Content.MapCheck;

/// <summary>
/// Everything the map files say of one province, in words, each with its file and line (<c>docs/mapinspector.md</c>, section
/// 3): what the inspector's window draws and the command line prints.
/// </summary>
public sealed class CProvinceSheet
{
	private CProvinceSheet(int province, string title, IReadOnlyList<CSheetPart> parts)
	{
		Province = province;
		Title = title;
		Parts = parts;
	}

	public int Province { get; }

	/// <summary>Its number and name.</summary>
	public string Title { get; }

	public IReadOnlyList<CSheetPart> Parts { get; }

	/// <param name="name">What the game calls it, or null for what its files do.</param>
	/// <param name="world">A world of the same map, which the season's temperatures are worked out by; null leaves them out.</param>
	public static CProvinceSheet Of(CMapCheckReport report, int id, string? name = null, CGameState? world = null)
	{
		CMapFacts facts = report.Facts;
		CMapSources sources = report.Sources;
		var parts = new List<CSheetPart>();
		void Part(string title, List<CSheetRow> rows)
		{
			if (rows.Count > 0)
			{
				parts.Add(new CSheetPart(title, rows));
			}
		}
		Part("To look at", report.All.Where(one => one.Province == id).Select(one => new CSheetRow(CMapChecks.Title(one.Check),
			one.Text + (report.Old.Contains(one) ? " (The base game has it too.)" : report.Silenced.Contains(one) ? " (Silenced by the mod.)" : ""),
			one.Place, Amiss: report.New.Contains(one))).ToList());
		Part("Province", Who(facts, sources, id));
		if (facts.OnMap(id))
		{
			Part("Terrain", Terrain(facts, sources, id));
			Part("Temperature", Temperature(facts, sources, id));
			if (world is not null && id < world.Provinces.Count)
			{
				Part("Temperature it is drawn to, by season", Seasons(facts, world, world.Provinces[id]));
			}
			Part("Places", Places(facts, sources, id));
			Part("Neighbours", Neighbours(facts, sources, id));
			Part("Belongs to", Belongs(facts, sources, id));
		}
		return new CProvinceSheet(id, $"{id} {(string.IsNullOrEmpty(name) ? facts.Name(id) : name)}", parts);
	}

	private static List<CSheetRow> Who(CMapFacts facts, CMapSources sources, int id)
	{
		CMap map = facts.Map;
		(string defined, int line) = facts.Defined(id);
		var rows = new List<CSheetRow>
		{
			id >= map.ProvinceCount ? new("definition.csv", $"{defined}, a row of its own once it is saved")
				: new("definition.csv", line == 0 ? "no row" : defined.Length > 0 ? defined : "no name", sources.Definition(id), Amiss: line == 0),
		};
		if (!facts.OnMap(id))
		{
			return rows;
		}
		bool sea = facts.IsSea(id);
		if (facts.HistoryFile(id) is { } file)
		{
			rows.Add(new CSheetRow("History file", file.Title, sources.History(id)));
			rows.Add(new CSheetRow("Owner", file.Owner ?? "none", sources.History(id, one => one.OwnerLine)));
			if (file.Controller is { } controller && controller != file.Owner)
			{
				rows.Add(new CSheetRow("Controller", controller, sources.History(id, one => one.ControllerLine)));
			}
		}
		else if (!sea)
		{
			rows.Add(new CSheetRow("History file", "none", Amiss: true));
		}
		IReadOnlyList<CMapPiece> pieces = facts.Pieces(id);
		rows.Add(new CSheetRow("Kind", sea ? "sea" : "land"));
		rows.Add(new CSheetRow("Size", CMapChecks.Count(facts.Shape(id).PixelCount, "pixel") +
			(pieces.Count > 1 ? $" in {pieces.Count} pieces: {string.Join(", ", pieces.Take(8).Select(piece => piece.Pixels))}{(pieces.Count > 8 ? ", ..." : "")}" : "")));
		return rows;
	}

	private static List<CSheetRow> Terrain(CMapFacts facts, CMapSources sources, int id)
	{
		var rows = new List<CSheetRow>();
		CTerrain? painted = facts.Terrain(id);
		CTerrain? said = facts.HistoryTerrain(id);
		rows.Add(new CSheetRow("In the game", (said ?? painted)?.Name ?? "none"));
		if (facts.HistoryFile(id)?.Terrain is { } written)
		{
			rows.Add(new CSheetRow("By its history file", written, sources.History(id, one => one.TerrainLine), Amiss: said is null));
		}
		// Another terrain than the history file's is no fault in itself: it is where the weather is another by it.
		rows.Add(new CSheetRow("By its paint", painted?.Name ?? "none", Amiss: facts.TerrainsDiffer(id) && Math.Abs(facts.Base(id) - facts.BaseByHistory(id)) >= CMapChecks.Near));
		foreach (CPaintShare share in facts.Painted(id).Take(5))
		{
			(CFilePlace place, string entry) = sources.Paint(share.Index);
			rows.Add(new CSheetRow("", $"{share.Terrain.Name}: {CMapChecks.Count(share.Pixels, "pixel")}, mostly colour {share.Index}{(entry.Length > 0 ? $" ({entry})" : "")}", place));
		}
		return rows;
	}

	private static List<CSheetRow> Temperature(CMapFacts facts, CMapSources sources, int id)
	{
		CMapPosition unit = facts.Unit(id);
		int climate = facts.Climate(id);
		double fromClimate = CProvinceWeather.MapBase(climate, null).Raw / (double)CFixedPoint.Scale;
		if (facts.ClimateOf(id) is { } season)
		{
			return Climate(facts, sources, id, season);
		}
		CTerrain? painted = facts.Terrain(id);
		var rows = new List<CSheetRow>
		{
			new("Base", Degrees(facts.Base(id))),
			new("  from the climate", $"{Degrees(fromClimate)}, colour {climate} where its units stand" + (facts.HasClimates ? $", which {CClimateSeasonReader.FileName} names no climate for" : ""), sources.Picture("climate", "climate.bmp", unit.X, unit.Y), Amiss: facts.HasClimates),
			new("  from its paint", painted is null ? "nothing" : $"{Signed(painted.Temperature.Raw / (double)CFixedPoint.Scale)}, {painted.Name}",
				painted is null ? null : sources.Terrain(painted.Name)),
		};
		if (facts.NeighbourBase(id) is { } about && facts.IsLand(id))
		{
			rows.Add(new CSheetRow("Its neighbours", Degrees(about), Amiss: Math.Abs(facts.Base(id) - about) >= CMapChecks.Apart));
		}
		if (facts.TerrainsDiffer(id) && facts.HistoryTerrain(id) is { } said && Math.Abs(facts.Base(id) - facts.BaseByHistory(id)) >= 0.05)
		{
			rows.Add(new CSheetRow($"Were it painted {said.Name}", Degrees(facts.BaseByHistory(id))));
		}
		return rows;
	}

	/// <summary>The climate of the mod's that a province is painted with and its weather region, which together give its weather.</summary>
	private static List<CSheetRow> Climate(CMapFacts facts, CMapSources sources, int id, CClimateSeason climate)
	{
		CMapPosition unit = facts.Unit(id);
		CWeatherRegion? region = facts.WeatherRegion(id);
		var rows = new List<CSheetRow>
		{
			new("Climate", climate.Name, sources.Climate(climate.Name)),
			new("  painted with", $"number {facts.Climate(id)} where its units stand", sources.Picture("climate", "climate.bmp", unit.X, unit.Y)),
			new("Weather region", region is null ? "none: its climate's weather" : region.Name + (region.GivesTemperatures ? ", with temperatures of its own"
				: ", with its climate's temperatures"), region is null && facts.WeatherRegions.Count == 0 ? null : sources.WeatherRegion(region)),
			new("Middle of its year", $"{Degrees(facts.Base(id))}, before the climates about it are blended in"),
		};
		if (facts.NeighbourBase(id) is { } about && facts.IsLand(id))
		{
			rows.Add(new CSheetRow("Its neighbours", Degrees(about)));
		}
		return rows;
	}

	/// <summary>The middle days of January, April, July and October, counted from nought.</summary>
	private static readonly (int Month, string Name)[] MiddleMonths = { (0, "Mid-January"), (3, "Mid-April"), (6, "Mid-July"), (9, "Mid-October") };

	/// <summary>
	/// What an enhanced game's year draws a province to at four times of it, before its years' and spells' own warmth: of its
	/// climate as it is painted now, blended with those about it where the map has been read with that climate; null where its
	/// year is the original's seasons.
	/// </summary>
	private static List<CSheetRow>? AlongTheYear(CMapFacts facts, CGameState world, CProvince province, CProvince plain)
	{
		CClimateSeason? climate = facts.ClimateOf(province.Id);
		bool blended = climate is not null && facts.Climate(province.Id) == province.ClimateIndex && province.ClimateTemperatures is not null;
		plain.ClimateTemperatures = blended ? province.ClimateTemperatures : null;
		var rows = new List<CSheetRow>();
		foreach ((int month, string name) in MiddleMonths)
		{
			CSeasonDay season = CSeasonDay.Of(world, plain, CClimateFigure.MiddleOfMonth[month]);
			long day, night;
			if (climate is not null)
			{
				CProvinceWeather.ClimateTemperature(plain, climate, season, out day, out night);
			}
			else if (!CProvinceWeather.AlongTheCurve(world, plain, CDaylight.Latitude(world, plain), season, out day, out night))
			{
				return null;
			}
			rows.Add(new CSheetRow(name, $"{Degrees(day / (double)CFixedPoint.Scale)}, {Degrees((day - night) / (double)CFixedPoint.Scale)} by night"));
		}
		if (climate is not null && !blended && province.ClimateTemperatures is not null)
		{
			rows.Add(new CSheetRow("", "Its climate's alone: the climates about it are blended in once the map is saved and read again."));
		}
		return rows;
	}

	/// <summary>
	/// The temperature each season pulls it toward, by day and by night, in a clear sky over ground that is not frozen - by
	/// the rule the game's weather goes by (<see cref="CProvinceWeather.BaseTemperature(CGameState, CProvince)"/>).
	/// </summary>
	private static List<CSheetRow> Seasons(CMapFacts facts, CGameState world, CProvince province)
	{
		// Of no number, so that nothing kept of the province as the map was read is taken for it.
		var plain = new CProvince(0, province.Name, province.IsSea)
		{
			BaseTemperature = CProvinceWeather.MapBase(facts.Climate(province.Id), facts.Terrain(province.Id)), ClimateIndex = facts.Climate(province.Id), PositionX = province.PositionX, PositionY = province.PositionY,
			CentreX = province.CentreX, CentreY = province.CentreY, IsNorthern = province.IsNorthern,
		};
		if (AlongTheYear(facts, world, province, plain) is { } year)
		{
			return year;
		}
		string At(int season, bool night)
		{
			plain.Climate = season;
			plain.IsNight = night;
			return Degrees(CProvinceWeather.BaseTemperature(world, plain) / (double)CFixedPoint.Scale);
		}
		var rows = new List<CSheetRow>();
		// The tropics, and in the original the whole south, have one season.
		bool seasons = CDaylight.Latitude(world, plain) > 250;
		foreach ((int season, string name) in seasons ? new[] { (5, "Winter"), (1, "Late winter"), (2, "Spring and autumn"), (3, "Summer") } : new[] { (3, "All year") })
		{
			rows.Add(new CSheetRow(name, $"{At(season, false)}, {At(season, true)} by night"));
		}
		return rows;
	}

	private static List<CSheetRow> Places(CMapFacts facts, CMapSources sources, int id)
	{
		CMap map = facts.Map;
		var rows = new List<CSheetRow>();
		void Add(string label, string key, double x, double y)
		{
			CFilePlace? place = sources.Position(id, key);
			double away = CMapChecks.Away(facts.Shape(id), x, y);
			rows.Add(new CSheetRow(label, $"{x.ToString("0.#", CultureInfo.InvariantCulture)}, {y.ToString("0.#", CultureInfo.InvariantCulture)}" +
				(place is null ? ", the middle of its box: positions.txt gives none" : "") +
				(away > 0 ? $", {away.ToString("N0", CultureInfo.InvariantCulture)} pixels outside its box" : ""), place, Amiss: away > CMapChecks.BuildingReach));
		}
		CMapPosition unit = facts.Unit(id), text = facts.Text(id);
		Add("Units", facts.IsSea(id) ? "text_position" : "unit", unit.X, unit.Y);
		if (facts.Rivers.UnitsOnRiver(id))
		{
			rows.Add(new CSheetRow("", "on a river pixel, so every way out is a crossing", sources.Picture("rivers", "rivers.bmp", unit.X, unit.Y), Amiss: true));
		}
		Add("Name", "text_position", text.X, text.Y);
		if (!facts.IsSea(id))
		{
			CMapPoint city = facts.City(id);
			Add("City", "city", city.X, city.Y);
			foreach (CBuildingPosition building in facts.Buildings(id))
			{
				Add(building.Building, building.Building, building.X, building.Y);
			}
			if (id < map.PortSea.Count && map.PortSea[id] > 0)
			{
				rows.Add(new CSheetRow("Port opens onto", $"{map.PortSea[id]} {facts.Name(map.PortSea[id])}", Goes: map.PortSea[id]));
			}
		}
		return rows;
	}

	/// <summary>Each way to a neighbour, and why a river is one: a row of adjacencies.csv, or the pixel its walk meets (<c>docs/maprivers.md</c>, section 1).</summary>
	private static List<CSheetRow> Neighbours(CMapFacts facts, CMapSources sources, int id) => facts.Neighbours(id).Select(to =>
	{
		CProvinceWay way = facts.Way(id, to);
		CRiverBorder? border = facts.Rivers.Border(id, to);
		string said = way.Kind switch
		{
			EProvinceEdgeKind.River => ", across a river" + (way.River is { } of ? $" ({of.Name})" : "") + (border?.Kind switch
			{
				ERiverBorder.OneWay => ", but the way back is not",
				ERiverBorder.Elsewhere => ", though none is on the border",
				_ => "",
			}),
			EProvinceEdgeKind.Crossing => way.Through > 0 ? $", crossing through {way.Through} {facts.Name(way.Through)}" : ", a crossing",
			EProvinceEdgeKind.Impassable => ", no way through",
			_ => border?.Kind switch
			{
				ERiverBorder.OneWay => ", no river, but the way back is across one",
				ERiverBorder.Uncounted => ", no crossing, though a river runs along the border",
				_ => way.Row is { } row ? $", {row}" : facts.IsSea(to) ? ", sea" : "",
			},
		};
		return new CSheetRow(to.ToString(CultureInfo.InvariantCulture), facts.Name(to) + said, way.Row is not null ? sources.Adjacency(id, to)
			: way.Met is { } met && border is not null ? sources.Picture("rivers", "rivers.bmp", met.X, met.Y) : null, Goes: to);
	}).ToList();

	private static List<CSheetRow> Belongs(CMapFacts facts, CMapSources sources, int id)
	{
		var rows = new List<CSheetRow>();
		string continent = id < facts.Map.Continents.Count ? facts.Map.Continents[id] : "";
		if (id >= facts.Map.ProvinceCount)
		{
			return rows;
		}
		if (!facts.IsSea(id))
		{
			rows.Add(new CSheetRow("Continent", continent.Length > 0 ? continent : "none", sources.Continent(id), Amiss: continent.Length == 0));
		}
		rows.AddRange(sources.Regions(id).Select(region => new CSheetRow("Region", region.Name, region.Place)));
		if (facts.Map.LowPressureZones.Any(zone => zone.Province == id))
		{
			rows.Add(new CSheetRow("Weather", "bad weather is born here (low_pressure_zones)"));
		}
		if (facts.Map.HighPressureZones.Contains(id))
		{
			rows.Add(new CSheetRow("Weather", "fair weather spreads from here (high_pressure_zones)"));
		}
		return rows;
	}

	private static string Degrees(double value) => value.ToString("0.0", CultureInfo.InvariantCulture) + "°";

	private static string Signed(double value) => value.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + "°";
}
