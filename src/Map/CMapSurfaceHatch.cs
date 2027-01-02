using System;
using Godot;

namespace OpenHOI3.Map;

/// <summary>
/// The seas a country has marked for its convoys, hatched over the map in the modes that show them (<c>docs/mechanics/ownconvoys.md</c>,
/// section 7): the sea's quad drawn once more over the water, with slanted lines in a marked sea's colour and a fine line
/// round it. Ours; made the first time a sea is marked, so that a game without has nothing of it.
/// </summary>
public partial class CMapSurface
{
	private const string HatchPath = "res://src/Map/SeaHatch.gdshader";

	private static class ShaderNamesMapSurfaceHatch
	{
		public static readonly StringName N_camera_place = "camera_place";
		public static readonly StringName N_marks = "marks";
		public static readonly StringName N_province_ids = "province_ids";
		public static readonly StringName N_strength = "strength";
		public static readonly StringName N_view_projection = "view_projection";
	}

	private Image? _hatchImage;
	private byte[] _hatchBytes = Array.Empty<byte>();
	private ImageTexture? _hatchTexture;
	private ShaderMaterial? _hatchMaterial;
	private MeshInstance3D? _hatch;

	/// <summary>The marked seas hatched, or none.</summary>
	/// <param name="colours">RGBA8, a province's four bytes at id × 4, its alpha whole where it is marked, a half for any other sea, nought for land. Copied.</param>
	/// <param name="strength">How much of the lines is laid, nought to one.</param>
	/// <param name="provinces">The province raster as a texture, its low byte red, north at the top.</param>
	public void SetHatch(byte[]? colours, float strength, Texture2D? provinces)
	{
		if (!IsInsideTree())
		{
			return;
		}
		if (colours is not null)
		{
			MakeHatch();
			int count = Math.Min(colours.Length, _hatchBytes.Length);
			if (!colours.AsSpan(0, count).SequenceEqual(_hatchBytes.AsSpan(0, count)))
			{
				Buffer.BlockCopy(colours, 0, _hatchBytes, 0, count);
				_hatchImage!.SetData(LookupSize, LookupSize, false, Image.Format.Rgba8, _hatchBytes);
				_hatchTexture!.Update(_hatchImage);
			}
			_hatchMaterial!.SetShaderParameter(ShaderNamesMapSurfaceHatch.N_province_ids, provinces);
			_hatchMaterial.SetShaderParameter(ShaderNamesMapSurfaceHatch.N_strength, strength);
		}
		if (_hatch is not null)
		{
			_hatch.Visible = colours is not null;
			ApplyHatchView();
		}
	}

	private void MakeHatch()
	{
		if (_hatch is not null)
		{
			return;
		}
		_hatchBytes = new byte[LookupSize * LookupSize * 4];
		_hatchImage = Image.CreateEmpty(LookupSize, LookupSize, false, Image.Format.Rgba8);
		_hatchTexture = ImageTexture.CreateFromImage(_hatchImage);
		_hatchMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(HatchPath), RenderPriority = SeaPriority };
		_hatchMaterial.SetShaderParameter(ShaderNamesMapSurfaceHatch.N_marks, _hatchTexture);
		_hatch = Instance("SeaHatch", _seaMesh, _hatchMaterial);
		// After the weather's tint, which lies over the water as this does.
		_hatch.SortingOffset = 2f * TintSorting;
		_hatch.Visible = false;
		AddChild(_hatch);
	}

	private void ApplyHatchView()
	{
		if (_hatch is not { Visible: true } || _camera is null)
		{
			return;
		}
		_hatchMaterial!.SetShaderParameter(ShaderNamesMapSurfaceHatch.N_view_projection, Matrix(_camera.ViewProjection));
		_hatchMaterial.SetShaderParameter(ShaderNamesMapSurfaceHatch.N_camera_place, new Vector2(_camera.FoldedX, _camera.Z));
	}

	/// <summary>The mesh let go of before the sea gives it back, and the material given back.</summary>
	private void ReleaseHatch()
	{
		if (_hatch is not null)
		{
			_hatch.Mesh = null;
			_hatch.MaterialOverride = null;
		}
		_hatchMaterial?.Dispose();
		_hatchMaterial = null;
		_hatchTexture?.Dispose();
		_hatchTexture = null;
		_hatchImage?.Dispose();
	}
}
