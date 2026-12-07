using System;
using System.Collections.Generic;
using Godot;
using Godot.Collections;
using OpenHOI3.Content;

namespace OpenHOI3.Gfx;

/// <summary>
/// The typefaces that come with the game, and which of them stands for each typeface
/// the original's fonts were made from. Nothing is taken from the machine the game
/// runs on: what is in <c>fonts/</c> is all there is, so text is the same everywhere.
/// See <c>fonts/readme.md</c> and <c>docs/mechanics/interface.md</c>, section 6.
/// </summary>
public sealed class CShippedTypefaces
{
	private const string Directory = "res://fonts/";

	private const int BoldWeight = 700;

	/// <summary>The ordinary weight, asked by number of a typeface whose file is another (<see cref="CShippedTypeface.RegularByNumber"/>).</summary>
	private const int RegularWeight = 400;

	/// <summary>What stands for a typeface that has no stand-in of its own.</summary>
	private static readonly CShippedTypeface Default = new("LiberationSans-Regular.ttf",
		"LiberationSans-Bold.ttf", "LiberationSans-Italic.ttf", "LiberationSans-BoldItalic.ttf");

	/// <summary>
	/// What stands for every Chinese typeface, and what every other typeface falls back on for a Chinese character in a
	/// game of that character set (<see cref="UseWideFallback"/>): Noto Sans SC, every weight in one file.
	/// </summary>
	private static readonly CShippedTypeface Chinese = new("NotoSansSC-Variable.ttf", VariableWeight: true, Wide: true, RegularByNumber: true);

	/// <summary>
	/// By the name a font descriptor gives. Liberation Sans was drawn to Arial's widths;
	/// the others are near relatives - a humanist sans for Trebuchet, a condensed gothic
	/// for Franklin Gothic's, a Garamond for Garamond, a heavy condensed for Impact, a Fraktur
	/// for Olde English and a faux-Cyrillic for KyrillaSansSerif.
	/// </summary>
	private static readonly System.Collections.Generic.Dictionary<string, CShippedTypeface> Stands =
		new(StringComparer.OrdinalIgnoreCase)
		{
			["Arial"] = Default with { SameWidths = true },
			["Tahoma"] = Default,
			["Courier"] = new("LiberationMono-Regular.ttf", "LiberationMono-Bold.ttf"),
			["Courier New"] = new("LiberationMono-Regular.ttf", "LiberationMono-Bold.ttf", SameWidths: true),
			// kart_font's, the province names' on the map: a typewriter face whose letters run 28 to 40 pixels wide.
			["Another Typewriter"] = new("LiberationMono-Regular.ttf", "LiberationMono-Bold.ttf"),
			["Trebuchet MS"] = new("FiraSans-Regular.ttf", "FiraSans-Bold.ttf"),
			["Franklin Gothic Demi Cond"] = new("BarlowCondensed-SemiBold.ttf"),
			["Garamond"] = new("EBGaramond-Variable.ttf", VariableWeight: true),
			["Adobe Garamond Pro"] = new("EBGaramond-Variable.ttf", VariableWeight: true),
			["Impact"] = new("Anton-Regular.ttf"),
			// axis_country's, the Axis names on the map: a blackletter, here a Fraktur - downloaded, not in the repository.
			["Olde English"] = new("BreitkopfFraktur.ttf", Fetched: true),
			// comintern_country's, the Comintern names on the map: Latin letters drawn as Cyrillic ones.
			["KyrillaSansSerif"] = new("CodeRedOctober.ttf"),
			// The typefaces a Chinese translation names, by Windows' names for them and their own: Song, Kai, Li, You
			// Yuan, Hei, Fang Song and YaHei - one sans for them all.
			["SimSun"] = Chinese, ["NSimSun"] = Chinese, ["宋体"] = Chinese, ["新宋体"] = Chinese,
			["KaiTi"] = Chinese, ["KaiTi_GB2312"] = Chinese, ["楷体"] = Chinese, ["楷体_GB2312"] = Chinese,
			["LiSu"] = Chinese, ["隶书"] = Chinese, ["YouYuan"] = Chinese, ["YoYuan"] = Chinese, ["幼圆"] = Chinese,
			["SimHei"] = Chinese, ["黑体"] = Chinese, ["FangSong"] = Chinese, ["FangSong_GB2312"] = Chinese,
			["仿宋"] = Chinese, ["仿宋_GB2312"] = Chinese, ["Microsoft YaHei"] = Chinese,
			["微软雅黑"] = Chinese,
		};

