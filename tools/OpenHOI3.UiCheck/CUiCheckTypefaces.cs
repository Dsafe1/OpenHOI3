using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Textures;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.UiCheck;

/// <summary>
/// The typeface a font token is measured in (<c>docs/uicheck.md</c>, section 4), chosen as the client chooses what it draws:
/// <list type="bullet">
/// <item><c>file</c>: the mod's own file, in whichever layer has it.</item>
/// <item><c>gui</c>: a font the <c>.gfx</c> files declare - a <c>bitmapfont</c>'s file, or the name itself - as
/// <c>interface.md</c>, section 6, has it: a <c>.ttf</c> or <c>.otf</c> of its name beside its descriptor; else, where its
/// glyph texture's capital H stands 38 pixels or more, its own glyphs at the descriptor's advances; else the shipped
/// typeface that stands for the one its descriptor names, at its weight - Noto Sans SC for a Chinese descriptor - and
/// Liberation Sans for a typeface not downloaded. A <c>font = { }</c> entry is its <c>fontname</c>'s stand-in.</item>
/// <item>none: the engine's own typeface, Liberation Sans.</item>
/// </list>
/// Each made once. What could not be found is said once and measured in Liberation Sans.
/// </summary>
internal sealed class CUiCheckTypefaces
{
	private readonly CDirectorySettings? _directories;
	private readonly CUiCheckGfx? _gfx;
	private readonly string _fonts;
	private readonly Action<string> _problem;
	private readonly Dictionary<string, IUiCheckFace> _made = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, COpenTypeFace?> _files = new(StringComparer.OrdinalIgnoreCase);

	/// <param name="fonts">The folder of the shipped typefaces, the repository's <c>fonts/</c>.</param>
	public CUiCheckTypefaces(CDirectorySettings? directories, CUiCheckGfx? gfx, string fonts, Action<string> problem)
	{
		_directories = directories;
		_gfx = gfx;
		_fonts = fonts;
		_problem = problem;
	}

	/// <summary>The engine's own typeface.</summary>
	public IUiCheckFace Shipped => _made.TryGetValue("", out IUiCheckFace? shipped) ? shipped
		: _made[""] = FromFonts(CShippedStandIns.Default.Regular, "the engine's own");

	/// <summary>Every typeface chosen so far, by what it was chosen for: the report's list.</summary>
	public IReadOnlyDictionary<string, IUiCheckFace> Made => _made;

	/// <summary>The typeface of a token; with no token of its own, the <c>.gui</c> font an element declares, where it does.</summary>
	public IUiCheckFace For(CUiFontToken token, string guiFont = "")
	{
		if (token.File.Length > 0)
		{
			return File(token.File);
		}
		string gui = token.Gui.Length > 0 ? token.Gui : guiFont;
		return gui.Length > 0 ? Gui(gui) : Shipped;
	}

	private IUiCheckFace File(string gameRelative)
	{
		string key = "file:" + gameRelative;
		if (_made.TryGetValue(key, out IUiCheckFace? made))
		{
			return made;
		}
		string? path = _directories?.Resolve(gameRelative);
		COpenTypeFace? face = path is not null && System.IO.File.Exists(path) ? Read(path) : null;
		if (face is null && path is not null && !System.IO.File.Exists(path))
		{
			_problem($"the typeface {gameRelative} is in no layer; its words are measured in Liberation Sans");
		}
		return _made[key] = face is null ? Shipped : new COpenTypeCheckFace(face, gameRelative);
	}

