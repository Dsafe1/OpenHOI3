using System;
using System.Collections.Generic;
using OpenHOI3.Content;
using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.UiCheck;

/// <summary>
/// <see cref="IUiPictures"/> from the pictures' headers (<c>docs/uicheck.md</c>, section 4): a sprite of the <c>.gfx</c>
/// files - a cornered tile or a progress bar by the <c>size</c> it declares, any other by its texture's header and its
/// <c>noOfFrames</c> - or a file of the mod's by its path, one frame; a texture found as the client finds one
/// (<see cref="CDirectorySettings.ResolveTexture"/>). A name that is neither is kept for the report, once.
/// </summary>
internal sealed class CHeaderPictures : IUiPictures
{
	private readonly CDirectorySettings? _directories;
	private readonly CUiCheckGfx? _gfx;
	private readonly ISet<string> _masks;
	private readonly Dictionary<string, (double W, double H, int Frames)?> _known = new(StringComparer.OrdinalIgnoreCase);

	public CHeaderPictures(CDirectorySettings? directories, CUiCheckGfx? gfx, ISet<string> masks)
	{
		_directories = directories;
		_gfx = gfx;
		_masks = masks;
	}

	/// <summary>Every name asked for that is no sprite and no file, with why.</summary>
	public Dictionary<string, string> Missing { get; } = new(StringComparer.OrdinalIgnoreCase);

	public bool TryGet(string sprite, out double width, out double height, out int frames)
	{
		if (!_known.TryGetValue(sprite, out var found))
		{
			found = Find(sprite);
			_known[sprite] = found;
		}
		(width, height, frames) = found ?? (0, 0, 1);
		return found is not null;
	}

	public bool IsMask(string sprite) => _masks.Contains(sprite);

	private (double, double, int)? Find(string sprite)
	{
		if (_gfx?.Sprites.TryGetValue(sprite, out CUiCheckGfx.Sprite? declared) == true)
		{
			bool sized = declared.Kind.Equals("corneredTileSpriteType", StringComparison.OrdinalIgnoreCase)
				|| declared.Kind.Equals("progressbartype", StringComparison.OrdinalIgnoreCase);
			if (sized && declared.Size.X > 0 && declared.Size.Y > 0)
			{
				return (declared.Size.X, declared.Size.Y, 1);
			}
			if (Header(declared.TextureFile) is { } size)
			{
				return (size.Width, size.Height, declared.Frames);
			}
			Missing[sprite] = $"the sprite {sprite}'s texture {declared.TextureFile} is in no layer or has no header read here";
			return null;
		}
		if (Header(sprite) is { } file)
		{
			return (file.Width, file.Height, 1);
		}
		Missing[sprite] = $"{sprite} is no sprite of the .gfx files and no picture in any layer";
		return null;
	}

	private (int Width, int Height)? Header(string gameRelative) =>
		gameRelative.Length > 0 && _directories?.ResolveTexture(gameRelative) is { } path ? CPictureHeader.Read(path) : null;
}
