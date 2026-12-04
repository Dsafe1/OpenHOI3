using System;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The small line in a video's bottom right corner (<c>docs/mechanics/video.md</c>, section 6, <i>The credit</i>): the engine as
/// the main menu's version label names it - our name and the play checksum after it (<see cref="CVersionText"/>), with the
/// engine's own version before the checksum where its <c>engine.txt</c> names one - and the game it played, the frontmost mod
/// by its localised name as that label says it, or the base game. So a film says what made it.
/// </summary>
public static class CWikiVideoCredit
{
	/// <summary>The most letters of a mod's name written; a longer one is cut and ends in an ellipsis.</summary>
	public const int MostModLetters = 40;

	/// <summary>The credit's size and its margin from the picture's corner, on a picture 1,080 high.</summary>
	public const int Size = 16, Margin = 20;

	/// <summary>
	/// A letter's width at most, as a share of the size, for the corner kept clear: Liberation Sans Regular's capitals and
	/// digits are 0.56 to 0.72 of it, its small letters less.
	/// </summary>
	private const double LetterShare = 0.6;

	/// <summary>The line: "OpenHOI3 FBB3-AB63 · BlackICE GitHub", or the base game's title where no mod is played.</summary>
	/// <param name="engineVersion">The engine's version as its <c>engine.txt</c> names it; empty for one run from its sources.</param>
	/// <param name="play">The play checksum as the main menu shows it (<c>FBB3-AB63</c>); null where it could not be worked out.</param>
	/// <param name="mod">The frontmost mod's localised name; null or empty for the base game.</param>
	public static string Text(CWikiWords w, string? engineVersion, string? play, string? mod)
	{
		string engine = CVersionText.Label(null, play: play);
		if (Version(engineVersion) is { Length: > 0 } version)
		{
			engine = play is { Length: > 0 } ? $"{CVersionText.Name} {version} {play}" : $"{CVersionText.Name} {version}";
		}
		string game = mod?.Trim() is { Length: > 0 } name
			? Clipped(name)
			: w.Text("WIKI_VIDEO_CREDIT_BASE", "Hearts of Iron III: Their Finest Hour");
		return w.Text("WIKI_VIDEO_CREDIT", "$ENGINE$ · $GAME$", ("ENGINE", engine), ("GAME", game));
	}

	/// <summary>A mod's name cut to <see cref="MostModLetters"/>, its last letter an ellipsis, where it is longer.</summary>
	public static string Clipped(string name) =>
		name.Length <= MostModLetters ? name : name[..(MostModLetters - 1)].TrimEnd() + "…";

	/// <summary>
	/// The corner the credit takes, on a picture 1,080 high: its width and height from the corner, the margin and a gap
	/// round it included - what the armies' figures keep clear of (<see cref="CWikiVideoLabels.CreditCorner"/>).
	/// </summary>
	public static (double W, double H) Corner(string text) =>
		text.Length == 0 ? (0, 0) : (Margin + LetterShare * Size * text.Length + 12, Margin + 1.3 * Size + 10);

	/// <summary>An engine's version without the "openhoi3-" its file writes before it, which the name already says.</summary>
	private static string Version(string? version)
	{
		string text = version?.Trim() ?? "";
		return text.StartsWith("openhoi3-", StringComparison.OrdinalIgnoreCase) ? text["openhoi3-".Length..] : text;
	}
}
