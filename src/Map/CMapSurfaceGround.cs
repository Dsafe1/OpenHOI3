using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Gfx;

namespace OpenHOI3.Map;

/// <summary>
/// The terrain-index picture each tile's ground is drawn by: the map cache's, or one the map editor makes as it follows the
/// brush (<c>docs/mapeditor.md</c>, section 2). Nothing in a game sets one.
/// </summary>
public partial class CMapSurface
{
	/// <summary>
	/// Each tile's picture, read once for the four ways of drawing it. This surface's own and not the texture loader's, which
	/// knows a file by its name: a cache built anew has the same names, and a map read again was drawn with the ground before.
	/// </summary>
	private readonly Dictionary<int, Texture2D?> _ground = new();

	private Texture2D? GroundOf(int tile)
	{
		if (!_ground.TryGetValue(tile, out Texture2D? picture))
		{
			Image? read = _cache.Find(CQuadCache.TextureFile(tile)) is { } file ? CTextureManager.DecodeFile(file) : null;
			_ground[tile] = picture = read is null ? null : ImageTexture.CreateFromImage(read);
		}
		return picture;
	}

	/// <summary>A tile's terrain-index picture put in the place of the cache's, in every way the tile is drawn.</summary>
	public void SetGround(int tile, Texture2D picture)
	{
		_ground[tile] = picture;
		foreach (CSurfaceTile part in _parts)
		{
			if (part.Tile.Index != tile)
			{
				continue;
			}
			for (int way = 0; way < CSurfaceTile.Ways; way++)
			{
				if (_wayTranslations[way] is not { } translations)
				{
					continue;
				}
				foreach (ShaderMaterial material in part.Materials(way))
				{
					SetTexture(material, translations, "tex1", picture);
				}
			}
		}
	}
}
