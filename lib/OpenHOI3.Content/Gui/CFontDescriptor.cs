using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace OpenHOI3.Content.Gui;

/// <summary>
/// What one of the original's font descriptors says, <c>gfx/fonts/&lt;name&gt;.fnt</c>:
/// the typeface its glyphs were drawn from, how big they came out and where each lies in
/// the glyph texture beside it. A small font's typeface is drawn afresh at whatever size the
/// screen needs, and this is the measure of the size the text was meant to be; a large
/// font's glyphs are cut out of its texture by it. See
/// <c>docs/mechanics/interface.md</c>, section 6.
/// </summary>
public sealed class CFontDescriptor
{
	/// <summary>The characters a font's size is taken from: what the interface mostly writes.</summary>
	public const string Reference = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

	private readonly Dictionary<int, int> _advances = new();
	private readonly Dictionary<int, int> _widths = new();
	private readonly Dictionary<int, CFontGlyph> _glyphs = new();

	/// <summary>
	/// A character's glyph - its box, offsets and advance - or nothing for one the font does not have. A wide character
	/// has a square of its own where the font is given one (<see cref="WideStandIn"/>). The glyph is looked for by the
	/// number the font gives the character (<see cref="Number"/>).
	/// </summary>
	public CFontGlyph? Glyph(char character)
	{
		if (IsStandIn(character))
		{
			int side = WideSide;
			// A Chinese character's body: from 0.88 of its square above the line its neighbours stand on to 0.12 below.
			return new CFontGlyph(side, side, 0, Base - (int)MathF.Round(side * 0.88f), side);
		}
		return _glyphs.TryGetValue(Number(character), out CFontGlyph glyph) ? glyph : null;
	}

	/// <summary>
	/// The number this font gives a character of a text as it is drawn. A byte below 0x80 is its own in any font. In a
	/// Chinese font any other is its two bytes of GBK, a held byte of Windows-1252 first the character it stands for. In
	/// any other font it is the byte Windows-1252 writes it in - a curly quote or a dash a Chinese game's text read as its
	/// characters is its byte again - or its own number where it has none.
	/// </summary>
	private int Number(char character)
	{
		char drawn = Charsets.CGbkText.Unmarked(character);
		if (drawn < '\u0080')
		{
			return drawn;
		}
		if (IsWide)
		{
			return GbkNumber(drawn);
		}
		int written = Charsets.CHeldByte.Byte(drawn);
		return written >= 0 ? written : drawn;
	}

	/// <summary>A character's number in a Chinese font: its two bytes of GBK; nought for one GBK has no pair for.</summary>
	private static int GbkNumber(char character)
	{
		return Charsets.CGbkText.Code(Charsets.CHeldByte.Unicode(character));
	}

	/// <summary>
	/// The side of the square a wide character - Chinese - is given in a font that has no glyph for it, or nought, where
	/// it has none and takes no room: set for the map's name fonts in a Chinese game, whose names are laid out glyph by
	/// glyph from this descriptor and drawn in the Chinese typeface (<c>docs/mechanics/mapnames.md</c>). *Ours.*
	/// </summary>
	public int WideStandIn { get; set; }

	/// <summary>The side of a wide character's square here: a Chinese font's own advance, else the stand-in's.</summary>
	public int WideSide => IsWide ? WideAdvance : WideStandIn;

	/// <summary>
	/// Whether a character is drawn as a wide one's square and not from this font's glyphs. Never a character of a held
	/// text's own range, nor a sign the font has a glyph for - <c>·</c>, a dash, a curly quote, by its number
	/// (<see cref="Number"/>). In a Chinese font every ideograph, kana and full-width form, whose own glyphs are numbered
	/// by their bytes and not by the character, and any other character it has no glyph for; in a font given a stand-in,
	/// any character it has no glyph for - a Greek or Cyrillic letter, a circled figure.
	/// </summary>
	public bool IsStandIn(char character)
	{
		char drawn = Charsets.CGbkText.Unmarked(character);
		if (drawn <= 'ÿ' || !(IsWide || WideStandIn > 0))
		{
			return false;
		}
		if (IsWide && drawn >= '⺀')
		{
			return true;
		}
		return !_glyphs.ContainsKey(Number(drawn));
	}

	/// <summary>Every glyph the descriptor gives, by the character's number in the file, in the file's order.</summary>
	public IEnumerable<KeyValuePair<int, CFontGlyph>> Glyphs => _glyphs;

