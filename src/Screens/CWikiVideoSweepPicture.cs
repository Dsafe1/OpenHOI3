using System;
using System.Runtime.InteropServices;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Map;

namespace OpenHOI3.Screens;

/// <summary>
/// A video of the war's land through the map's own surface with its borders moving (<c>docs/mechanics/video.md</c>,
/// section 4, <i>Borders that move</i>): two off-screen views of the surface in its near look (<see cref="CWikiMapMirror"/>)
/// - the frame's moment, each sweeping province in its holder's colour before its sweep, and the moment with each in its
/// taker's - and a view of the film's size laying the second over the first wherever a sweep has come
/// (<c>WikiVideoSweep.gdshader</c>), so that a swept part is the game's own tint of its taker over the terrain, borders and
/// all. Where no sweep is under way the first alone is drawn. What the film draws over the land is drawn into this view
/// (<see cref="Canvas"/>), over the land laid together.
/// </summary>
public sealed class CWikiVideoSweepPicture : IWikiMapPicture
{
	private const string ShaderPath = "res://src/Screens/WikiVideoSweep.gdshader";

	private readonly SubViewport _viewport;
	private readonly ColorRect _rect;
	private readonly ShaderMaterial _material;
	private readonly CWikiMapMirror _before, _after;
	private readonly CWikiMapView _view;
	private ImageTexture? _sweepOf, _field, _levels;
	private byte[]? _sweepBytes;
	private int _levelRows;
	private bool _drawn;

	public CWikiVideoSweepPicture(Node parent, CMapSurface surface, CMap map, CWikiMapView view)
	{
		_view = view;
		_viewport = new SubViewport
		{
			Name = "WikiVideoSweep",
			Disable3D = true,
			TransparentBg = false,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
			RenderTargetClearMode = SubViewport.ClearMode.Always,
			Size = new Vector2I(1, 1),
		};
		_material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
		_rect = new ColorRect { Material = _material, Position = Vector2.Zero, Size = Vector2.One };
		_viewport.AddChild(_rect);
		parent.AddChild(_viewport);
		// The two views children of this one, so that the renderer draws them before it lays them together; each with corners
		// of its own, drawn by turns as they are, so that neither's junctions keep what the other's passes left.
		_before = new CWikiMapMirror(Near(surface.Mirror(_viewport, ownCorners: true)), map, view);
		_after = new CWikiMapMirror(Near(surface.Mirror(_viewport, ownCorners: true)), map, view);
		_material.SetShaderParameter("before_land", _before.Texture);
		_material.SetShaderParameter("after_land", _after.Texture);
		_material.SetShaderParameter("view_size", new Vector2I(view.Width, view.Height));	}

	private static CMapMirror Near(CMapMirror mirror)
	{
		mirror.AlwaysNear = true;
		return mirror;
	}

	public Rect2 Visible => _before.Visible;

	public ulong LastShown { get; set; }

	public bool Drawn => _drawn;

	public bool Alive => _before.Alive && _after.Alive;

	public Texture2D Texture => _viewport.GetTexture();

	public Node Canvas => _viewport;

	public bool Owes(CWikiMapMoment moment, EWikiMapMode mode, Vector2I size) => true;

	public void Show(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2I size) =>
		Show(scene, moment, null, mode, size);

	/// <summary>A frame of the film: its moment, and the moment of its sweeps' takers laid over it as far as each has come.</summary>
	public void Show(CWikiMapScene scene, CWikiVideoFrame frame, EWikiMapMode mode, Vector2I size) =>
		Show(scene, frame.Moment, frame.Sweep, mode, size);

	/// <summary>Milliseconds spent on the last frame's sweeps here: the second view's colours and borders and the uploads.</summary>
	public double SweepMilliseconds { get; private set; }