	private readonly System.Collections.Generic.Dictionary<string, FontFile?> _files = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _unknown = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The typeface every other falls back on for a character it lacks, or none.</summary>
	private FontFile? _fallback;

	private bool _fallbackSet;

	/// <summary>
	/// Whether every typeface handed out falls back on the Chinese one for a character it has none of: a game whose text
	/// is Chinese, where a font the translation left as it was still has Chinese to draw. Said before any is asked for.
	/// A Western game has none, so that its text is what it always was.
	/// </summary>
	public void UseWideFallback(bool wide)
	{
		_fallbackSet = true;
		_fallback = null;
		_regularWide = null;
		if (!wide)
		{
			return;
		}
		if (!Exists(Chinese.Regular))
		{
			CDiagnostics.Warn($"The typeface '{Directory}{Chinese.Regular}' is missing, so this game's Chinese "
				+ "text has no letters to be drawn in");
			return;
		}
		_fallback = Load(Chinese.Regular);
	}

	/// <summary>Whether a Chinese game's fallback is there to draw with.</summary>
	public bool HasWideFallback => _fallback is not null;

	/// <summary>
	/// The Chinese typeface at its bold weight, made once: what a heavy typeface's Chinese is drawn in, and a bold
	/// Chinese font or the map's country names (<see cref="Wide"/>), which ask for it a letter at a time as they draw.
	/// </summary>
	private Font? _boldWide;

	private Font? BoldWide(FontFile? file) => file is null ? null : _boldWide ??= Weighted(Chinese, file, bold: true);

	/// <summary>
	/// The Chinese typeface at its ordinary weight, made once: what every other typeface falls back on, and a Chinese font
	/// that is not bold. Its file's own weight is its thinnest (<see cref="CShippedTypeface.RegularByNumber"/>).
	/// </summary>
	private Font? _regularWide;

	private Font? RegularWide(FontFile? file) => file is null ? null : _regularWide ??= Weighted(Chinese, file, bold: false);

	/// <summary>
	/// The fallback for one of the files of <c>fonts/</c>: at its bold weight for a bold or a heavy file - its name says
	/// so, or it is Anton - so that Chinese among bold letters is not thin beside them.
	/// </summary>
	private Font FallbackFor(string fileName)
	{
		bool heavy = fileName.Contains("Bold", StringComparison.OrdinalIgnoreCase)
			|| fileName.StartsWith("Anton", StringComparison.OrdinalIgnoreCase);
		if (!heavy)
		{
			return RegularWide(_fallback)!;
		}
		return BoldWide(_fallback)!;
	}

	/// <summary>Gives a font made outside <c>fonts/</c> - a mod's own, a font's own glyphs - the same fallback.</summary>
	public void GiveFallback(FontFile font)
	{
		if (_fallback is not null && !ReferenceEquals(font, _fallback))
		{
			font.Fallbacks = new Godot.Collections.Array<Font> { RegularWide(_fallback)! };
		}
	}

	/// <summary>
	/// Whether the typeface that stands for a name is a wide one that is there to draw with - a Chinese face's stand-in.
	/// </summary>
	public bool IsWide(string face)
	{
		return Stands.TryGetValue(face, out CShippedTypeface? typeface) && typeface.Wide && Exists(typeface.Regular);
	}

	/// <summary>
	/// The wide typeface itself, for a font whose descriptor says its characters are Chinese whatever it names; null where
	/// it is not there. Each weight is one font for the run, however often it is asked for.
	/// </summary>
	public Font? Wide(bool bold, out string fileName)
	{
		fileName = Chinese.Regular;
		if (!Exists(Chinese.Regular))
		{
			return null;
		}
		FontFile? file = Load(Chinese.Regular);
		return bold ? BoldWide(file) : RegularWide(file);
	}

