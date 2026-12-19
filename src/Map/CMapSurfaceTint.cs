using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace OpenHOI3.Map;

/// <summary>
/// A colour laid over each province, over the map as its mode draws it (<c>docs/mechanics/mapdraw.md</c>, section 8): the
/// land and its beaches drawn once more with their own meshes, and the sea's quad over the water, each pixel its
/// province's colour as strong as its alpha. Ours, for an enhanced game's weather figures shaded over the terrain
/// (<c>custommapmodes.md</c>, section 9); made the first time one is wanted, and drawn by no off-screen view.
/// </summary>
public partial class CMapSurface
{
	/// <summary>The shader parameters this file sets, each name made once: a name given as text is a new tracked
	/// StringName at every call, and set every frame they kept the collector busy (frontendlook.md, section 10).</summary>
	private static class ShaderNamesMapSurfaceTint
	{
		public static readonly Godot.StringName N_beach = "beach";
		public static readonly Godot.StringName N_by_pixel = "by_pixel";
		public static readonly Godot.StringName N_camera_place = "camera_place";
		public static readonly Godot.StringName N_map_projection = "map_projection";
		public static readonly Godot.StringName N_map_view = "map_view";
		public static readonly Godot.StringName N_pixel_colours = "pixel_colours";
		public static readonly Godot.StringName N_pixels = "pixels";
		public static readonly Godot.StringName N_province_ids = "province_ids";
		public static readonly Godot.StringName N_tint = "tint";
		public static readonly Godot.StringName N_view_projection = "view_projection";
	}

	private const string TintLandPath = "res://src/Map/MapTintLand.gdshader";
	private const string TintSeaPath = "res://src/Map/MapTintSea.gdshader";

	/// <summary>The tint's render layer, after the trees'.</summary>
	private const uint TintLayer = 1u << 15;

	/// <summary>
	/// Where the tint is sorted among the transparent meshes of its priority: after all of them, the beaches and the near
	/// water - a higher offset is drawn later. The other way the near water, drawn over it, hid the sea's whole. Its
	/// instances stand at their tiles' middles, thousands of units apart, so it is put well past any of those.
	/// </summary>
	private const float TintSorting = 100_000f;

	private readonly Image _tintImage = Image.CreateEmpty(LookupSize, LookupSize, false, Image.Format.Rgba8);
	private ImageTexture? _tintTexture;
	private Node3D? _tintNode;
	private readonly List<(CSurfaceTile Part, MeshInstance3D Instance)> _tintTiles = new();

	/// <summary>The shift each of <see cref="_tintTiles"/> was last placed at, which lags its tile's where it is not drawn.</summary>
	private readonly List<float> _tintPlaced = new();
	private readonly List<ShaderMaterial> _tintMaterials = new();
	private readonly byte[] _tintBytes = new byte[LookupSize * LookupSize * 4];
	private bool _tintShown;

	/// <summary>Whether the tint is made ahead with the ways and the sea's techniques, its first showing not to stop the map: an enhanced game's.</summary>
	public bool PreparesTint { get; set; }

	/// <summary>
	/// The colours laid over the provinces, or none. Copied: the caller may write into them again.
	/// </summary>
	/// <param name="colours">RGBA8, a province's four bytes at id × 4; its alpha is how much of the colour is laid.</param>
	/// <param name="provinces">The province raster as a texture, its low byte red, north at the top.</param>
	public void SetTint(byte[]? colours, Texture2D? provinces = null)
	{
		if (!IsInsideTree())
		{
			return;
		}
		bool shown = colours is not null;
		if (colours is not null)
		{
			MakeTint();
			int count = Math.Min(colours.Length, _tintBytes.Length);
			bool changed = !colours.AsSpan(0, count).SequenceEqual(_tintBytes.AsSpan(0, count));
			if (changed)
			{
				Buffer.BlockCopy(colours, 0, _tintBytes, 0, count);
				_tintImage.SetData(LookupSize, LookupSize, false, Image.Format.Rgba8, _tintBytes);
				_tintTexture!.Update(_tintImage);
			}
			_tintMaterials[^1].SetShaderParameter(ShaderNamesMapSurfaceTint.N_province_ids, provinces);
			foreach (ShaderMaterial material in _tintMaterials)
			{
				material.SetShaderParameter(ShaderNamesMapSurfaceTint.N_by_pixel, false);
			}
		}
		if (shown != _tintShown)
		{
			_tintShown = shown;
			ApplyCullMask();
		}
	}

	/// <summary>
	/// A picture of the map's size laid over it pixel by pixel, in place of the provinces' colours: the map inspector's
	/// views of the painted pictures (<c>docs/mapinspector.md</c>, section 4). <see cref="SetTint"/> puts an end to it.
	/// </summary>
	/// <param name="numbers">Each pixel's palette number in its red, north at the top.</param>
	/// <param name="colours">256 texels in a row: each number's colour, its alpha how much of it is laid.</param>
	public void SetPixelTint(Texture2D numbers, Texture2D colours)
	{
		if (!IsInsideTree())
		{
			return;
		}
		MakeTint();
		foreach (ShaderMaterial material in _tintMaterials)
		{
			material.SetShaderParameter(ShaderNamesMapSurfaceTint.N_pixels, numbers);
			material.SetShaderParameter(ShaderNamesMapSurfaceTint.N_pixel_colours, colours);
			material.SetShaderParameter(ShaderNamesMapSurfaceTint.N_by_pixel, true);
		}
		_tintShown = true;
		ApplyCullMask();
	}

