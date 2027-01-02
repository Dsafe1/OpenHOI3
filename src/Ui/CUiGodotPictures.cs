using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.Ui;

/// <summary>
/// The pictures a declared window names, from the texture manager (<c>docs/mechanics/uilanguage.md</c>, section 5): a
/// sprite by the name the <c>.gfx</c> files give it, with its count of frames, or a file of the mod's by its path in the
/// layers. A frame is the width over the count. A mask is one the mod's <c>masks</c> list (section 8.5). What is found is
/// kept; a name that finds nothing is answered so, the draw list leaving the picture out.
/// </summary>
public sealed class CUiGodotPictures : IUiPictures
{
	private readonly CSpriteTypes _sprites;
	private readonly CTextureManager _textures;
	private readonly Func<string, bool> _mask;
	private readonly Dictionary<string, (Texture2D? Texture, CSpriteType? Sprite)> _found = new(StringComparer.OrdinalIgnoreCase);

	public CUiGodotPictures(CSpriteTypes sprites, CTextureManager textures, Func<string, bool> mask)
	{
		_sprites = sprites;
		_textures = textures;
		_mask = mask;
	}

	/// <summary>A picture's texture and the sprite it is, where it is one; null texture where none is found.</summary>
	public (Texture2D? Texture, CSpriteType? Sprite) Find(string name)
	{
		if (_found.TryGetValue(name, out var known))
		{
			return known;
		}
		(Texture2D?, CSpriteType?) found;
		if (_sprites.Find(name) is { } sprite)
		{
			found = (_textures.Load(sprite), sprite);
		}
		else
		{
			found = (name.Contains('/') || name.Contains('.') ? _textures.LoadFromGamePath(name) : null, null);
		}
		_found[name] = found;
		return found;
	}

	public bool TryGet(string sprite, out double width, out double height, out int frames)
	{
		(Texture2D? texture, CSpriteType? type) = Find(sprite);
		if (texture is null)
		{
			width = height = 0;
			frames = 1;
			return false;
		}
		width = texture.GetWidth();
		height = texture.GetHeight();
		frames = Math.Max(1, type?.FrameCount ?? 1);
		return true;
	}

	public bool IsMask(string sprite) => _mask(sprite);

	/// <summary>Forgets what was found, for files read again.</summary>
	public void Forget() => _found.Clear();
}