	/// <summary>
	/// A typeface's file at the weight asked: where one file holds every weight, bold is a setting of it - and so is the
	/// ordinary weight where the file's own is another (<see cref="CShippedTypeface.RegularByNumber"/>).
	/// </summary>
	private static Font? Weighted(CShippedTypeface typeface, FontFile? file, bool bold)
	{
		if (file is null || !typeface.VariableWeight || (!bold && !typeface.RegularByNumber))
		{
			return file;
		}
		long weight = TextServerManager.GetPrimaryInterface().NameToTag("wght");
		return new FontVariation
		{
			BaseFont = file,
			VariationOpentype = new Dictionary { [weight] = bold ? BoldWeight : RegularWeight },
		};
	}

	/// <summary>
	/// The typeface to draw a font in, by the name its descriptor gives the original's.
	/// </summary>
	/// <param name="sameWidths">Whether its letters are as wide as the original's.</param>
	public Font? For(string face, bool bold, bool italic, out bool sameWidths)
	{
		return For(face, bold, italic, out sameWidths, out _);
	}

	/// <summary>The same, saying which file of <c>fonts/</c> it is, for a report.</summary>
	public Font? For(string face, bool bold, bool italic, out bool sameWidths, out string fileName)
	{
		if (!Stands.TryGetValue(face, out CShippedTypeface? typeface))
		{
			typeface = Default;
			if (face.Length > 0 && _unknown.Add(face))
			{
				CDiagnostics.Warn($"No shipped typeface stands for '{face}'; text in it is drawn in Liberation Sans");
			}
		}
		sameWidths = typeface.SameWidths;

		string name = (bold, italic) switch
		{
			(true, true) => typeface.BoldItalic ?? typeface.Bold ?? typeface.Regular,
			(true, false) => typeface.Bold ?? typeface.Regular,
			(false, true) => typeface.Italic ?? typeface.Regular,
			_ => typeface.Regular,
		};
		fileName = name;
		if (typeface.Fetched && !Exists(name))
		{
			// Not downloaded: Liberation Sans in its place, said once (fonts/readme.md).
			if (_unknown.Add(name))
			{
				CDiagnostics.Warn($"The typeface '{Directory}{name}' is not downloaded, so text in '{face}' is drawn in "
					+ "Liberation Sans; fonts/readme.md says where to get it");
			}
			return For("", bold, italic, out sameWidths, out fileName);
		}
		// The Chinese typeface's two weights are each one font for the run, as its fallback and its stand-ins share them.
		if (ReferenceEquals(typeface, Chinese))
		{
			return bold ? BoldWide(Load(name)) : RegularWide(Load(name));
		}
		return Weighted(typeface, Load(name), bold);
	}

	/// <summary>
	/// Whether the file is in <c>fonts/</c>. Run from the editor the file itself is asked, since its <c>.import</c>, which the
	/// repository keeps, answers for it whether or not it was downloaded; an export holds no source files, and its pack only
	/// what was there to import.
	/// </summary>
	private static bool Exists(string name)
	{
		string path = Directory + name;
		return OS.HasFeature("editor") ? FileAccess.FileExists(path) : ResourceLoader.Exists(path);
	}

	private FontFile? Load(string name)
	{
		if (_files.TryGetValue(name, out FontFile? cached))
		{
			return cached;
		}

		string path = Directory + name;
		FontFile? file = null;
		if (ResourceLoader.Exists(path))
		{
			file = ResourceLoader.Load<FontFile>(path);
		}
		else if (FileAccess.FileExists(path))
		{
			// Not imported by the editor yet: the file's own bytes do as well.
			file = new FontFile { Data = FileAccess.GetFileAsBytes(path) };
		}

		if (file is null)
		{
			CDiagnostics.Error($"The shipped typeface '{path}' is missing");
		}
		else
		{
			// A character the typeface lacks stays missing. Reaching for whatever the
			// machine has would make text differ from one machine to the next.
			file.AllowSystemFallback = false;
			// The file is one resource for the whole run: a Chinese game gives it the Chinese typeface to fall back on,
			// and any other takes that away again.
			if (_fallbackSet && !string.Equals(name, Chinese.Regular, StringComparison.OrdinalIgnoreCase))
			{
				file.Fallbacks = _fallback is null ? new Godot.Collections.Array<Font>()
					: new Godot.Collections.Array<Font> { FallbackFor(name) };
			}
		}
		_files[name] = file;
		return file;
	}
}
