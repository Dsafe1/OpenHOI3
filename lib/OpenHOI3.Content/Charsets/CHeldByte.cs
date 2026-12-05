using System;
using System.Collections.Generic;
using System.Text;

namespace OpenHOI3.Content.Charsets;

/// <summary>
/// Between a character of a text held a character a byte and the Windows-1252 character it stands for, both ways: what
/// a font descriptor that numbers its glyphs by byte is asked by, once a Chinese game's text is read as its characters
/// and a curly quote or a dash in it is no longer its byte (<c>docs/mechanics/interface.md</c>, section 6, <i>Text of
/// another character set</i>). Only 0x80 to 0x9F differ: every other byte is the character of its own number.
/// </summary>
public static class CHeldByte
{
	/// <summary>The character each of 0x80 to 0x9F stands for; the byte itself for the five Windows-1252 leaves without one.</summary>
	private static readonly char[] Specials = new char[32];

	/// <summary>The byte of each character <see cref="Specials"/> gives.</summary>
	private static readonly Dictionary<char, byte> Bytes = new();

	static CHeldByte()
	{
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		Encoding windows1252 = Encoding.GetEncoding(1252, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
		for (int index = 0; index < Specials.Length; index++)
		{
			byte held = (byte)(0x80 + index);
			char unicode;
			try
			{
				unicode = windows1252.GetString(new[] { held })[0];
			}
			catch (DecoderFallbackException)
			{
				unicode = (char)held;
			}
			Specials[index] = unicode;
			if (unicode > 'ÿ')
			{
				Bytes[unicode] = held;
			}
		}
	}

	/// <summary>
	/// The character a held byte stands for: each of 0x80 to 0x9F the one Windows-1252 gives it - a curly quote, a dash -
	/// and every other as it is.
	/// </summary>
	public static char Unicode(char held)
	{
		return held is >= '\u0080' and <= '\u009F' ? Specials[held - 0x80] : held;
	}

	/// <summary>
	/// The byte Windows-1252 writes a character in - a character of a held text its own number - or -1 for one it has no
	/// byte for.
	/// </summary>
	public static int Byte(char character)
	{
		if (character <= 'ÿ')
		{
			return character;
		}
		return Bytes.TryGetValue(character, out byte held) ? held : -1;
	}
}
