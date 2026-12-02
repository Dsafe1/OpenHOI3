using System;
using Godot;
using ImGuiGodot;
using ImGuiNET;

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
/// the atlas again, after the frame.
/// </summary>
public static class CImGuiTypeface
{
	private const string TypefacePath = "res://fonts/LiberationSans-Regular.ttf";
	private const string BoldPath = "res://fonts/LiberationSans-Bold.ttf";
	private const int TypefaceSize = 16;

	/// <summary>The Wiki's text sizes, small, normal and large: its body's pixels.</summary>
	public static readonly int[] WikiSizes = { 14, 16, 19 };

	/// <summary>Each of <see cref="EWikiFont"/>'s size against the body's, and whether bold.</summary>
	private static readonly (float Scale, bool Bold)[] WikiFaces = { (1f, false), (1f, true), (1.15f, true), (1.35f, false), (1.7f, false) };

	/// <summary>
	/// The letters the Wiki's fonts hold: Latin with its extensions, Greek, Cyrillic, punctuation, currency, arrows and the
	/// geometric shapes - what a page of names from the game's localisation needs, in an atlas a fraction the size of
	/// the typeface's every glyph at five sizes. Pinned: the library keeps a pointer to it and reads it as it builds the
	/// atlas, after the call that is handed it has returned.
	/// </summary>
	private static readonly ushort[] WikiLetters = Pinned(
		0x0020, 0x024F, 0x0370, 0x03FF, 0x0400, 0x052F, 0x1E00, 0x1EFF, 0x2000, 0x206F, 0x20A0, 0x20CF, 0x2100, 0x215F,
		0x2190, 0x21FF, 0x2212, 0x2212, 0x25A0, 0x25FF, 0);

	private static ushort[] Pinned(params ushort[] values)
	{
		ushort[] pinned = GC.AllocateArray<ushort>(values.Length, pinned: true);
		values.CopyTo(pinned, 0);
		return pinned;
	}

	private static bool _set;
	private static int _wikiFirst = -1;

	/// <summary>The Wiki's text size, an index of <see cref="WikiSizes"/>: kept for the program's run.</summary>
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

	private static void Load()
	{
		if (GD.Load<FontFile>(TypefacePath) is not { } typeface)
		{
			return;
		}
		ImGuiGD.ResetFonts();
		ImGuiGD.AddFont(typeface, TypefaceSize);
		_wikiFirst = -1;
		if (GD.Load<FontFile>(BoldPath) is { } bold)
		{
			_wikiFirst = 1;
			int body = WikiSizes[WikiSize];
			foreach ((float scale, bool isBold) in WikiFaces)
			{
				ImGuiGD.AddFont(isBold ? bold : typeface, (int)MathF.Round(body * scale), false, WikiLetters);
			}
		}
		ImGuiGD.RebuildFontAtlas();
	}
}
