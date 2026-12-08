using System;
using Godot;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Screens;

/// <summary>
/// The factions' wash over a Wiki map drawn through the map's surface (<c>docs/mechanics/wiki.md</c>, section 5a), as a
/// video's was until 8 December 2026: each land province its colour in the mode at <see cref="Strength"/>, the sea a muted
/// dark blue at <see cref="SeaStrength"/> - filled at the picture's own size where it shows more map pixels than it has
/// (<see cref="CWikiMapWashFill"/>), else a texel a map pixel stretched smoothly over it; let go once the view has drawn it.
/// </summary>
public sealed partial class CWikiMapWash : Node2D
{
	/// <summary>How much of the colour is laid over the map's own.</summary>
	public const float Strength = 0.88f;

	/// <summary>The sea's colour, and how much of it is laid over the map's water.</summary>
	public static readonly (byte R, byte G, byte B) Sea = (36, 54, 80);

	public const float SeaStrength = 0.78f;

	private readonly CWikiMapRaster _raster;
	private readonly Func<int, bool> _isSea;
	private ImageTexture? _texture;
	private Vector2I _size;
	private Vector2 _shown;

	public CWikiMapWash(CWikiMapRaster raster, Func<int, bool> isSea)
	{
		_raster = raster;
		_isSea = isSea;
		Name = "Wash";
		TextureFilter = TextureFilterEnum.Linear;
	}

	/// <summary>A moment's colours, in a picture <paramref name="size"/> large showing <paramref name="visible"/> of the view's texels.</summary>
	public void Show(CWikiMapColouring colouring, Rect2 visible, Vector2I size)
	{
		// At the picture's size where it shows more map pixels than it has, else a texel a map pixel, stretched smoothly as
		// a video's is: filled at a close view's picture size, a coast would step a map pixel at a time.
		int width = Math.Clamp((int)MathF.Ceiling(visible.Size.X), 1, Math.Max(1, size.X));
		int height = Math.Clamp((int)MathF.Ceiling(visible.Size.Y), 1, Math.Max(1, size.Y));
		_shown = new Vector2(Math.Max(1, size.X), Math.Max(1, size.Y));
		byte land = (byte)Math.Round(Strength * 255), seaAlpha = (byte)Math.Round(SeaStrength * 255);
		byte[] bytes = CWikiMapWashFill.Fill(_raster, _isSea, colouring, visible.Position.X, visible.Position.Y, visible.Size.X, visible.Size.Y,
			width, height, land, (Sea.R, Sea.G, Sea.B, seaAlpha));
		// The pixels let go once in the texture, not left to the collector.
		using Image image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, bytes);
		if (_texture is null || _size != new Vector2I(width, height))
		{
			_texture?.Dispose();
			_texture = ImageTexture.CreateFromImage(image);
			_size = new Vector2I(width, height);
		}
		else
		{
			_texture.Update(image);
		}
		QueueRedraw();
	}

	/// <summary>Its picture let go once the view has drawn it: the next <see cref="Show"/> fills it again.</summary>
	public void Release()
	{
		_texture?.Dispose();
		_texture = null;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_texture is not null)
		{
			DrawTextureRect(_texture, new Rect2(Vector2.Zero, _shown), false);
		}
	}
}
