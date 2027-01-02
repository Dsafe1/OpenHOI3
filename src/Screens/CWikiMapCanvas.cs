using System;
using Godot;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Screens;

/// <summary>
/// One moment of a Wiki map scene drawn flat by the GPU, where the install has no map surface to draw it through - a mod's
/// map with no quad cache (<c>docs/mechanics/wiki.md</c>, section 5a): an off-screen view the size of its block on the
/// screen, a rectangle in it drawn by <c>WikiMap.gdshader</c> from the scene's view cut from the province raster, a palette
/// of the mode's colours and the moment's lines, the whole view in it. Drawn again only when something it shows changes.
/// </summary>
public sealed class CWikiMapCanvas : IWikiMapPicture
{
	/// <summary>The shader parameters this file sets, each name made once: a name given as text is a new tracked
	/// StringName at every call, and set every frame they kept the collector busy (frontendlook.md, section 10).</summary>
	private static class ShaderNamesWikiMapCanvas
	{
		public static readonly Godot.StringName N_lines = "lines";
		public static readonly Godot.StringName N_map_per_pixel = "map_per_pixel";
		public static readonly Godot.StringName N_palette = "palette";
		public static readonly Godot.StringName N_province_ids = "province_ids";
		public static readonly Godot.StringName N_strong_keep = "strong_keep";
		public static readonly Godot.StringName N_thin_keep = "thin_keep";
		public static readonly Godot.StringName N_view_size = "view_size";
		public static readonly Godot.StringName N_visible = "visible";
	}

	private readonly SubViewport _viewport;
	private readonly ColorRect _rect;
	private readonly ShaderMaterial _material;
	private readonly CWikiMapRaster _raster;
	private CWikiMapMoment? _linesOf;
	private (CWikiMapMoment? Moment, EWikiMapMode Mode) _paletteOf;

	public Rect2 Visible { get; }

	public ulong LastShown { get; set; }

	public bool Drawn { get; private set; }

	public bool Alive => true;

	public Texture2D Texture => _viewport.GetTexture();

	public Node Canvas => _viewport;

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
		_material.SetShaderParameter(ShaderNamesWikiMapCanvas.N_province_ids, ImageTexture.CreateFromImage(Image.CreateFromData(raster.Width, raster.Height, false,
			Image.Format.Rg8, raster.IdBytes())));
		_material.SetShaderParameter(ShaderNamesWikiMapCanvas.N_view_size, new Vector2I(raster.Width, raster.Height));
		_material.SetShaderParameter(ShaderNamesWikiMapCanvas.N_thin_keep, (float)CWikiMapPainter.ThinLine);
		_material.SetShaderParameter(ShaderNamesWikiMapCanvas.N_strong_keep, (float)CWikiMapPainter.StrongLine);
		_material.SetShaderParameter(ShaderNamesWikiMapCanvas.N_visible, new Vector4(0, 0, raster.Width, raster.Height));
		_rect = new ColorRect { Material = _material, Position = Vector2.Zero, Size = Vector2.One };
		_viewport.AddChild(_rect);
		parent.AddChild(_viewport);
		Visible = new Rect2(0, 0, raster.Width, raster.Height);
	}

	public bool Owes(CWikiMapMoment moment, EWikiMapMode mode, Vector2I size) =>
		!Drawn || _viewport.Size != Clamp(size) || _linesOf != moment || _paletteOf != (moment, mode);

	private static Vector2I Clamp(Vector2I size) => new(Math.Max(1, size.X), Math.Max(1, size.Y));

	/// <summary>
	/// A new moment brings its lines, a new moment or mode its palette, a new size the view's; any of them draws it again on
	/// the next frame.
	/// </summary>
	public void Show(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vector2I size)
	{
		if (!Owes(moment, mode, size))
		{
			return;
		}
		size = Clamp(size);
		if (_viewport.Size != size)
		{
			_viewport.Size = size;
			_rect.Size = size;
			_material.SetShaderParameter(ShaderNamesWikiMapCanvas.N_map_per_pixel, (float)_raster.Width / size.X);
		}
		if (_linesOf != moment || _paletteOf != (moment, mode))
		{
			CWikiMapColouring colouring = CWikiMapColouring.Of(scene, moment, mode);
			// Each picture's pixels let go once in its texture, not left to the collector: a frame of a film paints both.
			if (_linesOf != moment)
			{
				using Image lines = Image.CreateFromData(_raster.Width, _raster.Height, false, Image.Format.Rg8, _raster.Lines(colouring));
				_material.SetShaderParameter(ShaderNamesWikiMapCanvas.N_lines, ImageTexture.CreateFromImage(lines));
				_linesOf = moment;
			}
			using Image palette = Image.CreateFromData(CWikiMapRaster.PaletteWidth, _raster.PaletteRows, false, Image.Format.Rgba8,
				_raster.Palette(colouring));
			_material.SetShaderParameter(ShaderNamesWikiMapCanvas.N_palette, ImageTexture.CreateFromImage(palette));
			_paletteOf = (moment, mode);
		}
		_viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
		Drawn = true;
	}

	/// <summary>Nothing to let go: one rectangle, its ids, lines and palette, which another moment or mode draws with again.</summary>
	public void Strip()
	{
	}

	/// <summary>Its picture, four bytes a pixel; its ids and lines, two bytes a texel each.</summary>
	public long Bytes => (long)_viewport.Size.X * _viewport.Size.Y * 4 + (long)_raster.Width * _raster.Height * 4;

	public void Free() => _viewport.QueueFree();
}
