using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content.Rules;

namespace OpenHOI3.Content.Charsets;

/// <summary>
/// A mod's own Lua file as the engine runs it (<c>docs/mechanics/interface.md</c>, section 6, <i>Text of another
/// character set</i>): the files of <c>script/openhoi/</c>, a mod window's pages and the Wiki's articles. The game holds
/// every text a character a byte, in its character set - Windows-1252, or GBK in a game whose interface files declare
/// <c>GB2312</c> - and what a script writes is a text of the game's like any other. **A mod's own Lua is written in
/// UTF-8**, as every editor saves it (the user's decision, 2026-12-07; the folder is this engine's alone): each of its
/// files is made the game's character set as it is read, before Lua compiles it, so that a literal is the bytes a table's
/// text would be - joined with a name of the game's, or set beside one, as one text. A mod whose own
/// <c>common/openhoi_enhanced.txt</c> says <c>lua_encoding = "game"</c> (<see cref="CRulesReader.LuaIsUtf8"/>) writes it
/// in the game's character set instead, and its files are run as their bytes; so is a file of nothing but ASCII, the same
/// either way.
///
/// A UTF-8 byte-order mark is dropped. The colour escape's section sign and the counter's pound sign are the single bytes
/// the game's escapes are (0xA7, 0xA3) in either set, as a translation writes them in its tables: GBK's own section sign
/// is drawn and never taken for an escape. A character the game's set has no bytes for - an emoji; Chinese in a Western
/// game - is a question mark, said with its file and line. A file that is not UTF-8 - one written in the game's set by a
/// mod that did not say so - is run as its bytes, and said. Each mod's files by its own file: a submod's saying
/// <c>game</c> makes nothing of its parent's.
/// </summary>
public sealed class CModLuaSource
{
	private readonly CDirectorySettings _directories;
	private readonly Action<string> _report;
	private readonly Dictionary<string, bool> _utf8 = new(StringComparer.OrdinalIgnoreCase);
	private ECharset? _charset;

	private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	/// <param name="report">Where a character that could not be kept, or a declared file that is not UTF-8, is said.</param>
	public CModLuaSource(CDirectorySettings directories, Action<string>? report = null)
	{
		_directories = directories;
		_report = report ?? CDiagnostics.Warn;
	}

	/// <summary>The game's character set, told once, from the interface files, when a declared file first asks it.</summary>
	public ECharset Charset
	{
		get => _charset ??= CCharset.Of(_directories);
		init => _charset = value;
	}

	/// <summary>A file's bytes as Lua is to run them. <see cref="IOException"/> as reading the file throws it.</summary>
	public byte[] Read(string file)
	{
		byte[] bytes = File.ReadAllBytes(file);
		// Nothing but ASCII is the same in every set: nothing to make, and no need to ask what the game's set is.
		if (Array.TrueForAll(bytes, b => b < 0x80))
		{
			return bytes;
		}
		return LayerOf(file) is not { } layer || DeclaresUtf8(layer) ? FromUtf8(bytes, file) : bytes;
	}

	private bool DeclaresUtf8(string layer)
	{
		if (!_utf8.TryGetValue(layer, out bool utf8))
		{
			_utf8[layer] = utf8 = CRulesReader.LuaIsUtf8(layer, _report);
		}
		return utf8;
	}

	/// <summary>The layer a file is in: the deepest of the layers' folders that holds it, a mod's within the install's.</summary>
	private string? LayerOf(string file)
	{
		string full = Path.GetFullPath(file);
		return _directories.LayerFolders("").Select(folder => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)))
			.Where(folder => full.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
			.OrderByDescending(folder => folder.Length).FirstOrDefault();
	}

	/// <summary>A file's UTF-8 made the game's character set; the file as it is where it is not UTF-8.</summary>
	public byte[] FromUtf8(byte[] bytes, string file)
	{
		int start = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
		string text;
		try
		{
			text = StrictUtf8.GetString(bytes, start, bytes.Length - start);
		}
		catch (DecoderFallbackException)
		{
			_report($"{file}: is not UTF-8, which a mod's own Lua is unless its {CRulesReader.FileName} says "
				+ $"{CRulesReader.LuaEncodingKey} = \"{CRulesReader.GameCharset}\": it is run as its bytes");
			return bytes;
		}
		Encoding target = Target(Charset);
		var made = new List<byte>(text.Length);
		var lost = new List<int>();
		int line = 1;
		for (int at = 0; at < text.Length; at++)
		{
			char c = text[at];
			if (c == '\n')
			{
				line++;
			}
			if (c < 0x80)
			{
				made.Add((byte)c);
				continue;
			}
			// The game's escapes, a byte each in either set.
			if (c is '§' or '£')
			{
				made.Add((byte)c);
				continue;
			}
			int length = char.IsHighSurrogate(c) && at + 1 < text.Length && char.IsLowSurrogate(text[at + 1]) ? 2 : 1;
			try
			{
				made.AddRange(target.GetBytes(text.ToCharArray(at, length)));
			}
			catch (EncoderFallbackException)
			{
				made.Add((byte)'?');
				if (lost.Count == 0 || lost[^1] != line)
				{
					lost.Add(line);
				}
			}
			at += length - 1;
		}
		if (lost.Count > 0)
		{
			string set = Charset == ECharset.ChineseSimplified ? "GBK" : "Windows-1252";
			_report(CDiagnostics.Located(file, lost[0], $"a character {set} has no bytes for is a question mark in the game"
				+ (lost.Count > 1 ? $", here and on line{(lost.Count > 2 ? "s" : "")} {string.Join(", ", lost.Skip(1))}" : "")));
		}
		return made.ToArray();
	}

	/// <summary>The game's character set as an encoding that refuses what it cannot write.</summary>
	private static Encoding Target(ECharset charset)
	{
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		return Encoding.GetEncoding(charset == ECharset.ChineseSimplified ? 936 : 1252,
			EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
	}
}
