using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Map.Cache;
using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// The terrain-index pictures the land is drawn by, made anew for the tiles a change touched: the ground follows the brush
/// with no cache built (<c>docs/mapeditor.md</c>, section 2). The land's meshes hang on where water meets land alone, which the
/// editor does not change.
/// </summary>
public sealed class CGroundPictures
{
	private readonly CMapCacheSource _source;
	private readonly CProvincePixels _pixels;
	private readonly CCacheTiles _tiles;
	private readonly int[] _tileOf;
	private readonly CMapFacts _facts;

	public CGroundPictures(CMapFacts facts)
	{
		_facts = facts;
		CMap map = facts.Map;
		CTerrainReader.Definition definition = facts.Definition;
		bool[] hasEntry = definition.CategoryOfIndex.Select(category => category >= 0).ToArray();
		_source = new CMapCacheSource
		{
			Width = map.Width, Height = map.Height, Provinces = map.Raster.ToArray(),
			IsSea = Enumerable.Range(0, map.ProvinceCount).Select(map.IsSea).ToArray(),
			FirstRegion = new int[map.ProvinceCount], Neighbours = Array.Empty<int[]>(), Terrain = facts.TerrainBitmap!.NorthRaster(),
			// The editor's own arrays: a number's picture changed is seen here.
			Priority = definition.PriorityOfIndex ?? Enumerable.Repeat(-1, 256).ToArray(), HasEntry = hasEntry,
			WaterIndex = definition.CategoryOfIndex.Select(category => category >= 0 && definition.Categories[category].IsWater).ToArray(),
			PaletteSize = definition.PaletteSize, RiverSources = Array.Empty<(int, int)>(),
		};
		_pixels = new CProvincePixels(_source);
		_tiles = new CCacheTiles(_source, _pixels);
		_tileOf = new int[map.ProvinceCount];
		Array.Fill(_tileOf, -1);
		for (int tile = 0; tile < _tiles.Count; tile++)
		{
			foreach (int province in _tiles.Provinces(tile) ?? Array.Empty<int>())
			{
				_tileOf[province] = tile;
			}
		}
	}

	/// <summary>The tiles a change touched, the painted places taken over; every tile with a number whose look changed.</summary>
	public IReadOnlyCollection<int> Touched(CMapTouched change)
	{
		var tiles = new HashSet<int>();
		int width = _source.Width;
		IEnumerable<int> places = change.Colour is { } number ? Enumerable.Range(0, _source.Terrain.Length).Where(at => _source.Terrain[at] == number)
			: change.Picture == EMapPicture.Terrain ? change.Pixels : Array.Empty<int>();
		foreach (int at in places)
		{
			_source.Terrain[at] = _facts.TerrainBitmap!.StoredRow(_source.Height - 1 - at / width)[at % width];
			// A pixel is drawn with those west and north of it too: the ones east and south of a painted one change with it.
			foreach (int one in new[] { at, at + 1, at - width, at - width + 1 })
			{
				if (one >= 0 && one < _source.Provinces.Length && _tileOf[_source.Provinces[one]] is >= 0 and var tile && HasLand(tile))
				{
					tiles.Add(tile);
				}
			}
		}
		return tiles;
	}

	private bool HasLand(int tile) => _tiles.Provinces(tile)!.Any(_source.IsLand);

	/// <summary>A tile's picture as the land is drawn by it now.</summary>
	public CTerrainIndexTexture Build(int tile) => CTerrainIndexTexture.Build(_source, _pixels, _tiles.Provinces(tile)!);
}
