namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// An army's men lettered onto its land in one frame (<c>docs/mechanics/video.md</c>, section 4, <i>Lettered</i>): the
/// figure, the middle of the line in the view's texels from its north-western corner, its angle in degrees turned
/// counter-clockwise from level (within <see cref="CWikiVideoLetterFitter.MostAngle"/>), its capitals' height in texels,
/// the colour of the land it is printed on and how far it has faded in, 0 to 1. A straight line: a line laid along a curve
/// would carry its spine in the stead of the middle and the angle, the drawer placing each letter along it.
/// </summary>
public sealed record CWikiVideoLettering(string Text, double X, double Y, double Angle, double Height, (byte R, byte G, byte B) Colour, double Alpha)
{
	/// <summary>How dark the letters are inked: the land's colour times this.</summary>
	public const double InkShade = 0.55;

	/// <summary>The ink the letters are printed in: a darker shade of the land's own colour.</summary>
	public (byte R, byte G, byte B) Ink => ((byte)(Colour.R * InkShade), (byte)(Colour.G * InkShade), (byte)(Colour.B * InkShade));

	/// <summary>
	/// The space added between letters, a share of the font's size: none at <see cref="CWikiVideoLetters.LeastPixels"/>,
	/// growing to <see cref="MostTracking"/> by capitals 60 pixels of 1080 high - a large line spaced a little, as an
	/// atlas's names are.
	/// </summary>
	public static double Tracking(double pixelsOf1080) =>
		MostTracking * System.Math.Clamp((pixelsOf1080 - CWikiVideoLetters.LeastPixels) / (60 - CWikiVideoLetters.LeastPixels), 0, 1);

	/// <summary>The most space added between letters, a share of the font's size.</summary>
	public const double MostTracking = 0.06;
}
