using System.Globalization;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The Game tab's row for the port a game is hosted on and an address with none is joined at - the settings'
/// <c>openhoi3_port</c>, a key of ours (<c>docs/multiplayer.md</c>, section 13). A mod's interface files declare it in
/// the window <see cref="CEnhancedOptionRows.WindowName"/>, beside the enhanced rows, and it is shown in any game, a
/// faithful one too, as the port is a setting of every game. The value is an edit box that takes digits alone, five
/// at most. Element names are the contract here as everywhere. <c>docs/mechanics/gameoptions.md</c>, section 3.
/// </summary>
public static class CPortRow
{
	/// <summary>The row's heading, whose text is the file's own.</summary>
	public const string LabelName = "openhoi_port_label";

	/// <summary>The port, an <c>editBoxType</c>: filled at each opening, read at Apply.</summary>
	public const string ValueName = "openhoi_port_value";

	/// <summary>The most digits a port has.</summary>
	public const int MostDigits = 5;

	/// <summary>The lowest port and the highest, as the settings read them.</summary>
	public const int Lowest = 1;

	public const int Highest = 65535;

	/// <summary>Whether a character may be typed into the box: a digit.</summary>
	public static bool Accepts(char character) => character is >= '0' and <= '9';

	/// <summary>The port as the box shows it.</summary>
	public static string Text(int port) => port.ToString(CultureInfo.InvariantCulture);

	/// <summary>
	/// What Apply stores of the box's text: the port it says, where that is a whole number from <see cref="Lowest"/> to
	/// <see cref="Highest"/>; anything else - an empty box, nought, a figure too large - keeps the port as it was.
	/// </summary>
	public static int Parse(string text, int kept)
	{
		return int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int port)
			&& port is >= Lowest and <= Highest ? port : kept;
	}
}
