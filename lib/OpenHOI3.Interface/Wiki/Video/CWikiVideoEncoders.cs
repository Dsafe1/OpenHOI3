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
	/// About how many bytes a frame of 1920 by 1080 comes to, measured on films of the war (<c>video.md</c>, section 7): a
	/// WebM's key frame (104 KB in the vanilla autumn of 1939), an MP4's frame by ffmpeg (11 KB there, 12 to 13 KB over a
	/// whole war), a PNG picture (1.1 MB).
	/// </summary>
	public const long WebmBytesAFrame = 104_000, FfmpegBytesAFrame = 12_000, PngBytesAFrame = 1_100_000;

	/// <summary>About how large a video of so many frames comes out, at <paramref name="fps"/> frames a second.</summary>
	public long Estimate(EWikiVideoFormat format, int frames, int fps) => format switch
	{
		EWikiVideoFormat.Webm => frames * WebmBytesAFrame,
		EWikiVideoFormat.Mp4 when MediaFoundation && !Mp4ByFfmpeg =>(long)Math.Ceiling(frames / (double)Math.Max(1, fps)) * MediaFoundationBitRate / 8,
		EWikiVideoFormat.Mp4 => frames * FfmpegBytesAFrame,
		_ => frames * PngBytesAFrame,
	};

	/// <summary>A WebM estimated past this many bytes is warned of in the dialog, an MP4 suggested: half a gigabyte.</summary>
	public const long LargeWebm = 500_000_000;

	/// <summary>
	/// Whether the dialog warns that a WebM comes out large (<see cref="LargeWebm"/>): every frame of it a key frame, some
	/// 100 KB, a whole war at 30 frames a second is past a gigabyte. Only a warning: it is made all the same.
	/// </summary>
	public bool WarnsLarge(EWikiVideoFormat format, int frames, int fps) =>
		format == EWikiVideoFormat.Webm && Estimate(format, frames, fps) > LargeWebm;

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
