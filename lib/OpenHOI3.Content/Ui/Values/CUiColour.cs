using System;
using System.Globalization;

namespace OpenHOI3.Content.Ui.Values;

/// <summary>
/// A colour as a file writes it (<c>docs/mechanics/uilanguage.md</c>, section 7): four components, whole numbers 0 to 255,
/// the fourth the alpha - 255 where it is not written. Kept as written, its red, green and blue not multiplied by its alpha;
/// mixing and composing are <c>Interface/Ui</c>'s.
/// </summary>
public readonly record struct CUiColour(byte R, byte G, byte B, byte A)
{
	/// <summary>The stand-in a hole is drawn in, so that it is seen (section 8.2).</summary>
	public static readonly CUiColour Magenta = new(255, 0, 255, 255);

	/// <summary><c>#RRGGBB</c> (opaque) or <c>#RRGGBBAA</c>, in either case; false for anything else.</summary>
	public static bool TryParseHex(string text, out CUiColour colour)
	{
		colour = default;
		if (text.Length is not (7 or 9) || text[0] != '#')
		{
			return false;
		}
		if (!uint.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value))
		{
			return false;
		}
		if (text.Length == 7)
		{
			value = (value << 8) | 0xFF;
		}
		colour = new CUiColour((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
		return true;
	}

	/// <summary>The alpha as a share, nought to one.</summary>
	public double Alpha => A / 255.0;

	public override string ToString() => $"#{R:X2}{G:X2}{B:X2}{A:X2}";
}
