using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The MP4's presets (<see cref="EWikiVideoPreset"/>; <c>docs/mechanics/video.md</c>, section 1, <i>The presets</i>): what
/// each draws and packs at, by name as a switch or a command writes it, and when the Discord one is offered.
/// </summary>
public static class CWikiVideoPresets
{
	/// <summary>The presets in the dialog's order: the sharpest first, the default second.</summary>
	public static readonly IReadOnlyList<EWikiVideoPreset> Offered = new[]
	{
		EWikiVideoPreset.Quality, EWikiVideoPreset.Normal, EWikiVideoPreset.Low, EWikiVideoPreset.Discord,
	};

	/// <summary>How many times the film's width and height the Quality preset draws at: 3840 by 2160 for 1920 by 1080.</summary>
	public const int QualityScale = 2;

	/// <summary>A preset's name as a switch or a command writes it: <c>normal</c>.</summary>
	public static string NameOf(EWikiVideoPreset preset) => preset.ToString().ToLowerInvariant();

	/// <summary>A preset by its name - <c>quality</c>, <c>normal</c>, <c>low</c>, <c>discord</c>, case aside; null for none.</summary>
	public static EWikiVideoPreset? Named(string name) =>
		Offered.Cast<EWikiVideoPreset?>().FirstOrDefault(p => string.Equals(NameOf(p!.Value), name.Trim(), StringComparison.OrdinalIgnoreCase));

	/// <summary>The size the frames are drawn at for a film of <paramref name="width"/> by <paramref name="height"/>: twice it for Quality, else as it is.</summary>
	public static (int Width, int Height) Drawn(EWikiVideoPreset preset, int width, int height) =>
		preset == EWikiVideoPreset.Quality ? (width * QualityScale, height * QualityScale) : (width, height);

	/// <summary>x264's constant rate factor for a preset packed by quality: 19 normal, 20 for Quality's larger frames, 26 low.</summary>
	public static int Crf(EWikiVideoPreset preset) => preset switch
	{
		EWikiVideoPreset.Quality => 20,
		EWikiVideoPreset.Low => 26,
		_ => 19,
	};

	/// <summary>x264's speed preset: <c>medium</c> normal, <c>slow</c> for Quality, <c>veryslow</c> low - the slower, the smaller at a quality.</summary>
	public static string Speed(EWikiVideoPreset preset) => preset switch
	{
		EWikiVideoPreset.Quality => "slow",
		EWikiVideoPreset.Low => "veryslow",
		_ => "medium",
	};

	/// <summary>
	/// Whether the Discord preset is offered: only where the Low preset's estimate is over <see cref="OfferedShare"/> of
	/// Discord's limit (<see cref="CWikiVideoDiscord.Limit"/>) - else Low already fits, and is the better film.
	/// </summary>
	public static bool DiscordOffered(long lowEstimate, long limit = CWikiVideoDiscord.Limit) => lowEstimate > limit * OfferedShare;

	/// <summary>
	/// The share of the limit past which Low's estimate offers Discord: the estimate by samples came out 5% to 9% under
	/// the film made (<c>video.md</c>, section 7), so a Low estimated within a tenth of the limit may not fit.
	/// </summary>
	public const double OfferedShare = 0.9;

	/// <summary>
	/// The preset a film is made with: the one asked, but Discord where Low's estimate already fits is made as Low - a
	/// command or the switch asking for it, the dialog offering it greyed.
	/// </summary>
	public static EWikiVideoPreset Made(EWikiVideoPreset asked, long lowEstimate, long limit = CWikiVideoDiscord.Limit) =>
		asked == EWikiVideoPreset.Discord && !DiscordOffered(lowEstimate, limit) ? EWikiVideoPreset.Low : asked;
}
