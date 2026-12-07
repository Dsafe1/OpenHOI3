using System;
using System.Collections.Generic;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Screens;

/// <summary>
/// The typeface every Dear ImGui window of the client draws in - the mod's pages (<c>docs/mechanics/modwindows.md</c>),
/// the AI debugger (<c>docs/aidebug.md</c>) and the Wiki (<c>docs/mechanics/wiki.md</c>): one of the typefaces
/// shipped, as everything drawn is, the library's own default being a bitmap of a dozen pixels. Set once for the
/// program, by whichever window comes first.
///
/// The first font of the atlas, which every window but the Wiki draws in, is Liberation Sans at 16 and nothing else.
/// After it come the Wiki's own (<see cref="EWikiFont"/>), at the text size its reader chose (<see cref="WikiSize"/>):
/// the library this client has (1.91) draws a font only at the sizes it was loaded at, so each size is a font of its
/// own, sharp, where a font scaled is blurred - the body, regular and bold, and larger ones for the headings and the
/// title. Only the Wiki's chosen size is loaded, its letters those of the European scripts; another size chosen loads
/// the atlas again, after the frame. In a game whose text is Chinese every font holds as well the Chinese characters the
/// windows were handed, drawn in by <see cref="CImGuiWideGlyphs"/>, and a new one turning up loads the atlas again.
/// </summary>
public static class CImGuiTypeface
{
	private const string TypefacePath = "res://fonts/LiberationSans-Regular.ttf";
	private const string BoldPath = "res://fonts/LiberationSans-Bold.ttf";
	private const string ItalicPath = "res://fonts/LiberationSans-Italic.ttf";
	private const string BoldItalicPath = "res://fonts/LiberationSans-BoldItalic.ttf";
	private const int TypefaceSize = 16;

	/// <summary>The Wiki's text sizes, small, normal and large: its body's pixels.</summary>
	public static readonly int[] WikiSizes = { 14, 16, 19 };

	/// <summary>Each of <see cref="EWikiFont"/>'s size against the body's, and its face: 0 regular, 1 bold, 2 italic, 3 both.</summary>
	private static readonly (float Scale, int Face)[] WikiFaces = { (1f, 0), (1f, 1), (1.15f, 1), (1.35f, 0), (1.7f, 0), (1f, 2), (1f, 3) };

	/// <summary>The Wiki's four faces, regular, bold, italic and both, the regular standing in for one that did not load; null without the first two.</summary>
	private static FontFile[]? WikiFiles()
	{
		if (GD.Load<FontFile>(TypefacePath) is not { } typeface || GD.Load<FontFile>(BoldPath) is not { } bold)
		{
			return null;
		}
		return new[] { typeface, bold, GD.Load<FontFile>(ItalicPath) ?? typeface, GD.Load<FontFile>(BoldItalicPath) ?? bold };
	}

	/// <summary>
	/// The letters the Wiki's fonts hold: Latin with its extensions, Greek, Cyrillic, punctuation, currency, arrows and
	/// the geometric shapes - what a page of names from the game's localisation needs, in an atlas a fraction the size of
	/// the typeface's every glyph at five sizes. Pinned: the library keeps a pointer to it and reads it as it builds the
	/// atlas, after the call that is handed it has returned.
	/// </summary>
	private static readonly ushort[] WikiLetters = Pinned(
		0x0020, 0x02FF, 0x0370, 0x03FF, 0x0400, 0x052F, 0x1E00, 0x1EFF, 0x2000, 0x206F, 0x20A0, 0x20CF, 0x2100, 0x215F,
		0x2190, 0x21FF, 0x2212, 0x2212, 0x25A0, 0x25FF, 0);

	/// <summary>
	/// The first font's letters: the library's own default, Latin-1, with the rest of Latin Extended-A and the characters
	/// Windows-1252 gives 0x80 to 0x9F (<see cref="Remap"/>), so that a name of the game's drawn in a mod's window or the AI
	/// debugger finds its š or its curly quote. Pinned, as <see cref="WikiLetters"/> is.
	/// </summary>
	private static readonly ushort[] FirstLetters = Pinned(
		0x0020, 0x017F, 0x0192, 0x0192, 0x02C6, 0x02C6, 0x02DC, 0x02DC, 0x2013, 0x2014, 0x2018, 0x201E, 0x2020, 0x2022,
		0x2026, 0x2026, 0x2030, 0x2030, 0x2039, 0x203A, 0x20AC, 0x20AC, 0x2122, 0x2122, 0);

