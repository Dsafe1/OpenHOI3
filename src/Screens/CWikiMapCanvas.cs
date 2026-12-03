using System;
using Godot;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Screens;

/// <summary>
/// One moment of a Wiki map scene drawn by the GPU (<c>docs/mechanics/wiki.md</c>, section 5a): an off-screen view the
/// size of its block on the screen, a rectangle in it drawn by <c>WikiMap.gdshader</c> from the scene's view cut from the
/// province raster, a palette of the mode's colours and the moment's lines - and the part of the view in sight, which a
/// wheel and a drag zoom and move. The view is drawn again only when something it shows changes, and only when asked
/// (<see cref="Render"/>), so that it is never drawn while the game runs hours.
/// </summary>
public sealed class CWikiMapCanvas
{
	/// <summary>The most a view is zoomed: eight times its block.</summary>
	public const float MaxZoom = 8f;

	private readonly SubViewport _viewport;
	private readonly ColorRect _rect;
	private readonly ShaderMaterial _material;
	private readonly CWikiMapRaster _raster;
	private CWikiMapMoment? _linesOf;
	private (CWikiMapMoment? Moment, EWikiMapMode Mode) _paletteOf;
	private bool _owed = true;

	/// <summary>The part of the view in sight, in its texels from its north-western corner.</summary>
	public Rect2 Visible { get; private set; }

	/// <summary>The frame it was last drawn on, to let one not drawn for a while go.</summary>
	public ulong LastShown { get; set; }

	/// <summary>Whether it has been drawn once: before that its texture holds nothing.</summary>
	public bool Drawn { get; private set; }

	public Texture2D Texture => _viewport.GetTexture();

	public CWikiMapCanvas(Node parent, Shader shader, CWikiMapRaster raster)
	{
		_raster = raster;
		_viewport = new SubViewport
		{
			Disable3D = true,
			TransparentBg = false,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
			RenderTargetClearMode = SubViewport.ClearMode.Always,
			Size = new Vector2I(1, 1),
		};
		_material = new ShaderMaterial { Shader = shader };
		_material.SetShaderParameter("province_ids", ImageTexture.CreateFromImage(Image.CreateFromData(raster.Width, raster.Height, false,
			Image.Format.Rg8, raster.IdBytes())));
		_material.SetShaderParameter("view_size", new Vector2I(raster.Width, raster.Height));
		_material.SetShaderParameter("thin_keep", (float)CWikiMapPainter.ThinLine);
		_material.SetShaderParameter("strong_keep", (float)CWikiMapPainter.StrongLine);
		_rect = new ColorRect { Material = _material, Position = Vector2.Zero, Size = Vector2.One };
		_viewport.AddChild(_rect);
		parent.AddChild(_viewport);
		Visible = new Rect2(0, 0, raster.Width, raster.Height);
	}

	/// <summary>
	/// Sets what it is to show: a moment of the scene in a mode at a size in screen pixels. A new moment brings its lines, a
	/// new moment or mode its palette, a new size the view's; any of them owes a drawing.
	/// </summary>
	public void Show(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2I size)
	{
		size = new Vector2I(Math.Max(1, size.X), Math.Max(1, size.Y));
		if (_viewport.Size != size)
		{
			_viewport.Size = size;
			_rect.Size = size;
			_owed = true;
		}
		if (_linesOf != moment || _paletteOf != (moment, mode))
		{
			CWikiMapColouring colouring = CWikiMapColouring.Of(scene, moment, mode);
			if (_linesOf != moment)
			{
				_material.SetShaderParameter("lines", ImageTexture.CreateFromImage(Image.CreateFromData(_raster.Width, _raster.Height, false,
					Image.Format.Rg8, _raster.Lines(colouring))));
				_linesOf = moment;
			}
			_material.SetShaderParameter("palette", ImageTexture.CreateFromImage(Image.CreateFromData(CWikiMapRaster.PaletteWidth,
				_raster.PaletteRows, false, Image.Format.Rgba8, _raster.Palette(colouring))));
			_paletteOf = (moment, mode);
			_owed = true;
		}
		_material.SetShaderParameter("visible", new Vector4(Visible.Position.X, Visible.Position.Y, Visible.Size.X, Visible.Size.Y));
		_material.SetShaderParameter("map_per_pixel", Visible.Size.X / size.X);
	}

	/// <summary>Draws the view once more where something it shows has changed since it was last drawn.</summary>
	public void Render()
	{
		if (_owed)
		{
			_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
			_owed = false;
			Drawn = true;
		}
	}

	/// <summary>Zooms by a factor about a point of the block, given as a fraction of its width and height, between the whole view and <see cref="MaxZoom"/>.</summary>
	public void ZoomAt(Vector2 fraction, float factor)
	{
		Vector2 whole = new(_raster.Width, _raster.Height);
		Vector2 size = Visible.Size / factor;
		size = size.Clamp(whole / MaxZoom, whole);
		Vector2 under = Visible.Position + fraction * Visible.Size;
		SetVisible(under - fraction * size, size);
	}

	/// <summary>Moves the part in sight by a part of the block's size: a drag of the mouse across it.</summary>
	public void Pan(Vector2 fraction) => SetVisible(Visible.Position - fraction * Visible.Size, Visible.Size);

	/// <summary>The whole view in sight again.</summary>
	public void Reset() => SetVisible(Vector2.Zero, new Vector2(_raster.Width, _raster.Height));

	public bool Zoomed => Visible.Size.X < _raster.Width - 0.01f;

	private void SetVisible(Vector2 at, Vector2 size)
	{
		at = at.Clamp(Vector2.Zero, new Vector2(_raster.Width, _raster.Height) - size);
		var visible = new Rect2(at, size);
		if (visible != Visible)
		{
			Visible = visible;
			_owed = true;
		}
	}

	public void Free() => _viewport.QueueFree();
}
