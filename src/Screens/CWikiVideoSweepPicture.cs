using System;
using System.Collections.Generic;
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
	/// <summary>The shader parameters this file sets, each name made once: a name given as text is a new tracked
	/// StringName at every call, and set every frame they kept the collector busy (frontendlook.md, section 10).</summary>
	private static class ShaderNamesWikiVideoSweepPicture
	{
		public static readonly Godot.StringName N_after_land = "after_land";
		public static readonly Godot.StringName N_before_land = "before_land";
		public static readonly Godot.StringName N_field = "field";
		public static readonly Godot.StringName N_levels = "levels";
		public static readonly Godot.StringName N_sweep_of = "sweep_of";
		public static readonly Godot.StringName N_sweeping = "sweeping";
		public static readonly Godot.StringName N_tile_side = "tile_side";
		public static readonly Godot.StringName N_tiles_across = "tiles_across";
		public static readonly Godot.StringName N_view_size = "view_size";
		public static readonly Godot.StringName N_visible = "visible";
	}

	private const string ShaderPath = "res://src/Screens/WikiVideoSweep.gdshader";

	/// <summary>
	/// The side of a tile of the sweeps' raster in texels: the raster is sent as layers of tiles this size, so that a sweep
	/// begun or ended sends only the tiles about it (<see cref="CWikiVideoSweeps.TakeChanged"/>) - doubled where a view would
	/// need more than <see cref="MostTiles"/>.
	/// </summary>
	public const int TileSide = 256, MostTiles = 1024;

	private readonly SubViewport _viewport;
	private readonly ColorRect _rect;
	private readonly ShaderMaterial _material;
	private readonly CWikiMapMirror _before, _after;
	private readonly CWikiMapView _view;
	private Texture2DArray? _sweepOf, _field;
	private ImageTexture? _levels;
	private readonly int _tile, _across, _down;
	private readonly byte[] _tileSweeps, _tileField;
	private byte[]? _levelBytes;
	private Image? _sweepImage, _fieldImage, _levelImage;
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
		_material.SetShaderParameter(ShaderNamesWikiVideoSweepPicture.N_before_land, _before.Texture);
		_material.SetShaderParameter(ShaderNamesWikiVideoSweepPicture.N_after_land, _after.Texture);
		_material.SetShaderParameter(ShaderNamesWikiVideoSweepPicture.N_view_size, new Vector2I(view.Width, view.Height));
		_tile = TileSide;
		while ((long)Tiles(view.Width, _tile) * Tiles(view.Height, _tile) > MostTiles)
		{
			_tile *= 2;
		}
		_across = Tiles(view.Width, _tile);
		_down = Tiles(view.Height, _tile);
		_tileSweeps = new byte[_tile * _tile * 2];
		_tileField = new byte[_tile * _tile * 4];
		_material.SetShaderParameter(ShaderNamesWikiVideoSweepPicture.N_tile_side, _tile);
		_material.SetShaderParameter(ShaderNamesWikiVideoSweepPicture.N_tiles_across, _across);
	}

	private static int Tiles(int texels, int side) => Math.Max(1, (texels + side - 1) / side);

	private static CMapMirror Near(CMapMirror mirror)
	{
		mirror.AlwaysNear = true;
		return mirror;
	}

	public Rect2 Visible => _before.Visible;

	public ulong LastShown { get; set; }

	/// <summary>Whether the last <see cref="Show"/> drew its frame: both views ready for it where a sweep is under way.</summary>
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

	/// <summary>The tiles of the sweeps' raster sent for the last frame, and over the film so far.</summary>
	public int TilesSent { get; private set; }

	public long TilesSentInAll { get; private set; }

	private void Show(CWikiMapScene scene, CWikiMapMoment moment, CWikiVideoSweepFrame? sweep, EWikiMapMode mode, Vector2I size)
	{
		_drawn = false;
		size = new Vector2I(Math.Max(1, size.X), Math.Max(1, size.Y));
		_before.Show(scene, moment, mode, size);
		if (_before.Owes(moment, mode, size))
		{
			// The surface's copy of the borders' corners not ready yet.
			return;
		}
		var clock = System.Diagnostics.Stopwatch.StartNew();
		if (sweep is not null)
		{
			_after.Show(scene, sweep.After, mode, size);
			if (_after.Owes(sweep.After, mode, size))
			{
				// The second view's own copy of the corners not ready yet: nothing laid over the first until it is.
				return;
			}
			Upload(sweep.Sweeps);
		}
		SweepMilliseconds = sweep is null ? 0 : clock.Elapsed.TotalMilliseconds;
		_material.SetShaderParameter(ShaderNamesWikiVideoSweepPicture.N_sweeping, sweep is not null);
		if (_viewport.Size != size)
		{
			_viewport.Size = size;
			_rect.Size = size;
		}
		Rect2 visible = _before.Visible;
		_material.SetShaderParameter(ShaderNamesWikiVideoSweepPicture.N_visible, new Vector4(visible.Position.X, visible.Position.Y, visible.Size.X, visible.Size.Y));
		_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
		_drawn = true;
	}

	/// <summary>
	/// The sweeps' raster - which slot each texel turns with, two bytes, and its field - sent whole the first time, then
	/// only the tiles about the sweeps begun and ended since (<see cref="CWikiVideoSweeps.TakeChanged"/>); and every slot's
	/// level each frame. A slot past two bytes' reach is the export's to refuse (<see cref="CWikiVideoSweeps.MostSlots"/>).
	/// </summary>
	private void Upload(CWikiVideoSweeps sweeps)
	{
		List<(int X0, int Y0, int X1, int Y1)> changed = sweeps.TakeChanged();
		if (_sweepOf is null || _field is null)
		{
			var sweepTiles = new Godot.Collections.Array<Image>();
			var fieldTiles = new Godot.Collections.Array<Image>();
			for (int layer = 0; layer < _across * _down; layer++)
			{
				Fill(sweeps, layer);
				sweepTiles.Add(Image.CreateFromData(_tile, _tile, false, Image.Format.Rg8, _tileSweeps));
				fieldTiles.Add(Image.CreateFromData(_tile, _tile, false, Image.Format.Rf, _tileField));
			}
			_sweepOf = new Texture2DArray();
			_field = new Texture2DArray();
			// Both made, whichever fails.
			if (_sweepOf.CreateFromImages(sweepTiles) != Error.Ok | _field.CreateFromImages(fieldTiles) != Error.Ok)
			{
				GD.PushError($"The video's sweeps: their raster's {_across * _down} tiles could not be made into textures");
			}
			foreach (Image tile in sweepTiles)
			{
				tile.Dispose();
			}
			foreach (Image tile in fieldTiles)
			{
				tile.Dispose();
			}
			_material.SetShaderParameter(ShaderNamesWikiVideoSweepPicture.N_sweep_of, _sweepOf);
			_material.SetShaderParameter(ShaderNamesWikiVideoSweepPicture.N_field, _field);
			TilesSent = _across * _down;
		}
		else
		{
			var layers = new SortedSet<int>();
			foreach ((int x0, int y0, int x1, int y1) in changed)
			{
				for (int ty = Math.Max(0, y0) / _tile; ty <= Math.Min(_view.Height - 1, y1) / _tile; ty++)
				{
					for (int tx = Math.Max(0, x0) / _tile; tx <= Math.Min(_view.Width - 1, x1) / _tile; tx++)
					{
						layers.Add(ty * _across + tx);
					}
				}
			}
			_sweepImage ??= Image.CreateEmpty(_tile, _tile, false, Image.Format.Rg8);
			_fieldImage ??= Image.CreateEmpty(_tile, _tile, false, Image.Format.Rf);
			foreach (int layer in layers)
			{
				Fill(sweeps, layer);
				_sweepImage.SetData(_tile, _tile, false, Image.Format.Rg8, _tileSweeps);
				_fieldImage.SetData(_tile, _tile, false, Image.Format.Rf, _tileField);
				_sweepOf.UpdateLayer(_sweepImage, layer);
				_field.UpdateLayer(_fieldImage, layer);
			}
			TilesSent = layers.Count;
		}
		TilesSentInAll += TilesSent;

		// The levels, 256 slots a row, those past the last slot below 0.
		int rows = Math.Max(1, (sweeps.Levels.Length + 255) / 256);
		if (_levelBytes is null || _levelBytes.Length != 256 * rows * 4)
		{
			_levelBytes = new byte[256 * rows * 4];
			MemoryMarshal.Cast<byte, float>(_levelBytes.AsSpan()).Fill(-1f);
			_levelImage?.Dispose();
			_levelImage = null;
			_levels?.Dispose();
			_levels = null;
		}
		MemoryMarshal.AsBytes(sweeps.Levels.AsSpan()).CopyTo(_levelBytes);
		if (_levelImage is null)
		{
			_levelImage = Image.CreateFromData(256, rows, false, Image.Format.Rf, _levelBytes);
		}
		else
		{
			_levelImage.SetData(256, rows, false, Image.Format.Rf, _levelBytes);
		}
		if (_levels is null)
		{
			_levels = ImageTexture.CreateFromImage(_levelImage);
			_material.SetShaderParameter(ShaderNamesWikiVideoSweepPicture.N_levels, _levels);
		}
		else
		{
			_levels.Update(_levelImage);
		}
	}

	/// <summary>A tile's slots, two bytes a texel, and fields from the raster; past the view's edge 0.</summary>
	private void Fill(CWikiVideoSweeps sweeps, int layer)
	{
		int w = _view.Width, h = _view.Height;
		int tx = layer % _across, ty = layer / _across;
		int x0 = tx * _tile, y0 = ty * _tile;
		int columns = Math.Clamp(w - x0, 0, _tile), rows = Math.Clamp(h - y0, 0, _tile);
		if (columns < _tile || rows < _tile)
		{
			Array.Clear(_tileSweeps);
			Array.Clear(_tileField);
		}
		int[] at = sweeps.SweepAt;
		ReadOnlySpan<byte> fields = MemoryMarshal.AsBytes(sweeps.Field.AsSpan());
		for (int y = 0; y < rows; y++)
		{
			int from = (y0 + y) * w + x0, to = y * _tile;
			for (int x = 0; x < columns; x++)
			{
				int slot = Math.Min(at[from + x], CWikiVideoSweeps.MostSlots);
				_tileSweeps[2 * (to + x)] = (byte)slot;
				_tileSweeps[2 * (to + x) + 1] = (byte)(slot >> 8);
			}
			fields.Slice(from * 4, columns * 4).CopyTo(_tileField.AsSpan(to * 4));
		}
	}

	public void Strip()
	{
	}

	/// <summary>The two views' and its own picture, and the sweeps' raster in its tiles: six bytes a texel.</summary>
	public long Bytes => _before.Bytes + _after.Bytes + (long)_viewport.Size.X * _viewport.Size.Y * 4 + (long)_across * _down * _tile * _tile * 6;

	public void Free()
	{
		_before.Free();
		_after.Free();
		if (GodotObject.IsInstanceValid(_viewport))
		{
			_viewport.QueueFree();
		}
		foreach (Resource? texture in new Resource?[] { _sweepOf, _field, _levels })
		{
			texture?.Dispose();
		}
		_sweepOf = _field = null;
		_levels = null;
		foreach (Image? image in new[] { _sweepImage, _fieldImage, _levelImage })
		{
			image?.Dispose();
		}
		_sweepImage = _fieldImage = _levelImage = null;
	}
}
