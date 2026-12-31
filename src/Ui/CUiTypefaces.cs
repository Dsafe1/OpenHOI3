using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Ui;

/// <summary>
/// The typefaces a theme's <c>font</c> tokens name, as Godot draws them (<c>docs/mechanics/uilanguage.md</c>, section 8.1):
/// a mod's own file, found in the frontmost layer that has it and loaded once; a font the <c>.gfx</c> files declare, its
/// typeface as the engine draws that font (<c>interface.md</c>, section 6); or, for a hole, the engine's shipped typeface.
/// Nothing is taken from the machine: no system fallback on any of them. A file that will not load is reported once and
/// the shipped typeface drawn in its place.
/// </summary>
public sealed class CUiTypefaces
{
	private const string ShippedPath = "res://fonts/LiberationSans-Regular.ttf";

	private readonly CGuiFonts? _fonts;
	private readonly CDirectorySettings? _directories;
	private readonly Dictionary<string, Font> _files = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _reported = new(StringComparer.OrdinalIgnoreCase);
	private Font? _shipped;

	public CUiTypefaces(CGuiFonts? fonts, CDirectorySettings? directories)
	{
		_fonts = fonts;
		_directories = directories;
	}

	/// <summary>The engine's own typeface: what a hole in the theme is drawn in.</summary>
	public Font Shipped
	{
		get
		{
			if (_shipped is null)
			{
				var file = GD.Load<FontFile>(ShippedPath);
				file.AllowSystemFallback = false;
				_shipped = file;
			}
			return _shipped;
		}
	}

	/// <summary>The typeface a token names.</summary>
	/// <param name="enlarged">Drawn from distance fields, for words a <c>view</c> enlarges: the mod's own files alone.</param>
	public Font For(CUiFontToken token, bool enlarged = false)
	{
		if (token.File.Length > 0)
		{
			return (enlarged ? Fields(token.File) : File(token.File)) ?? Shipped;
		}
		if (token.Gui.Length > 0)
		{
			if (_fonts?.Find(token.Gui)?.Font is { } font)
			{
				return font;
			}
			if (_reported.Add("gui:" + token.Gui))
			{
				CDiagnostics.Problem($"interface language: the font token '{token.Name}' names the font '{token.Gui}', which no .gfx file declares; "
					+ "its text is drawn in the engine's own typeface");
			}
		}
		return Shipped;
	}

	private readonly Dictionary<string, Font?> _fields = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The size a letter's distance field is made at, and how far round it the distance runs, in its pixels.</summary>
	private const int FieldSize = 48, FieldRange = 8;

	/// <summary>
	/// A mod's typeface as distance fields, its Latin letters made at once: a letter's is made as it is first drawn, some
	/// thousandths of a second each, which a page of new words would hold a frame by.
	/// </summary>
	public Font? Fields(string gameRelative)
	{
		if (_fields.TryGetValue(gameRelative, out Font? known))
		{
			return known;
		}
		FontFile? made = NewFields(gameRelative);
		if (made is not null)
		{
			Letters(made);
		}
		return made;
	}

	private FontFile? NewFields(string gameRelative)
	{
		FontFile? made = File(gameRelative) is not FontFile plain ? null : new FontFile
		{
			Data = plain.Data, AllowSystemFallback = false, MultichannelSignedDistanceField = true, MsdfPixelRange = FieldRange, MsdfSize = FieldSize,
		};
		_ = made?.GetRids();                                // the renderer's typeface made here and now: its first asking is not guarded, and a worker and a frame may be the first at once (BeginFields)
		_fields[gameRelative] = made;
		return made;
	}

	private static void Letters(FontFile face)
	{
		face.RenderRange(0, new Vector2I(FieldSize, 0), 0x20, 0x7E);
		face.RenderRange(0, new Vector2I(FieldSize, 0), 0xA0, 0xFF);
	}

	private System.Threading.Tasks.Task _letters = System.Threading.Tasks.Task.CompletedTask;

	/// <summary>
	/// The fields of these typefaces begun beside the load, for <see cref="FieldsMade"/> to wait for at its end: two dozen typefaces' letters are over
	/// half a second of work. A letter drawn meanwhile is waited for by the renderer, which has the typeface to itself as it makes one.
	/// </summary>
	public void BeginFields(IEnumerable<string> files)
	{
		var made = new List<FontFile>();
		foreach (string file in files)
		{
			if (!_fields.ContainsKey(file) && NewFields(file) is { } face)
			{
				made.Add(face);
			}
		}
		System.Threading.Tasks.Task before = _letters;
		_letters = System.Threading.Tasks.Task.Run(() =>
		{
			before.Wait();
			foreach (FontFile face in made)
			{
				Letters(face);
			}
		});
	}

	/// <summary>Every field begun is made.</summary>
	public void FieldsMade() => _letters.Wait();

	private Font? File(string gameRelative)
	{
		if (_files.TryGetValue(gameRelative, out Font? known))
		{
			return known;
		}
		string path = _directories?.Resolve(gameRelative) ?? gameRelative;
		var file = new FontFile();
		Error error = System.IO.File.Exists(path) ? file.LoadDynamicFont(path) : Error.FileNotFound;
		if (error != Error.Ok)
		{
			if (_reported.Add("file:" + gameRelative))
			{
				CDiagnostics.Problem($"interface language: the typeface '{gameRelative}' could not be loaded ({error}); its text is drawn in the engine's own typeface");
			}
			return null;
		}
		file.AllowSystemFallback = false;
		_files[gameRelative] = file;
		return file;
	}
}
