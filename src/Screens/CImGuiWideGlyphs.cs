using System;
using System.Collections.Generic;
using Godot;
using ImGuiNET;
using OpenHOI3.Content;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Screens;

/// <summary>
/// The Chinese characters of a Dear ImGui window - the Wiki, a mod's pages, the AI debugger - in a game whose text is
/// Chinese (<c>docs/mechanics/interface.md</c>, section 6, <i>Text of another character set</i>). The library's fonts are
/// Latin, Greek and Cyrillic; the shipped Chinese typeface, the one the interface falls back on, is drawn into the atlas
/// beside them - each character the windows have been handed (<see cref="Note"/>), the atlas made again after the frame
/// a new one turns up - and never the whole typeface, whose tens of thousands of characters at the Wiki's eight sizes
/// would be a texture no card holds.
///
/// **Drawn by the engine's own text server, not by the library.** The typeface holds every weight in one file, and the
/// library's rasteriser reads only the file's default, its thinnest (100); the text server draws it at the weights the
/// interface does - 400, and 700 for a bold font - and each character goes into the atlas as a glyph of the font's own,
/// in a rectangle the library leaves for it (<see cref="CImGuiTypeface"/> asks, <c>ImGuiGD.FontsAdded</c> and
/// <c>ImGuiGD.AtlasBuilt</c>). A character is as large as one em of the Latin font beside it, standing on its baseline.
/// </summary>
public static class CImGuiWideGlyphs
{
	private const string TypefacePath = "res://fonts/NotoSansSC-Variable.ttf";
	private const string LatinPath = "res://fonts/LiberationSans-Regular.ttf";
	private const int RegularWeight = 400;
	private const int BoldWeight = 700;

	/// <summary>
	/// The most characters drawn into the atlas: past this a character is drawn as the library's question mark, and said
	/// once. Six thousand at the Wiki's eight sizes is an atlas of about 4096 by 6000.
	/// </summary>
	private const int Most = 6000;

	private static readonly object Gate = new();
	private static readonly SortedSet<char> Wanted = new();
	private static bool _asked;
	private static bool _full;

	/// <summary>What makes the atlas again with every character noted: set by <see cref="CImGuiTypeface"/>.</summary>
	public static Action? Rebuild { get; set; }

	/// <summary>
	/// Notes the wide characters of a text a window is to draw, and asks for the atlas to be made again after the frame
	/// where one is new. On any thread: a page is read beside the frame.
	/// </summary>
	public static void Note(string text)
	{
		bool added = false;
		lock (Gate)
		{
			foreach (char c in text)
			{
				if (CWideText.IsWide(c) && !Wanted.Contains(c))
				{
					if (Wanted.Count >= Most)
					{
						if (!_full)
						{
							_full = true;
							CDiagnostics.Warn($"Dear ImGui's windows hold {Most} Chinese characters, the most they are given: any more are drawn as a question mark");
						}
						break;
					}
					Wanted.Add(c);
					added = true;
				}
			}
			if (!added || _asked)
			{
				return;
			}
			_asked = true;
		}
		Callable.From(() =>
		{
			lock (Gate)
			{
				_asked = false;
			}
			Rebuild?.Invoke();
		}).CallDeferred();
	}

	/// <summary>A glyph asked for: its rectangle in the atlas and where its pixels are in the text server's.</summary>
	public readonly record struct CAsked(int Rectangle, Rid Font, Vector2I Size, long Glyph, long Texture, Rect2 Source);

	private static FontVariation? _regular, _bold;
	private static float _emPerHeight, _ascentPerHeight;

	/// <summary>The typeface at a weight, made once; null where it is not shipped.</summary>
	private static Rid? Face(bool bold)
	{
		if (_regular is null)
		{
			if (!ResourceLoader.Exists(TypefacePath) || GD.Load<FontFile>(TypefacePath) is not { } file)
			{
				return null;
			}
			long weight = TextServerManager.GetPrimaryInterface().NameToTag("wght");
			_regular = new FontVariation { BaseFont = file, VariationOpentype = new Godot.Collections.Dictionary { [weight] = RegularWeight } };
			_bold = new FontVariation { BaseFont = file, VariationOpentype = new Godot.Collections.Dictionary { [weight] = BoldWeight } };
			// The library sizes a font by its line, top of the tallest letter to the foot of the lowest; an em of it, and
			// where its baseline stands in that line, are the Latin font's - Liberation Sans, every face of it alike. Its own
			// face is asked, by its own RID: the font's height counts its fallbacks', and in a Chinese game that is this
			// typeface's, a third taller.
			if (GD.Load<FontFile>(LatinPath) is { } latin)
			{
				const int Probe = 1000;
				TextServer server = TextServerManager.GetPrimaryInterface();
				Rid own = latin.GetRids()[0];
				float ascent = (float)server.FontGetAscent(own, Probe), height = ascent + (float)server.FontGetDescent(own, Probe);
				_emPerHeight = Probe / height;
				_ascentPerHeight = ascent / height;
			}
			else
			{
				_emPerHeight = 0.895f;
				_ascentPerHeight = 0.81f;
			}
		}
		return (bold ? _bold! : _regular).GetRids()[0];
	}