	/// <summary>
	/// Every font of a built atlas drawing each of 0x80 to 0x9F as the character Windows-1252 gives it - as the game's
	/// interface draws a text (<see cref="CWindows1252.ToDisplay"/>). The game's texts are held as their bytes, so "I.
	/// Ustaška divizija" reaches a window with the control U+009A where its š is, and the typeface has no glyph there:
	/// the library would draw its fallback, a question mark. Remapped in the font itself, a text keeps its length and
	/// what is measured of it is what is drawn. To be done after each build, which clears it.
	/// </summary>
	private static void Remap(ImFontAtlasPtr atlas)
	{
		for (int i = 0; i < atlas.Fonts.Size; i++)
		{
			ImFontPtr font = atlas.Fonts[i];
			foreach ((char code, char shown) in CWindows1252.Displayed)
			{
				font.AddRemapChar(code, shown);
			}
		}
	}

	private static ushort[] Pinned(params ushort[] values)
	{
		ushort[] pinned = GC.AllocateArray<ushort>(values.Length, pinned: true);
		values.CopyTo(pinned, 0);
		return pinned;
	}

	private static bool _set;
	private static int _wikiFirst = -1;

	/// <summary>The Wiki's text size, an index of <see cref="WikiSizes"/>: kept with the player's settings (<c>wiki_font_size</c>).</summary>
	public static int WikiSize { get; private set; } = 1;

	/// <summary>Raised once the atlas holds the Wiki's fonts at a new size: what was measured in the old one is to be measured again.</summary>
	public static event Action? WikiSizeChanged;

	public static void Ensure()
	{
		if (_set)
		{
			return;
		}
		_set = true;
		Load();
	}

	/// <summary>The Wiki's text at another size: the atlas is made again once this frame is done, the library refusing it during one.</summary>
	public static void SetWikiSize(int size)
	{
		size = Math.Clamp(size, 0, WikiSizes.Length - 1);
		if (size == WikiSize)
		{
			return;
		}
		WikiSize = size;
		// Chosen before the fonts are first loaded - a player's setting as the Wiki is made - they are loaded at it then.
		if (!_set)
		{
			return;
		}
		Callable.From(() =>
		{
			Load();
			WikiSizeChanged?.Invoke();
		}).CallDeferred();
	}

	/// <summary>A font of the Wiki's, at the size chosen; null where the typeface did not load.</summary>
	public static ImFontPtr? Wiki(EWikiFont font)
	{
		ImFontAtlasPtr atlas = ImGui.GetIO().Fonts;
		int index = _wikiFirst + (int)font;
		return _wikiFirst >= 0 && index < atlas.Fonts.Size ? atlas.Fonts[index] : null;
	}

	/// <summary>Each font of the atlas, in order, at the size it was added at and whether it is bold: what its Chinese is drawn at.</summary>
	private static readonly List<(int Size, bool Bold)> Fonts = new();

	/// <summary>The Chinese glyphs asked of the atlas being built, drawn once it is (<see cref="CImGuiWideGlyphs"/>).</summary>
	private static List<CImGuiWideGlyphs.CAsked> _asked = new();

	private static bool Bold(int face) => face is 1 or 3;

	private static void Load()
	{
		if (GD.Load<FontFile>(TypefacePath) is not { } typeface)
		{
			return;
		}
		// The library makes the atlas again of itself too - its scale changed - and asks for the Chinese each time. A fault
		// in either step is said and costs the Chinese alone: thrown through the library's rebuild it would leave the atlas
		// half made and every window of it undrawable.
		ImGuiGD.FontsAdded = (atlas, scale) =>
		{
			try
			{
				_asked = CImGuiWideGlyphs.Ask(atlas, Fonts, scale);
			}
			catch (Exception fault)
			{
				_asked = new();
				GD.PushError($"The Chinese characters of the ImGui windows could not be asked for: {fault}");
			}
		};
		ImGuiGD.AtlasBuilt = (atlas, pixels, width, _) =>
		{
			try
			{
				CImGuiWideGlyphs.Draw(atlas, _asked, pixels, width);
			}
			catch (Exception fault)
			{
				GD.PushError($"The Chinese characters of the ImGui windows could not be drawn: {fault}");
			}
		};
		CImGuiWideGlyphs.Rebuild = Reload;
		ImGuiGD.ResetFonts();
		Fonts.Clear();
		ImGuiGD.AddFont(typeface, TypefaceSize, false, FirstLetters);
		Fonts.Add((TypefaceSize, false));
		_wikiFirst = -1;
		if (WikiFiles() is { } faces)
		{
			_wikiFirst = 1;
			int body = WikiSizes[WikiSize];
			foreach ((float scale, int face) in WikiFaces)
			{
				int size = (int)MathF.Round(body * scale);
				ImGuiGD.AddFont(faces[face], size, false, WikiLetters);
				Fonts.Add((size, Bold(face)));
			}
		}
		ImGuiGD.RebuildFontAtlas();
		Remap(ImGui.GetIO().Fonts);
	}

