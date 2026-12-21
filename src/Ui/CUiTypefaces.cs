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
	public Font For(CUiFontToken token)
	{
		if (token.File.Length > 0)
		{
			return File(token.File) ?? Shipped;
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