	/// <summary>The typeface's name, as the tool that made the glyphs was given it: <c>Arial</c>.</summary>
	public string Face { get; private set; } = "";

	/// <summary>The character set its <c>info</c> line names: Western unless it says <c>GB2312</c>.</summary>
	public Charsets.ECharset Charset { get; private set; }

	/// <summary>
	/// How far the pen moves for most of the characters it numbers above 255, or nought where it has none: a Chinese
	/// font's characters, numbered by their two bytes, nearly all one width - what the typeface that stands for it is
	/// sized by (<c>docs/mechanics/interface.md</c>, section 6).
	/// </summary>
	public int WideAdvance
	{
		get
		{
			if (_wideAdvance < 0)
			{
				var counts = new Dictionary<int, int>();
				foreach ((int id, int advance) in _advances)
				{
					if (id > 255 && advance > 0)
					{
						counts[advance] = counts.GetValueOrDefault(advance) + 1;
					}
				}
				int most = 0, widest = 0;
				foreach ((int advance, int count) in counts)
				{
					if (count > most || (count == most && advance > widest))
					{
						most = count;
						widest = advance;
					}
				}
				// Set once it is known: the map's names are laid out on a thread beside what draws them.
				_wideAdvance = widest;
			}
			return _wideAdvance;
		}
	}

	private int _wideAdvance = -1;

	/// <summary>Whether it is a Chinese font's: it says so, and has such characters.</summary>
	public bool IsWide => Charset != Charsets.ECharset.Western && WideAdvance > 0;

	public bool Bold { get; private set; }

	public bool Italic { get; private set; }

	/// <summary>From the top of one line of text to the top of the next, in the file's pixels.</summary>
	public int LineHeight { get; private set; }

	/// <summary>From the top of a line down to the line its letters stand on.</summary>
	public int Base { get; private set; }

	/// <summary>How many characters it gives a width for.</summary>
	public int Count => _advances.Count;

	public static CFontDescriptor? Load(string absolutePath, Action<string>? warn = null)
	{
		try
		{
			return Parse(Encoding.Latin1.GetString(File.ReadAllBytes(absolutePath)));
		}
		catch (IOException e)
		{
			(warn ?? CDiagnostics.Problem)($"Could not read '{absolutePath}': {e.Message}");
			return null;
		}
	}

	public static CFontDescriptor Parse(string text)
	{
		var descriptor = new CFontDescriptor();
		foreach (string raw in text.Split('\n'))
		{
			string line = raw.Trim();
			if (line.StartsWith("info ", StringComparison.Ordinal))
			{
				descriptor.Face = Value(line, "face");
				// A descriptor that says its characters are Chinese names its typeface in them: SimSun's own name.
				descriptor.Charset = Charsets.CCharset.Named(Value(line, "charset"));
				if (descriptor.Charset == Charsets.ECharset.ChineseSimplified)
				{
					descriptor.Face = Charsets.CGbkText.Decode(descriptor.Face);
				}
				descriptor.Bold = Number(line, "bold") != 0;
				descriptor.Italic = Number(line, "italic") != 0;
			}
			else if (line.StartsWith("common ", StringComparison.Ordinal))
			{
				descriptor.LineHeight = Number(line, "lineHeight");
				descriptor.Base = Number(line, "base");
			}
			else if (line.StartsWith("char ", StringComparison.Ordinal))
			{
				// The original takes these numbers by their place in the line and never
				// reads the names: the id first, and how far the pen moves eighth.
				List<int> numbers = Numbers(line);
				if (numbers.Count >= 8)
				{
					descriptor._advances[numbers[0]] = numbers[7];
					descriptor._widths[numbers[0]] = numbers[3];
					descriptor._glyphs[numbers[0]] = new CFontGlyph(numbers[3], numbers[4], numbers[5], numbers[6], numbers[7],
						numbers[1], numbers[2]);
				}
			}
			else if (line.StartsWith("kerning ", StringComparison.Ordinal))
			{
				// first, second and amount, taken by their place as the characters' numbers are.
				List<int> numbers = Numbers(line);
				if (numbers.Count >= 3)
				{
					descriptor._kerning[(numbers[0], numbers[1])] = numbers[2];
				}
			}
		}
		return descriptor;
	}

	private readonly Dictionary<(int, int), int> _kerning = new();