	/// <summary>
	/// The atlas made again with the Chinese characters noted since it was last made (<see cref="CImGuiWideGlyphs.Note"/>),
	/// after the frame they turned up in; what was measured in the old one is measured again, as after a new text size.
	/// </summary>
	private static void Reload()
	{
		if (!_set)
		{
			return;
		}
		Load();
		WikiSizeChanged?.Invoke();
	}

	/// <summary>
	/// An atlas of its own for the Wiki's cards (<see cref="CWikiCardPainter"/>), laid out as the library's is - the first
	/// font, then the Wiki's faces - so that <see cref="Wiki"/>, asked while a card's context is current, finds them; each at
	/// the normal text size times <paramref name="scale"/>, sharp in a picture larger than the window draws. Its texture is
	/// made here and is the caller's to keep while the atlas is used; null where the typefaces did not load.
	/// </summary>
	public static unsafe (ImFontAtlasPtr Atlas, ImageTexture Texture)? CardAtlas(float scale)
	{
		if (GD.Load<FontFile>(TypefacePath) is not { } typeface || WikiFiles() is not { } faces || _wikiFirst != 1)
		{
			return null;
		}
		var atlas = new ImFontAtlasPtr(ImGuiNative.ImFontAtlas_ImFontAtlas());
		void Add(FontFile file, int size, ushort[]? letters)
		{
			ImFontConfig* config = ImGuiNative.ImFontConfig_ImFontConfig();
			int length = file.Data.Length;
			// The library's to free with the atlas.
			IntPtr data = ImGui.MemAlloc((uint)length);
			System.Runtime.InteropServices.Marshal.Copy(file.Data, 0, data, length);
			fixed (ushort* ranges = letters)
			{
				atlas.AddFontFromMemoryTTF(data, length, size, new ImFontConfigPtr(config), letters is null ? atlas.GetGlyphRangesDefault() : (IntPtr)ranges);
			}
			ImGuiNative.ImFontConfig_destroy(config);
		}
		var fonts = new List<(int Size, bool Bold)>();
		int first = (int)MathF.Round(TypefaceSize * scale);
		Add(typeface, first, FirstLetters);
		fonts.Add((first, false));
		int body = (int)MathF.Round(WikiSizes[1] * scale);
		foreach ((float faceScale, int face) in WikiFaces)
		{
			int size = (int)MathF.Round(body * faceScale);
			Add(faces[face], size, WikiLetters);
			fonts.Add((size, Bold(face)));
		}
		// A card's Chinese, as the window's: the characters noted, drawn at the card's sizes.
		List<CImGuiWideGlyphs.CAsked> asked = CImGuiWideGlyphs.Ask(atlas, fonts, 1f);
		atlas.GetTexDataAsRGBA32(out byte* pixels, out int width, out int height, out int bytesPerPixel);
		Remap(atlas);
		byte[] copied = new byte[width * height * bytesPerPixel];
		System.Runtime.InteropServices.Marshal.Copy((IntPtr)pixels, copied, 0, copied.Length);
		CImGuiWideGlyphs.Draw(atlas, asked, copied, width);
		ImageTexture texture = ImageTexture.CreateFromImage(Image.CreateFromData(width, height, false, Image.Format.Rgba8, copied));
		atlas.SetTexID((IntPtr)texture.GetRid().Id);
		atlas.ClearTexData();
		return (atlas, texture);
	}
}
