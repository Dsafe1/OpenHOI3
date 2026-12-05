using System;
using System.Text;

namespace OpenHOI3.Content.Charsets;

/// <summary>
/// A text of a Chinese game as it is drawn (<c>docs/mechanics/interface.md</c>, section 6, <i>Text of another
/// character set</i>). A game holds every text a character a byte, as everything read from an install is and as the
/// original holds it - its tables', its units' names, its saves' - and nothing but the drawing reads it otherwise:
/// here two bytes that are a GBK pair become the one Chinese character to draw, and the rest stay as they are.
///
/// The text is walked from its start, as a patched original would have to walk it:
/// <list type="bullet">
/// <item>a byte below 0x80 is itself;</item>
/// <item>the game's own escapes come first - the colour's section sign (0xA7) and the counter's pound sign (0xA3)
/// before a byte below 0x80 are those signs, which is how a translation writes <c>§Y</c> in the middle of Chinese;</item>
/// <item>a lead byte and a trail byte that GBK gives a character are that character; so are the four bytes GB18030
/// writes a Western letter in, which a translator's editor leaves here and there;</item>
/// <item>any other byte is left, a character of Windows-1252 as before.</item>
/// </list>
/// **A text with no pair of two high bytes is left whole**: a Western name nobody translated - <c>Küstenflieger</c>,
/// <c>Armée</c> - whose accented letter and the letter after it would otherwise read as a Chinese character.
///
/// **GBK's own section sign is not the escape's.** The pair A1 EC is a section sign, which the original's escapes,
/// looked for among bytes, never see; read as <c>§</c> it would colour what follows here, where escapes are looked for
/// among characters. So it is read as <see cref="DrawnSection"/>, which nothing takes for an escape and the drawing
/// shows as the sign - and the pound sign GB18030 writes in four bytes as <see cref="DrawnPound"/>, for the counter's.
/// </summary>
public static class CGbkText
{
	private const char Section = '§';
	private const char Pound = '£';

	/// <summary>A section sign that GBK's bytes wrote and the game did not: drawn as <c>§</c>, never a colour escape.</summary>
	public const char DrawnSection = '';

	/// <summary>A pound sign that GB18030's bytes wrote and the game did not: drawn as <c>£</c>, never a counter.</summary>
	public const char DrawnPound = '';

	/// <summary>
	/// The sign a character is drawn as: <see cref="DrawnSection"/> and <see cref="DrawnPound"/> the signs they stand
	/// for, any other itself. Neither can be read from bytes otherwise, the private use they sit in being refused.
	/// </summary>
	public static char Unmarked(char character)
	{
		return character switch
		{
			DrawnSection => Section,
			DrawnPound => Pound,
			_ => character,
		};
	}

	private static readonly Encoding Gb18030 = Make();

	private static Encoding Make()
	{
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		return Encoding.GetEncoding(54936, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
	}

	/// <summary>
	/// The text with its Chinese characters, or the text itself where it holds none for certain. A character above 0xFF
	/// already in it - a text made its characters once already, or a sign of the engine's own - is passed over.
	/// </summary>
	public static string Decode(string text)
	{
		int first = 0;
		while (first < text.Length && text[first] < 0x80)
		{
			first++;
		}
		if (first == text.Length)
		{
			return text;
		}
		var decoded = new StringBuilder(text.Length);
		decoded.Append(text, 0, first);
		bool certain = false;
		Span<byte> bytes = stackalloc byte[4];
		Span<char> characters = stackalloc char[2];
		for (int at = first; at < text.Length; at++)
		{
			char c = text[at];
			if (c < 0x80 || c > 0xFF)
			{
				decoded.Append(c);
				continue;
			}
			char next = at + 1 < text.Length ? text[at + 1] : '\0';
			if ((c == Section || c == Pound) && next < 0x80)
			{
				decoded.Append(c);
				continue;
			}
			if (c >= 0x81 && c <= 0xFE)
			{
				// Four bytes: a lead, a digit, a lead, a digit.
				if (next >= '0' && next <= '9' && at + 3 < text.Length && text[at + 2] >= 0x81 && text[at + 2] <= 0xFE
					&& text[at + 3] >= '0' && text[at + 3] <= '9')
				{
					for (int i = 0; i < 4; i++)
					{
						bytes[i] = (byte)text[at + i];
					}
					if (TryDecode(bytes, characters, out int made))
					{
						AppendDrawn(decoded, characters[..made]);
						certain = true;
						at += 3;
						continue;
					}
				}
				if (next >= 0x40 && next <= 0xFE && next != 0x7F)
				{
					bytes[0] = (byte)c;
					bytes[1] = (byte)next;
					if (TryDecode(bytes[..2], characters, out int made))
					{
						AppendDrawn(decoded, characters[..made]);
						certain |= next >= 0x80;
						at++;
						continue;
					}
				}
			}
			decoded.Append(c);
		}
		return certain ? decoded.ToString() : text;
	}

	/// <summary>What some bytes were read as, an escape's sign among them as the sign that is never an escape.</summary>
	private static void AppendDrawn(StringBuilder decoded, ReadOnlySpan<char> characters)
	{
		if (characters.Length == 1 && characters[0] is Section or Pound)
		{
			decoded.Append(characters[0] == Section ? DrawnSection : DrawnPound);
			return;
		}
		decoded.Append(characters);
	}

	/// <summary>
	/// A character's two bytes of GBK as one number, the first byte the higher - what a Chinese font's descriptor numbers
	/// its glyph by - or nought for one GBK writes in one byte or not at all. A sign read from GBK's bytes
	/// (<see cref="Unmarked"/>) is the sign's.
	/// </summary>
	public static int Code(char character)
	{
		character = Unmarked(character);
		if (character < 0x80 || char.IsSurrogate(character))
		{
			return 0;
		}
		Span<byte> bytes = stackalloc byte[4];
		Span<char> one = stackalloc char[1];
		one[0] = character;
		try
		{
			return Gb18030.GetBytes(one, bytes) == 2 ? (bytes[0] << 8) | bytes[1] : 0;
		}
		catch (ArgumentException)
		{
			return 0;
		}
	}

	/// <summary>
	/// The character some bytes are in GB18030, where they are one the set gives a meaning: not a place it leaves for
	/// private use, which GBK has none for and a font no glyph.
	/// </summary>
	private static bool TryDecode(ReadOnlySpan<byte> bytes, Span<char> characters, out int made)
	{
		try
		{
			made = Gb18030.GetChars(bytes, characters);
		}
		catch (ArgumentException)
		{
			made = 0;
			return false;
		}
		return made > 0 && !(made == 1 && characters[0] >= '\uE000' && characters[0] <= '\uF8FF');
	}
}