	/// <summary>
	/// How much more the pen moves between two characters than the first's advance says: the descriptor's kerning pair, or
	/// nought. The map's province names are laid out with it (<c>reversing/findings/FINDINGS-farmap.md</c>, B.7.3).
	/// </summary>
	public int Kerning(char first, char second)
	{
		return _kerning.TryGetValue((first, second), out int amount) ? amount : 0;
	}

	/// <summary>How far the pen moves for a character, by its number (<see cref="Number"/>), or nothing for one the font does not have.</summary>
	public int Advance(char character)
	{
		return IsStandIn(character) ? WideSide : _advances.GetValueOrDefault(Number(character));
	}

	/// <summary>
	/// How far the original's pen moves for a character of a Chinese font, or nought for one the font does not have: a
	/// character below 0x80 by its own number, any other by its two bytes of GBK, which is how such a font numbers its
	/// glyphs. A translation's lines are broken by hand to these widths - its figures and Latin letters narrower than
	/// any typeface standing for the font draws them (<c>docs/mechanics/interface.md</c>, section 6).
	/// </summary>
	public int WrittenAdvance(char character)
	{
		if (character < '\u0080')
		{
			return _advances.GetValueOrDefault(character);
		}
		if (!_written.TryGetValue(character, out int advance))
		{
			int code = GbkNumber(character);
			advance = code == 0 ? 0 : _advances.GetValueOrDefault(code);
			_written[character] = advance;
		}
		return advance;
	}

	private readonly Dictionary<char, int> _written = new();

	/// <summary>
	/// How wide the original's glyph of a character is drawn, or nothing for one the font does not have: what a letter of
	/// a font of fixed width is narrowed to, so that it keeps to its cell (<c>docs/mechanics/interface.md</c>, section 6).
	/// </summary>
	public int GlyphWidth(char character)
	{
		return _widths.GetValueOrDefault(character);
	}

	/// <summary>
	/// The advance every character of the font shares, or nought where they differ: a font of fixed width, such as the
	/// date widget's <c>timefont</c>, whose characters each stand in a cell of the picture behind them
	/// (<c>docs/mechanics/interface.md</c>, section 6).
	/// </summary>
	public int FixedAdvance
	{
		get
		{
			int shared = 0;
			foreach (int advance in _advances.Values)
			{
				if (shared == 0)
				{
					shared = advance;
				}
				else if (advance != shared)
				{
					return 0;
				}
			}
			return shared;
		}
	}

	/// <summary>
	/// How wide a text comes out in the original's glyphs, in the file's pixels: the sum
	/// of how far the pen moves. The adjustments between particular pairs of letters are
	/// left out.
	/// </summary>
	public int Width(string text)
	{
		int width = 0;
		foreach (char character in text)
		{
			width += Advance(character);
		}
		return width;
	}

	/// <summary>The characters of <see cref="Reference"/> the font has, which is what to measure it by.</summary>
	public string Measurable()
	{
		var present = new StringBuilder();
		foreach (char character in Reference)
		{
			if (_advances.ContainsKey(character))
			{
				present.Append(character);
			}
		}
		return present.ToString();
	}

	/// <summary>The value after <c>key=</c> on a line, without its quotes; empty when the key is not there.</summary>
	private static string Value(string line, string key)
	{
		int at = line.IndexOf(" " + key + "=", StringComparison.Ordinal);
		if (at < 0)
		{
			return "";
		}
		int start = at + key.Length + 2;
		if (start < line.Length && line[start] == '"')
		{
			int close = line.IndexOf('"', start + 1);
			return close < 0 ? line[(start + 1)..] : line[(start + 1)..close];
		}
		int end = line.IndexOf(' ', start);
		return end < 0 ? line[start..] : line[start..end];
	}

	private static int Number(string line, string key)
	{
		return int.TryParse(Value(line, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
			? number : 0;
	}

	/// <summary>Every whole number that follows an equals sign on a line, in order.</summary>
	private static List<int> Numbers(string line)
	{
		var numbers = new List<int>();
		int index = 0;
		while ((index = line.IndexOf('=', index)) >= 0)
		{
			int start = ++index;
			while (index < line.Length && (char.IsDigit(line[index]) || (index == start && line[index] == '-')))
			{
				index++;
			}
			if (index > start && int.TryParse(line.AsSpan(start, index - start), NumberStyles.Integer,
				CultureInfo.InvariantCulture, out int number))
			{
				numbers.Add(number);
			}
		}
		return numbers;
	}
}
