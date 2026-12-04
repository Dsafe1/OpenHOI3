using System;
using Godot;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Screens;

/// <summary>
/// The sides' colours laid over the land of a video of the war (<c>docs/mechanics/video.md</c>, section 4): the game's far
/// map lays its paper over the political colours, so that at a continent's size a faction's colour is half lost - and in
/// BlackICE the Axis grey nearly the sea's. So each land texel of the view is given its province's colour in the factions'
/// mode again, at <see cref="Strength"/> - nearly solid, so that a side reads as one colour and a little of the map's
/// relief still shows - and the sea a muted dark blue at <see cref="SeaStrength"/>, so that it reads as sea beside the
/// Axis grey: a picture a texel a map pixel, filtered as it is stretched over the picture, under the lines and the labels.
/// </summary>
public sealed partial class CWikiVideoWash : Node2D
{
	/// <summary>How much of the colour is laid over the map's own.</summary>
	public const float Strength = 0.88f;

	/// <summary>The sea's colour, and how much of it is laid over the map's water.</summary>
	public static readonly (byte R, byte G, byte B) Sea = (36, 54, 80);

	public const float SeaStrength = 0.78f;

	private readonly CWikiMapRaster _raster;
	private readonly Func<int, bool> _isSea;
	private readonly byte[] _bytes;
	private ImageTexture? _texture;
	private Rect2 _rect;

	public CWikiVideoWash(CWikiMapRaster raster, Func<int, bool> isSea)
	{
		_raster = raster;
		_isSea = isSea;
		_bytes = new byte[raster.Width * raster.Height * 4];
		Name = "Wash";
		TextureFilter = TextureFilterEnum.Linear;
	}

	/// <summary>A moment's colours, in a picture <paramref name="size"/> large showing <paramref name="visible"/> of the view's texels.</summary>
	public void Show(CWikiMapColouring colouring, Rect2 visible, Vector2 size)
	{
		int most = 0;
		foreach (int id in _raster.Provinces)
		{
			most = Math.Max(most, id);
		}
		var palette = new uint[most + 1];
		byte alpha = (byte)Math.Round(Strength * 255), seaAlpha = (byte)Math.Round(SeaStrength * 255);
		uint sea = Sea.R | (uint)Sea.G << 8 | (uint)Sea.B << 16 | (uint)seaAlpha << 24;
		foreach (int id in _raster.Provinces)
		{
			if (id > 0 && !_isSea(id))
			{
				(byte r, byte g, byte b) = colouring.Colour(id);
				palette[id] = (uint)r | (uint)g << 8 | (uint)b << 16 | (uint)alpha << 24;
			}
			else if (id > 0)
			{
				palette[id] = sea;
			}
		}
		int[] ids = _raster.Ids;
		for (int i = 0; i < ids.Length; i++)
		{
			uint colour = palette[ids[i]];
			_bytes[4 * i] = (byte)colour;
			_bytes[4 * i + 1] = (byte)(colour >> 8);
			_bytes[4 * i + 2] = (byte)(colour >> 16);
			_bytes[4 * i + 3] = (byte)(colour >> 24);
		}
		// The picture's pixels let go once in the texture, not left to the collector: some 5 MB a frame over Europe.
		using Image image = Image.CreateFromData(_raster.Width, _raster.Height, false, Image.Format.Rgba8, _bytes);
		if (_texture is null)
		{
			_texture = ImageTexture.CreateFromImage(image);
		}
		else
		{
			_texture.Update(image);
		}
		var perTexel = new Vector2(size.X / Math.Max(visible.Size.X, 1e-3f), size.Y / Math.Max(visible.Size.Y, 1e-3f));
		_rect = new Rect2(-visible.Position * perTexel, new Vector2(_raster.Width, _raster.Height) * perTexel);
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_texture is not null)
		{
			DrawTextureRect(_texture, _rect, false);
		}
	}
}
