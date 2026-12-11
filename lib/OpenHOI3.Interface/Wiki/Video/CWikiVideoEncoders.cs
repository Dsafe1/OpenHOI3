using System;
using System.Globalization;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// What this machine can write a video with (<c>docs/mechanics/video.md</c>, section 1): a WebM always, by the engine
/// itself; an MP4 by ffmpeg where it is found, else by Windows' own H.264 encoder (Media Foundation) where the system has
/// one; and the PNG pictures always. What is chosen first, and about how large each comes out.
/// </summary>
public sealed class CWikiVideoEncoders
{
	/// <summary>ffmpeg's path, where it was found; null where not.</summary>
	public string? Ffmpeg { get; init; }

	/// <summary>Whether Windows' H.264 encoder answered (never off Windows, nor on an edition without Media Foundation).</summary>
	public bool MediaFoundation { get; init; }

	/// <summary>Whether an MP4 can be written.</summary>
	public bool Mp4 => Ffmpeg is not null || MediaFoundation;

	/// <summary>Whether an MP4 is made by ffmpeg - found, it is asked first - rather than by Windows' encoder.</summary>
	public bool Mp4ByFfmpeg => Ffmpeg is not null;

	/// <summary>Whether a format can be written here.</summary>
	public bool Can(EWikiVideoFormat format) => format != EWikiVideoFormat.Mp4 || Mp4;

	/// <summary>
	/// The format the dialog starts with: an MP4 where ffmpeg makes it - a tenth of the WebM's size - else the WebM. Windows'
	/// encoder is used only where it is chosen.
	/// </summary>
	public EWikiVideoFormat Default => Ffmpeg is not null ? EWikiVideoFormat.Mp4 : EWikiVideoFormat.Webm;

	/// <summary>The bit rate Windows' encoder is asked for: 2 megabits a second, some 15 MB a minute.</summary>
	public const int MediaFoundationBitRate = 2_000_000;

	/// <summary>
	/// About how large Windows' encoder makes a film of so many frames at <paramref name="fps"/> frames a second: by its bit
	/// rate (<see cref="MediaFoundationBitRate"/>). ffmpeg's is estimated by packing samples of the film
	/// (<see cref="CWikiVideoSampling"/>); a WebM's and the pictures' are not estimated - a frame of either is a whole
	/// picture, its bytes as wide apart as the land it shows (<c>video.md</c>, section 7).
	/// </summary>
	public static long MediaFoundationEstimate(int frames, int fps) =>
		(long)Math.Ceiling(frames / (double)Math.Max(1, fps)) * MediaFoundationBitRate / 8;

	/// <summary>
	/// The fewest bytes a WebM's frame of 1920 by 1080 was measured at, the Horn of Africa's (<c>video.md</c>, section 7):
	/// every frame a whole picture, so a film of so many frames is at least so many times it.
	/// </summary>
	public const long LeastWebmBytesAFrame = 64_000;

	/// <summary>A WebM of more frames than this is warned of in the dialog: at <see cref="LeastWebmBytesAFrame"/> a frame, half a gigabyte at the least.</summary>
	public const int LargeWebmFrames = 7_800;

	/// <summary>
	/// Whether the dialog warns that a WebM comes out large: more than <see cref="LargeWebmFrames"/> frames - a whole war at
	/// 8 days and 30 frames a second is some 8,600. Only a warning: it is made all the same.
	/// </summary>
	public bool WarnsLarge(EWikiVideoFormat format, int frames) => format == EWikiVideoFormat.Webm && frames > LargeWebmFrames;

	/// <summary>A size in bytes as the dialog writes it: two figures that matter - "850 KB", "3.4 MB", "230 MB", "1.2 GB".</summary>
	public static string SizeText(long bytes)
	{
		(double value, string unit) = bytes switch
		{
			< 1_000_000 => (bytes / 1e3, "KB"),
			< 1_000_000_000 => (bytes / 1e6, "MB"),
			_ => (bytes / 1e9, "GB"),
		};
		string figure = value < 10
			? value.ToString(value < 1 && unit == "KB" ? "0.##" : "0.0", CultureInfo.InvariantCulture)
			: (Math.Round(value / Math.Pow(10, Math.Floor(Math.Log10(value)) - 1)) * Math.Pow(10, Math.Floor(Math.Log10(value)) - 1)).ToString("#,0", CultureInfo.InvariantCulture);
		return $"{figure} {unit}";
	}
}