	private void Show(CWikiMapScene scene, CWikiMapMoment moment, CWikiVideoSweepFrame? sweep, EWikiMapMode mode, Vector2I size)
	{
		size = new Vector2I(Math.Max(1, size.X), Math.Max(1, size.Y));
		_before.Show(scene, moment, mode, size);
		if (!_before.Drawn)
		{
			// The surface's copy of the borders' corners not ready yet.
			return;
		}
		var clock = System.Diagnostics.Stopwatch.StartNew();
		if (sweep is not null)
		{
			_after.Show(scene, sweep.After, mode, size);
			Upload(sweep.Sweeps);
		}
		SweepMilliseconds = sweep is null ? 0 : clock.Elapsed.TotalMilliseconds;
		_material.SetShaderParameter("sweeping", sweep is not null);
		if (_viewport.Size != size)
		{
			_viewport.Size = size;
			_rect.Size = size;
		}
		Rect2 visible = _before.Visible;
		_material.SetShaderParameter("visible", new Vector4(visible.Position.X, visible.Position.Y, visible.Size.X, visible.Size.Y));
		_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
		_drawn = true;
	}

	/// <summary>
	/// The sweeps' raster - which sweep each texel turns with, two bytes, and its field - sent where a sweep has begun since,
	/// and every sweep's level each frame.
	/// </summary>
	private void Upload(CWikiVideoSweeps sweeps)
	{
		int w = _view.Width, h = _view.Height;
		if (_sweepOf is null || sweeps.RasterChanged)
		{
			_sweepBytes ??= new byte[w * h * 2];
			int[] at = sweeps.SweepAt;
			for (int i = 0; i < at.Length; i++)
			{
				int number = Math.Min(at[i], 0xFFFF);
				_sweepBytes[2 * i] = (byte)number;
				_sweepBytes[2 * i + 1] = (byte)(number >> 8);
			}
			using (Image image = Image.CreateFromData(w, h, false, Image.Format.Rg8, _sweepBytes))
			{
				Set(ref _sweepOf, image, "sweep_of");
			}
			using (Image image = Image.CreateFromData(w, h, false, Image.Format.Rf, MemoryMarshal.AsBytes(sweeps.Field.AsSpan()).ToArray()))
			{
				Set(ref _field, image, "field");
			}
		}
		int rows = Math.Max(1, (sweeps.Levels.Length + 255) / 256);
		var levels = new float[256 * rows];
		Array.Fill(levels, -1f);
		sweeps.Levels.AsSpan(0, Math.Min(sweeps.Levels.Length, Math.Min(levels.Length, 0x10000))).CopyTo(levels);
		using (Image image = Image.CreateFromData(256, rows, false, Image.Format.Rf, MemoryMarshal.AsBytes(levels.AsSpan()).ToArray()))
		{
			if (rows != _levelRows)
			{
				_levels?.Dispose();
				_levels = null;
				_levelRows = rows;
			}
			Set(ref _levels, image, "levels");
		}
	}

	/// <summary>A texture made from a picture the first time, updated with it after, and given to the shader.</summary>
	private void Set(ref ImageTexture? texture, Image image, string uniform)
	{
		if (texture is null)
		{
			texture = ImageTexture.CreateFromImage(image);
			_material.SetShaderParameter(uniform, texture);
		}
		else
		{
			texture.Update(image);
		}
	}

	public void Strip()
	{
	}

	/// <summary>The two views' and its own picture, and the sweeps' raster: six bytes a texel.</summary>
	public long Bytes => _before.Bytes + _after.Bytes + (long)_viewport.Size.X * _viewport.Size.Y * 4 + (long)_view.Width * _view.Height * 6;

	public void Free()
	{
		_before.Free();
		_after.Free();
		if (GodotObject.IsInstanceValid(_viewport))
		{
			_viewport.QueueFree();
		}
		foreach (ImageTexture? texture in new[] { _sweepOf, _field, _levels })
		{
			texture?.Dispose();
		}
		_sweepOf = _field = _levels = null;
	}
}