	/// <summary>The tint's three materials - the land's, the beaches' and, last, the sea's - and an instance of each mesh, where never made.</summary>
	private void MakeTint()
	{
		if (_tintNode is not null)
		{
			return;
		}
		_tintTexture = ImageTexture.CreateFromImage(_tintImage);
		var landShader = GD.Load<Shader>(TintLandPath);
		var land = new ShaderMaterial { Shader = landShader };
		var beach = new ShaderMaterial { Shader = landShader };
		beach.SetShaderParameter(ShaderNamesMapSurfaceTint.N_beach, true);
		var sea = new ShaderMaterial { Shader = GD.Load<Shader>(TintSeaPath), RenderPriority = SeaPriority };
		_tintMaterials.AddRange(new[] { land, beach, sea });
		foreach (ShaderMaterial material in _tintMaterials)
		{
			material.SetShaderParameter(ShaderNamesMapSurfaceTint.N_tint, _tintTexture);
		}
		_tintNode = new Node3D { Name = "Tint" };
		AddChild(_tintNode);
		foreach (CSurfaceTile part in _parts)
		{
			AddTint($"Land{part.Tile.Index}", part, part.LandMesh, land, part.Tile.LandPositions);
			if (part.BeachMesh is { } mesh)
			{
				AddTint($"Beach{part.Tile.Index}", part, mesh, beach, part.Tile.BeachPositions);
			}
		}
		MeshInstance3D water = Instance("Sea", _seaMesh, sea, TintLayer);
		water.SortingOffset = TintSorting;
		_tintNode.AddChild(water);
		ApplyTintView();
		if (_camera is { } camera)
		{
			_culling.Apply(camera, _screen);
		}
	}

	private void AddTint<T>(string name, CSurfaceTile part, ArrayMesh mesh, ShaderMaterial material, T[] positions) where T : System.Numerics.INumber<T>
	{
		MeshInstance3D instance = Instance(name, mesh, material, TintLayer);
		_tintNode!.AddChild(instance);
		_culling.AddTile(instance, part.Tile.Middle(_columns), positions, 2);
		instance.SortingOffset = TintSorting;
		PlaceTint(part, instance);
		_tintTiles.Add((part, instance));
		_tintPlaced.Add(part.Shift);
	}

	/// <summary>A tile's tint at the tile's middle, at the copy of the map the tile is drawn at.</summary>
	private void PlaceTint(CSurfaceTile part, MeshInstance3D instance)
	{
		(int middleX, int middleY) = part.Tile.Middle(_columns);
		instance.Position = new Vector3(middleX + part.Shift, 0, middleY);
	}

	/// <summary>The tint given the camera; its tiles are moved to their copies of the map with the land's (<see cref="PlaceTintTiles"/>).</summary>
	private void ApplyTintView()
	{
		if (_camera is null || _tintNode is null)
		{
			return;
		}
		foreach (ShaderMaterial material in _tintMaterials.SkipLast(1))
		{
			material.SetShaderParameter(ShaderNamesMapSurfaceTint.N_map_view, Matrix(_camera.ViewAt));
			material.SetShaderParameter(ShaderNamesMapSurfaceTint.N_map_projection, Matrix(_camera.Projection));
		}
		_tintMaterials[^1].SetShaderParameter(ShaderNamesMapSurfaceTint.N_view_projection, Matrix(_camera.ViewProjection));
		_tintMaterials[^1].SetShaderParameter(ShaderNamesMapSurfaceTint.N_camera_place, new Vector2(_camera.FoldedX, _camera.Z));
	}

	/// <summary>
	/// The tint's tiles moved to the copy of the map their tiles are drawn at - only while the tint is shown, and only where
	/// the culling shows the tile, as the land's materials are placed (<c>mapdraw.md</c>, section 3). *Ours*: the camera
	/// crossing the seam moved all of the tint's 1,800 instances at once, shown or not, and the first time that held a frame
	/// some 200 ms, with no map mode showing the tint (measured 2026-12-19).
	/// </summary>
	private void PlaceTintTiles()
	{
		if (!_tintShown)
		{
			return;
		}
		for (int i = 0; i < _tintTiles.Count; i++)
		{
			(CSurfaceTile part, MeshInstance3D instance) = _tintTiles[i];
			if (_tintPlaced[i] != part.Shift && _culling.Shown(instance))
			{
				PlaceTint(part, instance);
				_tintPlaced[i] = part.Shift;
			}
		}
	}

	/// <summary>The tint's instances let go of the meshes they share, which are given back after them, and its materials given back.</summary>
	private void ReleaseTint()
	{
		foreach (Node node in _tintNode?.GetChildren() ?? new Godot.Collections.Array<Node>())
		{
			if (node is MeshInstance3D instance)
			{
				instance.Mesh = null;
				instance.MaterialOverride = null;
			}
		}
		foreach (ShaderMaterial material in _tintMaterials)
		{
			material.Dispose();
		}
		_tintMaterials.Clear();
		_tintTiles.Clear();
		_tintPlaced.Clear();
		_tintTexture?.Dispose();
		_tintTexture = null;
		_tintImage.Dispose();
	}
}