	/// <summary>
	/// Asks the atlas for a rectangle for each character noted in each of its fonts, as a glyph of that font's own; the
	/// fonts' sizes, as they were added, times <paramref name="scale"/>, and their weights. Before the atlas is built.
	/// </summary>
	public static List<CAsked> Ask(ImFontAtlasPtr atlas, IReadOnlyList<(int Size, bool Bold)> fonts, float scale)
	{
		var asked = new List<CAsked>();
		char[] wanted;
		lock (Gate)
		{
			wanted = new char[Wanted.Count];
			Wanted.CopyTo(wanted);
		}
		if (wanted.Length == 0 || !CImGuiText.Chinese)
		{
			return asked;
		}
		TextServer server = TextServerManager.GetPrimaryInterface();
		for (int i = 0; i < fonts.Count && i < atlas.Fonts.Size; i++)
		{
			if (Face(fonts[i].Bold) is not { } face)
			{
				return asked;
			}
			ImFontPtr font = atlas.Fonts[i];
			// The library's own cast of a size times its scale.
			int line = (int)(fonts[i].Size * scale);
			int em = Math.Max(1, (int)MathF.Round(line * _emPerHeight));
			float baseline = MathF.Ceiling(line * _ascentPerHeight);
			var size = new Vector2I(em, 0);
			foreach (char c in wanted)
			{
				long glyph = server.FontGetGlyphIndex(face, em, c, 0);
				if (glyph == 0)
				{
					continue;
				}
				server.FontRenderGlyph(face, size, glyph);
				Rect2 source = server.FontGetGlyphUVRect(face, size, glyph);
				Vector2 offset = server.FontGetGlyphOffset(face, size, glyph);
				float advance = server.FontGetGlyphAdvance(face, em, glyph).X;
				int width = Math.Max(1, (int)source.Size.X), height = Math.Max(1, (int)source.Size.Y);
				int rectangle = atlas.AddCustomRectFontGlyph(font, c, width, height, advance,
					new System.Numerics.Vector2(offset.X, baseline + offset.Y));
				asked.Add(new CAsked(rectangle, face, size, glyph, server.FontGetGlyphTextureIdx(face, size, glyph), source));
			}
		}
		return asked;
	}

	/// <summary>Draws each glyph asked for into its rectangle of the built atlas's pixels, RGBA, white with the glyph's coverage.</summary>
	public static void Draw(ImFontAtlasPtr atlas, List<CAsked> asked, byte[] pixels, int width)
	{
		if (asked.Count == 0)
		{
			return;
		}
		TextServer server = TextServerManager.GetPrimaryInterface();
		var images = new Dictionary<(Rid, Vector2I, long), (byte[] Data, int Width, int Stride, int Alpha)>();
		foreach (CAsked glyph in asked)
		{
			// A character with no ink - the full-width space - has no texture at all: its rectangle stays empty, its advance
			// all there is of it. Asked for one, the text server answers an error and no image.
			if (glyph.Texture < 0 || glyph.Source.Size.X < 1 || glyph.Source.Size.Y < 1)
			{
				continue;
			}
			if (!images.TryGetValue((glyph.Font, glyph.Size, glyph.Texture), out var image))
			{
				Image? texture = server.FontGetTextureImage(glyph.Font, glyph.Size, glyph.Texture);
				if (texture is null || texture.IsEmpty())
				{
					images[(glyph.Font, glyph.Size, glyph.Texture)] = (Array.Empty<byte>(), 0, 0, 0);
					continue;
				}
				(int stride, int alpha) = texture.GetFormat() switch
				{
					Image.Format.La8 => (2, 1),
					Image.Format.Rgba8 => (4, 3),
					Image.Format.L8 => (1, 0),
					_ => (0, 0),
				};
				image = (texture.GetData(), texture.GetWidth(), stride, alpha);
				images[(glyph.Font, glyph.Size, glyph.Texture)] = image;
			}
			if (image.Stride == 0)
			{
				continue;
			}
			ImFontAtlasCustomRectPtr rectangle = atlas.GetCustomRectByIndex(glyph.Rectangle);
			int fromX = (int)glyph.Source.Position.X, fromY = (int)glyph.Source.Position.Y;
			int w = Math.Min(rectangle.Width, (int)glyph.Source.Size.X), h = Math.Min(rectangle.Height, (int)glyph.Source.Size.Y);
			for (int y = 0; y < h; y++)
			{
				for (int x = 0; x < w; x++)
				{
					byte coverage = image.Data[((fromY + y) * image.Width + fromX + x) * image.Stride + image.Alpha];
					int to = ((rectangle.Y + y) * width + rectangle.X + x) * 4;
					pixels[to] = 255;
					pixels[to + 1] = 255;
					pixels[to + 2] = 255;
					pixels[to + 3] = coverage;
				}
			}
		}
	}
}
