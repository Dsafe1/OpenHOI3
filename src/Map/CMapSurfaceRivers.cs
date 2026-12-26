using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Map.Cache;
using OpenHOI3.Content.Shaders;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>The rivers' meshes (<c>docs/mechanics/mapdraw.md</c>, section 4), made as the map is, and made anew where the map editor draws one.</summary>
public partial class CMapSurface
{
	/// <summary>
	/// The rivers traced out of the map's river bitmap and made into strips as the original makes them at the map's build
	/// (FINDINGS-mapdraw.md, C.6), drawn through river.fx at every height, a tile's rivers - by the tile of their source - in
	/// one mesh, and the mouths in another through river_exit.dds. *Ours*: the sources are read from the bitmap, where the
	/// original takes them from map.bin's list, which holds the same pixels in the same order while that cache is the map's.
	/// </summary>
	private void BuildRivers()
	{
		if (_map.RiversFile is not { } file)
		{
			return;
		}
		void Warn(string problem) => GD.PushWarning($"map: {problem}");
		byte[] raster = CRiverTracer.Raster(CBitmapFile.Read(file));
		BuildRivers(raster, CMapBin.RiverSources(_cache, raster, _map.Width, _map.Height, Warn), _map.IsWaterPixel);
	}

	/// <summary>The rivers of another picture put in the place of those drawn: the map editor's, as it changes it (<c>docs/maprivers.md</c>, section 3).</summary>
	/// <param name="raster">The picture's numbers, y counting from the south.</param>
	public void SetRivers(byte[] raster, Func<int, int, bool> isWater)
	{
		var gone = _rivers.GetChildren().OfType<MeshInstance3D>().ToHashSet();
		_copied.RemoveAll(one => gone.Contains(one.Instance));
		_culling.Remove(gone);
		foreach (MeshInstance3D instance in gone)
		{
			Mesh? mesh = instance.Mesh;
			instance.Mesh = null;
			instance.MaterialOverride = null;
			_rivers.RemoveChild(instance);
			instance.QueueFree();
			mesh?.Dispose();
		}
		BuildRivers(raster, CMapBin.BitmapSources(raster, _map.Width, _map.Height), isWater);
		if (_camera is { } camera)
		{
			ApplyCopies(camera);
		}
	}

	/// <summary>The materials of the rivers and of their mouths, made with the first and kept for those drawn after.</summary>
	private ShaderMaterial[]? _riverBodies, _riverMouths;

	private void BuildRivers(byte[] raster, IReadOnlyList<(int X, int Y)> sources, Func<int, int, bool> isWater)
	{
		var effect = _gui.Effects.Get(RiverFile, RiverTechnique, EShaderTarget.Spatial, device: RiverStates, shared: TimedShared);
		if (effect.Shader is null)
		{
			return;
		}
		CGodotShader?[] translations = { effect.Translation };
		Texture2D? water = File("colormap_water.dds");
		Texture2D? exitPicture = File("river_exit.dds");
		void Common(ShaderMaterial material)
		{
			// The colour map's size twice, the texture kept at the picture's own size - ours, as the land's.
			float width = water?.GetWidth() ?? 1, height = water?.GetHeight() ?? 1;
			Set(material, translations, "ColorMapWidth", width);
			Set(material, translations, "ColorMapHeight", height);
			Set(material, translations, "ColorMapTextureWidth", width);
			Set(material, translations, "ColorMapTextureHeight", height);
			Set(material, translations, "MapWidth", (float)_map.Width);
			Set(material, translations, "MapHeight", (float)_map.Height);
			Set(material, translations, "AbsoluteWorldMatrix", Matrix(CD3DMatrix.Translation(0, 0, 0)));
			SetTexture(material, translations, "tex1", File("river_movement.tga"));
			SetTexture(material, translations, "tex3", water);
			// Ours: the map's distance fields, where the river's effect reads them - an enhanced mod's border shown
			// through a river along it (CMapSurfaceFields).
			BindFields(material, translations, water: false);
			SetFigures(material, translations, FiguresGiven);
		}
		ShaderMaterial[] bodies = _riverBodies ??= CopyMaterials(effect.Shader, translations, RiverPriority, material =>
		{
			Common(material);
			SetTexture(material, translations, "tex0", File("river_body.tga"));
		});
		List<CRiverPiece> pieces = CRiverTracer.Trace(raster, _map.Width, _map.Height, sources, isWater, problem => GD.PushWarning($"map: {problem}"));
		float frameWidth = exitPicture is { } picture ? 128f / picture.GetWidth() : 0.25f;
		List<CRiverStrip> strips = CRiverMeshes.Build(pieces, (x, y) => _map.IsSea(_map.ProvinceAt(x, y)), frameWidth);
		int columns = _map.Width / CQuadTile.Size + 1;
		var byTile = new SortedDictionary<int, List<int>>();
		for (int i = 0; i < pieces.Count; i++)
		{
			CRiverNode source = pieces[i].Nodes[0];
			int tile = source.X / CQuadTile.Size + columns * (source.Y / CQuadTile.Size);
			if (!byTile.TryGetValue(tile, out List<int>? list))
			{
				byTile[tile] = list = new List<int>();
			}
			list.Add(i);
		}
		foreach ((int tile, List<int> members) in byTile)
		{
			int middleX = tile % columns * CQuadTile.Size + CQuadTile.Size / 2;
			var vertices = new List<CRiverVertex>();
			var indices = new List<ushort>();
			var exitVertices = new List<CRiverVertex>();
			var exitIndices = new List<ushort>();
			int part = 0;
			void Flush()
			{
				if (indices.Count > 0)
				{
					AddCopied(_rivers, $"River{tile}_{part++}", RiverMesh(vertices, indices, effect.Translation), bodies, middleX, BaseLayer,
						Covers(vertices));
				}
				vertices.Clear();
				indices.Clear();
			}
			foreach (int i in members)
			{
				CRiverStrip strip = strips[i];
				if (vertices.Count + strip.Vertices.Count > MeshVertices)
				{
					Flush();
				}
				Append(vertices, indices, strip.Vertices);
				if (strip.Exit is { } exit)
				{
					Append(exitVertices, exitIndices, exit);
				}
			}
			Flush();
			if (exitIndices.Count > 0)
			{
				ShaderMaterial[] mouths = _riverMouths ??= CopyMaterials(effect.Shader, translations, RiverPriority, material =>
				{
					Common(material);
					SetTexture(material, translations, "tex0", exitPicture);
				});
				AddCopied(_rivers, $"RiverMouths{tile}", RiverMesh(exitVertices, exitIndices, effect.Translation), mouths, middleX, BaseLayer,
					Covers(exitVertices));
			}
		}
	}
}
