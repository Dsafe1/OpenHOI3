using System;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Text;

/// <summary>
/// The line a theme may rule under a coloured run (<c>number.code_line_X</c>; <c>docs/mechanics/uilanguage.md</c>, section
/// 9.4): under a figure whose colour alone says what it means - with a digit in it, and neither plus nor minus.
/// </summary>
public static class CCodeLine
{
	public const string Token = "code_line_";

	public static bool ColourAlone(string words) =>
		words.AsSpan().IndexOfAnyInRange('0', '9') >= 0 && words.AsSpan().IndexOfAny('+', '-') < 0;

	/// <summary>How thick the line under a run of the letter's is, on the ground it stands on; 0 for none.</summary>
	public static double Under(CUiLook look, char letter, string words) =>
		!CTextColours.IsPlain(letter) && ColourAlone(words) && look.Has("number", Token + letter) ? look.Number(Token + letter) : 0;
}
