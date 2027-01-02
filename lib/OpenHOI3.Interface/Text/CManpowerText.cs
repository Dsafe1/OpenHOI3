using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Text;

/// <summary>
/// Manpower as every screen, tooltip and message writes it: the original's way, a bare figure in thousands of men, or -
/// where a mod's <c>hud.txt</c> has the top bar write it short and the theme does not keep the original's - as the top
/// bar does, in men (<c>docs/mechanics/topbar.md</c>, section 15). Ours.
/// </summary>
public static class CManpowerText
{
	/// <summary>
	/// Whether manpower is written short. How the client writes and nothing of a game's: the client sets it as its
	/// interface is loaded and as the theme changes (<c>CUiClient</c>); without a client it stays the original's.
	/// </summary>
	public static bool Short { get; set; }

	/// <summary>
	/// A figure of manpower: to so many places as the original writes this one, or short - 2.58M, 7.99K, and men under a
	/// thousand, which are the figure's own thousandths, so nothing above nought reads as nought.
	/// </summary>
	public static string Format(CFixedPoint manpower, int decimals) =>
		Short ? CTopBarText.ShortManpower(manpower) : CNumberText.Format(manpower, decimals);
}
