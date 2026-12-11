using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The size of an MP4 estimated by the encoder itself (<c>docs/mechanics/video.md</c>, section 8, <i>The estimate</i>): a few
/// short windows of the film spread over its span (<see cref="Windows"/>) drawn as the film draws them and packed by ffmpeg
/// with each preset's own settings at once (<see cref="Arguments"/>), every window a film of its own; each frame's bytes
/// read back from the films' indexes (<see cref="CMp4Frames"/>), and the whole film's worked out from them
/// (<see cref="Estimate"/>).
/// </summary>
public static class CWikiVideoSampling
{
	/// <summary>How many windows are drawn over the span.</summary>
	public const int WindowCount = 8;

	/// <summary>
	/// The frames of each window: half a second of the film, <see cref="LeastFrames"/> at the least and
	/// <see cref="MostFrames"/> at the most.
	/// </summary>
	public static int FramesEach(int fps) => Math.Clamp(fps / 2, LeastFrames, MostFrames);

	public const int LeastFrames = 4, MostFrames = 30;

	/// <summary>
	/// The frames between x264's key frames where nothing else asks one: its <c>keyint</c>, 250 unless told otherwise, as
	/// the presets leave it.
	/// </summary>
	public const int KeyInterval = 250;

	/// <summary>What an MP4 holds besides its frames' bytes: its index, some 16 bytes a frame, and its header.</summary>
	public const int IndexBytesAFrame = 16, HeaderBytes = 1_000;

	/// <summary>
	/// The windows for a film from the hour <paramref name="from"/> to <paramref name="to"/>, as first and last hours: the
	/// whole span as one where its frames are no more than <see cref="WindowCount"/> windows' worth - the estimate then the
	/// film itself - else <see cref="WindowCount"/> of <see cref="FramesEach"/> frames, each about the middle of its
	/// share of the film, beginning on a day's first hour as a film does (<see cref="CWikiWarVideo.From"/>).
	/// </summary>
	public static IReadOnlyList<(long From, long To)> Windows(long from, long to, int daysPerSecond, int fps)
	{
		from -= from % CGameState.HoursPerDay;
		int frames = CWikiVideoTiming.Frames(from, to, daysPerSecond, fps);
		int each = FramesEach(fps);
		if (frames <= 0)
		{
			return Array.Empty<(long, long)>();
		}
		if (frames <= WindowCount * each)
		{
			return new[] { (from, to) };
		}
		double hours = CWikiVideoTiming.HoursPerFrame(daysPerSecond, fps);
		long span = (long)Math.Ceiling(each * hours);
		var windows = new List<(long, long)>(WindowCount);
		for (int i = 0; i < WindowCount; i++)
		{
			double first = (i + 0.5) * frames / WindowCount - each / 2.0;
			long start = from + (long)Math.Floor(Math.Max(0, first) * hours);
			start -= start % CGameState.HoursPerDay;
			windows.Add((start, Math.Min(to, start + span - 1)));
		}
		return windows;
	}

	/// <summary>
	/// What ffmpeg is told for a window's frames, drawn at <paramref name="width"/> by <paramref name="height"/>: one input
	/// and an output for each preset, packed as the film would be (<see cref="CWikiVideoPlan.FfmpegOutput"/>) - made the
	/// film's size first where it is drawn larger, as the Low preset's is beside the Quality one's - into
	/// <see cref="SamplePath"/>, written over.
	/// </summary>
	public static List<string> Arguments(string folder, int window, int width, int height, int fps, int filmWidth, int filmHeight,
		IEnumerable<EWikiVideoPreset> presets)
	{
		List<string> arguments = CWikiVideoPlan.FfmpegInput(width, height, fps, over: true);
		foreach (EWikiVideoPreset preset in presets)
		{
			(int w, int h) = CWikiVideoPresets.Drawn(preset, filmWidth, filmHeight);
			arguments.AddRange(CWikiVideoPlan.FfmpegOutput(SamplePath(folder, window, preset), preset, (w, h) == (width, height) ? null : (w, h)));
		}
		return arguments;
	}

	/// <summary>A window's film for a preset: <c>3-low.mp4</c> in the estimate's folder.</summary>
	public static string SamplePath(string folder, int window, EWikiVideoPreset preset) =>
		Path.Combine(folder, $"{window}-{CWikiVideoPresets.NameOf(preset)}.mp4");

	/// <summary>
	/// The film's bytes from its windows' frames, for a film of <paramref name="frames"/>: a window that is the whole film
	/// its own file's bytes; else a key frame every <see cref="KeyInterval"/> frames and as many more as the windows made
	/// beside their first, each the windows' key frames' mean bytes, the rest their other frames' mean, and the index and
	/// header. 0 where there is nothing to go by.
	/// </summary>
	public static long Estimate(IReadOnlyList<CMp4Frames> windows, int frames)
	{
		if (frames <= 0 || windows.Count == 0 || windows.All(w => w.Count == 0))
		{
			return 0;
		}
		if (windows.Count == 1 && windows[0].Count >= frames)
		{
			return windows[0].FileBytes;
		}
		long keyBytes = 0, otherBytes = 0;
		int keys = 0, others = 0, extraKeys = 0, followers = 0;
		foreach (CMp4Frames window in windows)
		{
			for (int i = 0; i < window.Count; i++)
			{
				if (window.Keys[i])
				{
					keyBytes += window.Sizes[i];
					keys++;
					extraKeys += i > 0 ? 1 : 0;
				}
				else
				{
					otherBytes += window.Sizes[i];
					others++;
				}
			}
			followers += Math.Max(0, window.Count - 1);
		}
		double keyMean = keys > 0 ? (double)keyBytes / keys : 0;
		double otherMean = others > 0 ? (double)otherBytes / others : keyMean;
		double regular = Math.Ceiling(frames / (double)KeyInterval);
		double filmKeys = Math.Min(frames, regular + (followers > 0 ? (double)extraKeys / followers * (frames - regular) : 0));
		return (long)Math.Round(filmKeys * keyMean + (frames - filmKeys) * otherMean) + (long)frames * IndexBytesAFrame + HeaderBytes;
	}

	/// <summary>
	/// The presets a sample is packed with for a film of <paramref name="chosen"/>: it - the Discord one estimated by its
	/// aim, not sampled - and the Low one beside, whose estimate says whether the Discord one is offered
	/// (<see cref="CWikiVideoPresets.DiscordOffered"/>).
	/// </summary>
	public static IReadOnlyList<EWikiVideoPreset> Sampled(EWikiVideoPreset chosen) =>
		chosen is EWikiVideoPreset.Low or EWikiVideoPreset.Discord ? new[] { EWikiVideoPreset.Low } : new[] { chosen, EWikiVideoPreset.Low };

	/// <summary>
	/// <see cref="Sampled"/> in the samplings that draw them, each at its first preset's size: Quality's apart from Low's,
	/// since Low's frames made from Quality's twice-as-large ones pack some 30% smaller than its own (measured, Poland
	/// 1939: 2.30 MB against 3.17 MB).
	/// </summary>
	public static IReadOnlyList<IReadOnlyList<EWikiVideoPreset>> Samplings(EWikiVideoPreset chosen) =>
		chosen == EWikiVideoPreset.Quality
			? new[] { new[] { EWikiVideoPreset.Quality }, new[] { EWikiVideoPreset.Low } }
			: new[] { Sampled(chosen) };
}