	private IUiCheckFace Gui(string name)
	{
		string key = "gui:" + name;
		if (_made.TryGetValue(key, out IUiCheckFace? made))
		{
			return made;
		}
		if (_gfx?.TrueType.TryGetValue(name, out CTrueTypeFont? entry) == true)
		{
			return _made[key] = StandIn(entry.FontName, false, false, $"font {name}");
		}
		string fontName = _gfx?.FontFiles.TryGetValue(name, out string? file) == true && file.Length > 0 ? file : name;
		if (_directories is null)
		{
			return _made[key] = Shipped;
		}
		foreach (string extension in new[] { ".ttf", ".otf" })
		{
			string supplied = _directories.Resolve($"gfx/fonts/{fontName}{extension}");
			if (System.IO.File.Exists(supplied) && Read(supplied) is { } face)
			{
				return _made[key] = new COpenTypeCheckFace(face, $"{_directories.Relative(supplied)}, supplied for {name}");
			}
		}
		string descriptorPath = _directories.Resolve($"gfx/fonts/{fontName}.fnt");
		CFontDescriptor? descriptor = System.IO.File.Exists(descriptorPath) ? CFontDescriptor.Load(descriptorPath, _problem) : null;
		if (descriptor is null)
		{
			_problem($"the font {name} has no descriptor gfx/fonts/{fontName}.fnt in any layer; its words are measured in Liberation Sans");
			return _made[key] = Shipped;
		}
		if (descriptor is { IsWide: false, LineHeight: > 0 } && Page(fontName) is { } page && CDistanceFieldAtlas.Suits(descriptor, page))
		{
			return _made[key] = new CDescriptorCheckFace(descriptor, $"{fontName}'s own glyphs");
		}
		if (descriptor.IsWide)
		{
			return _made[key] = FromFonts(CShippedStandIns.Chinese.Regular, $"for {name}, a Chinese font");
		}
		return _made[key] = StandIn(descriptor.Face, descriptor.Bold, descriptor.Italic, $"font {name}");
	}

	private IUiCheckFace StandIn(string face, bool bold, bool italic, string forWhat)
	{
		CShippedStandIns.For(face, bold, italic, out string file, out bool fetched);
		if (fetched && !System.IO.File.Exists(Path.Combine(_fonts, file)))
		{
			CShippedStandIns.For("", bold, italic, out file, out _);
		}
		return FromFonts(file, $"standing for '{face}' in {forWhat}");
	}

	private IUiCheckFace FromFonts(string file, string why)
	{
		string path = Path.Combine(_fonts, file);
		COpenTypeFace? face = System.IO.File.Exists(path) ? Read(path) : null;
		if (face is null)
		{
			throw new FileNotFoundException($"the shipped typeface {path} is not there: fonts= names the repository's fonts folder", path);
		}
		return new COpenTypeCheckFace(face, $"fonts/{file}, {why}");
	}

	private COpenTypeFace? Read(string path)
	{
		if (!_files.TryGetValue(path, out COpenTypeFace? face))
		{
			face = COpenTypeReader.Load(path, _problem);
			_files[path] = face;
		}
		return face;
	}

	/// <summary>A font's glyph texture's coverage, its alpha, by which its capital H is measured; null where none decodes.</summary>
	private CGlyphPage? Page(string fontName)
	{
		string? path = _directories!.ResolveTexture($"gfx/fonts/{fontName}.tga");
		if (path is null)
		{
			return null;
		}
		try
		{
			byte[] bytes = System.IO.File.ReadAllBytes(path);
			CDecodedImage image = CTextureSniffer.Sniff(bytes) switch
			{
				ETextureFormat.Tga => CTgaDecoder.Decode(bytes),
				ETextureFormat.Dds when CDdsHeader.Parse(bytes) is { } header => CDdsDecoder.Decode(bytes, header),
				_ => throw new InvalidDataException("neither a TGA nor a DDS"),
			};
			var alpha = new byte[image.Width * image.Height];
			for (int i = 0; i < alpha.Length; i++)
			{
				alpha[i] = image.Rgba[4 * i + 3];
			}
			return new CGlyphPage(image.Width, image.Height, alpha);
		}
		catch (Exception exception) when (exception is InvalidDataException or IOException or IndexOutOfRangeException)
		{
			_problem($"{path}: the glyph texture could not be read ({exception.Message}); the font is measured as a stand-in");
			return null;
		}
	}
}
