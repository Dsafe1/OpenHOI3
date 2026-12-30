using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// An enhanced game's two windows for the names of a design's divisions, both declared by the mod
/// (<c>docs/mechanics/builders.md</c>, section 14): the box in the division designer with the next division's name, and
/// the window its button opens, where the player writes his own. The elements' names, and what they say.
/// </summary>
public static class CDivisionNaming
{
	/// <summary>The box put into the designer where it is declared.</summary>
	public const string WindowName = "openhoi_division_names";

	/// <summary>The next division's name, in either window.</summary>
	public const string NextElement = "names_next";

	/// <summary>The box's button that opens the other window.</summary>
	public const string EditName = "names_edit";

	/// <summary>The window the player's own names are written in.</summary>
	public const string EditorName = "openhoi_division_names_edit";

	/// <summary>The edit box of the names' text.</summary>
	public const string TextName = "names_text";

	/// <summary>The edit box of the number the names go on with.</summary>
	public const string FirstName = "names_first";

	/// <summary>The button that puts 1 in that box.</summary>
	public const string ResetName = "names_reset";

	public const string AcceptName = "names_accept";
	public const string CancelName = "names_cancel";

	public const string EditTipKey = "OPENHOI_DIVISION_NAMES_EDIT_TIP";
	public const string FirstTipKey = "OPENHOI_DIVISION_NAMES_FIRST_TIP";
	public const string NextKey = "OPENHOI_DIVISION_NAMES_NEXT";

	/// <summary>The most digits the number's box takes.</summary>
	public static readonly int MostDigits = CDivisionNames.MostNumber.ToString(CultureInfo.InvariantCulture).Length;

	/// <summary>
	/// What the next division of a design would be called if it were ordered now, nothing taken - by the player's text, or
	/// with none by the country's own names; nothing for an empty design.
	/// </summary>
	/// <param name="first">The number to go on with, or <see cref="CSetDivisionNamesCommand.CountAsItIs"/> for the text's count.</param>
	public static (int Number, string Name) Next(CGameState state, CCountry country, string scheme, IReadOnlyList<CSubUnitType> design,
		int first = CSetDivisionNamesCommand.CountAsItIs)
	{
		if (design.Count == 0)
		{
			return (0, "");
		}
		if (scheme.Length > 0)
		{
			return CDivisionNames.Next(state, country, scheme, design[0], first);
		}
		// A division of one brigade has the brigade's name (section 8).
		return (0, design.Count == 1
			? CUnitNames.ForSubUnit(state, country, design[0])
			: CUnitNames.NextForDivision(state, country, design[0]));
	}

	/// <summary>The line of the window that shows the name as it would come out.</summary>
	public static string NextLine(Func<string, string> localise, string name) => CTextTemplate.Fill(localise(NextKey), ("NAME", name));

	/// <summary>The number typed, or <see cref="CSetDivisionNamesCommand.CountAsItIs"/> for an empty box or a nought.</summary>
	public static int First(string typed)
	{
		return int.TryParse(typed, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
			? Math.Min(number, CDivisionNames.MostNumber)
			: CSetDivisionNamesCommand.CountAsItIs;
	}
}
