using System;
using System.Collections.Generic;
using System.Globalization;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The Discord preset's film (<c>docs/mechanics/video.md</c>, section 1, <i>The presets</i>): a file under
/// <see cref="Limit"/> bytes whatever its length. Its bit rate is worked out from the length, with a margin; where that
/// leaves too few bits for each pixel the picture is made smaller and the frames fewer, down a fixed ladder
/// (<see cref="Ladder"/>). The frames are drawn at the film's usual size and its frames a second, made smaller once by
/// ffmpeg into a lossless film of their own beside the file (<see cref="PartArguments"/>), and that packed in two passes
/// of x264 at the bit rate (<see cref="PassArguments"/>); a file that still comes out at the limit or over is packed again
/// at a lower rate (<see cref="Retry"/>), at most <see cref="MostTries"/> times.
/// </summary>
public sealed record CWikiVideoDiscord(int Width, int Height, int Fps)
{
	/// <summary>Discord's limit, in bytes: 20 MB. A file is made to come out under it.</summary>
	public const long Limit = 20_000_000;

	/// <summary>The share of <see cref="Limit"/> aimed at: two passes of x264 come within a few hundredths of their rate.</summary>
	public const double Aim = 0.92;

	/// <summary>What an MP4 adds to the frames' bytes, about, a frame: its index of each frame's size, time and kind.</summary>
	public const int IndexBytesAFrame = 16;

	/// <summary>The fewest bits a pixel of each frame is given before the ladder's next step is taken.</summary>
	public const double LeastBitsAPixel = 0.035;

	/// <summary>The lowest bit rate asked for, in bits a second, however long the film: below it x264 makes mud.</summary>
	public const long LeastBitRate = 50_000;

	/// <summary>How many times a file is packed before the making gives up on fitting it.</summary>
	public const int MostTries = 3;

	/// <summary>
	/// The ladder, tried in order: each step a film's height and the most frames a second it keeps, the first leaving at
	/// least <see cref="LeastBitsAPixel"/> taken, and the last where none does. The width is the height's in the shape of
	/// the picture asked for, even: 16:9 for the dialog's film, and a film asked in another shape keeps its own.
	/// </summary>
	public static readonly IReadOnlyList<(int Height, int MostFps)> Ladder = new[]
	{
		(1080, 30), (900, 30), (720, 30), (720, 24), (720, 15), (540, 15), (540, 12), (432, 12), (360, 10),
	};

	/// <summary>
	/// The film for so many <paramref name="seconds"/> asked at <paramref name="fps"/> frames a second and
	/// <paramref name="width"/> by <paramref name="height"/>: the ladder's first step that leaves each pixel enough bits at the
	/// rate the length allows - never larger than asked, nor more frames a second.
	/// </summary>
	public static CWikiVideoDiscord For(double seconds, int fps, int width, int height, long limit = Limit)
	{
		long rate = BitRate(seconds, (int)Math.Ceiling(seconds * fps), limit);
		CWikiVideoDiscord? last = null;
		foreach ((int high, int mostFps) in Ladder)
		{
			int h = Math.Min(high, height) & ~1;
			// In the shape asked for, not 16:9 whatever was asked: the part is scaled to exactly this, and a square film
			// given 16:9's width would come out stretched.
			int w = Math.Max(2, Math.Min(width, (int)Math.Round(h * (double)width / Math.Max(1, height))) & ~1);
			int f = Math.Max(1, Math.Min(fps, mostFps));
			last = new CWikiVideoDiscord(w, h, f) { Target = limit };
			if (rate / ((double)w * h * f) >= LeastBitsAPixel)
			{
				return last;
			}
		}
		return last!;
	}

	/// <summary>
	/// The bit rate for a film of so many <paramref name="seconds"/> and <paramref name="frames"/>: <see cref="Aim"/> of the
	/// limit less the index, over the length - <see cref="LeastBitRate"/> at the least.
	/// </summary>
	public static long BitRate(double seconds, int frames, long limit = Limit)
	{
		double bytes = limit * Aim - (double)frames * IndexBytesAFrame;
		return Math.Max(LeastBitRate, (long)(bytes * 8 / Math.Max(0.1, seconds)));
	}

	/// <summary>
	/// The rate to pack again at after a file of <paramref name="made"/> bytes at <paramref name="rate"/> came out at the limit
	/// or over: lowered by as much as it was over the aim, and a tenth more.
	/// </summary>
	public static long Retry(long rate, long made, long limit = Limit) =>
		Math.Max(LeastBitRate, (long)(rate * (limit * Aim) / Math.Max(1, made) * 0.9));

	/// <summary>Whether a file of so many bytes fits: under the limit.</summary>
	public static bool Fits(long bytes, long limit = Limit) => bytes < limit;

	/// <summary>
	/// The size this film is made to come under: <see cref="Limit"/>, or a lower one the switch's
	/// <c>--video-discord-limit=</c> asks, to try the packing on a short film.
	/// </summary>
	public long Target { get; init; } = Limit;

	/// <summary>The lossless film the frames are first put in, beside the file: its name with <c>.discord-part.mkv</c>.</summary>
	public static string PartPath(string output) => output + ".discord-part.mkv";

	/// <summary>The first pass's log beside the file: its name with <c>.discord-pass</c> (x264 adds <c>-0.log</c> and more).</summary>
	public static string PassLog(string output) => output + ".discord-pass";

	/// <summary>
	/// What ffmpeg is told for the frames piped to it raw at the size drawn: made this film's size by Lanczos and put in
	/// <see cref="PartPath"/> losslessly, as fast as x264 goes.
	/// </summary>
	public List<string> PartArguments(string part, int drawnWidth, int drawnHeight) => new()
	{
		"-hide_banner", "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgba",
		"-s", string.Create(CultureInfo.InvariantCulture, $"{drawnWidth}x{drawnHeight}"),
		"-r", Fps.ToString(CultureInfo.InvariantCulture), "-i", "-", "-an",
		"-vf", string.Create(CultureInfo.InvariantCulture, $"scale={Width}:{Height}:flags=lanczos,format=yuv420p"),
		"-c:v", "libx264", "-preset", "ultrafast", "-qp", "0",
		part,
	};

	/// <summary>
	/// What ffmpeg is told for a pass of x264 over the part at <paramref name="rate"/> bits a second: the first's output
	/// thrown away, the second's the file, never written over (<c>-n</c>), its index at the front.
	/// </summary>
	public static List<string> PassArguments(string part, string passLog, long rate, int pass, string output)
	{
		var arguments = new List<string>
		{
			"-hide_banner", "-loglevel", "error", pass == 1 ? "-y" : "-n", "-i", part, "-an",
			"-c:v", "libx264", "-preset", "slow", "-b:v", rate.ToString(CultureInfo.InvariantCulture),
			"-pass", pass.ToString(CultureInfo.InvariantCulture), "-passlogfile", passLog, "-pix_fmt", "yuv420p",
		};
		arguments.AddRange(pass == 1 ? new[] { "-f", "null", "-" } : new[] { "-movflags", "+faststart", output });
		return arguments;
	}
}
