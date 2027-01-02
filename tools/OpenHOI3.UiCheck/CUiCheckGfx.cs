using System;
using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Content;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Gui;

namespace OpenHOI3.UiCheck;

/// <summary>
/// What the check needs of the <c>interface/*.gfx</c> files, read in one pass as the client's three readers read them
/// (<c>src/Gfx/CSpriteTypes</c>, <c>CGuiFonts</c>, <c>CTrueTypeFontReader</c>): each sprite's texture, frames and declared
/// size; each <c>bitmapfont</c>'s file; each <c>font = { }</c> entry. A later declaration of a name wins.
/// </summary>
internal sealed class CUiCheckGfx
{
	public sealed record Sprite(string Kind, string TextureFile, int Frames, Vector2 Size);

	public Dictionary<string, Sprite> Sprites { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>A <c>bitmapfont</c>'s <c>name</c> - what a <c>.gui</c> file and a <c>gui</c> font token name - to its <c>fontname</c>.</summary>
	public Dictionary<string, string> FontFiles { get; } = new(StringComparer.Ordinal);

	public Dictionary<string, CTrueTypeFont> TrueType { get; } = new(StringComparer.Ordinal);

	public static CUiCheckGfx Load(CDirectorySettings directories, Action<string> problem)
	{
		var gfx = new CUiCheckGfx();
		foreach (string file in directories.ListFiles("interface", "*.gfx"))
		{
			ClausewitzNode root;
			try
			{
				root = ClausewitzParser.ParseFile(file);
			}
			catch (Exception exception)
			{
				problem(CDiagnostics.Located(file, 0, $"could not be read: {exception.Message}"));
				continue;
			}
			foreach (ClausewitzNode container in root.All("spriteTypes"))
			{
				foreach (ClausewitzNode child in container.Children)
				{
					if (child.Key is null || !child.IsBlock || child.GetString("name").Length == 0)
					{
						continue;
					}
					gfx.Sprites[child.GetString("name")] = new Sprite(child.Key, child.GetString("textureFile"),
						Math.Max(1, child.GetInt("noOfFrames", 1)), child.GetVector2("size"));
				}
			}
			foreach (ClausewitzNode container in root.All("bitmapfonts"))
			{
				foreach (ClausewitzNode entry in container.All("bitmapfont"))
				{
					if (entry.GetString("name") is { Length: > 0 } name)
					{
						gfx.FontFiles[name] = entry.GetString("fontname");
					}
				}
			}
			CTrueTypeFontReader.Read(root, gfx.TrueType);
		}
		return gfx;
	}
}
