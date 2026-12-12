using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The MP4's presets (<c>docs/mechanics/video.md</c>, section 1, <i>The presets</i>), the Discord film's sizing and bit
/// rate, and the estimate by samples (section 8, <i>The estimate</i>): the windows drawn, a sample's frames read from its
/// MP4's index, and the film's bytes worked out from them.
/// </summary>
public sealed class WikiVideoPresetTests
{
	[Fact]
	public void The_presets_are_named_as_a_switch_writes_them_normal_by_default()
	{
		Assert.Equal(new[] { EWikiVideoPreset.Quality, EWikiVideoPreset.Normal, EWikiVideoPreset.Low, EWikiVideoPreset.Discord }, CWikiVideoPresets.Offered);
		Assert.Equal(EWikiVideoPreset.Normal, new CWikiVideoPlan().Preset);
		Assert.Equal(EWikiVideoPreset.Normal, default(EWikiVideoPreset));
		Assert.Equal("discord", CWikiVideoPresets.NameOf(EWikiVideoPreset.Discord));
		Assert.Equal(EWikiVideoPreset.Low, CWikiVideoPresets.Named(" LOW "));
		Assert.Equal(EWikiVideoPreset.Quality, CWikiVideoPresets.Named("quality"));
		Assert.Null(CWikiVideoPresets.Named("best"));
	}

	[Fact]
	public void Quality_draws_at_twice_the_size_and_the_others_at_the_films()
	{
		Assert.Equal((3840, 2160), CWikiVideoPresets.Drawn(EWikiVideoPreset.Quality, 1920, 1080));
		Assert.Equal((1920, 1080), CWikiVideoPresets.Drawn(EWikiVideoPreset.Normal, 1920, 1080));
		Assert.Equal((1920, 1080), CWikiVideoPresets.Drawn(EWikiVideoPreset.Low, 1920, 1080));
		Assert.Equal((1920, 1080), CWikiVideoPresets.Drawn(EWikiVideoPreset.Discord, 1920, 1080));
	}

	[Fact]
	public void Normal_gives_ffmpeg_the_arguments_every_mp4_was_made_with()
	{
		// As they were written before the presets, argument for argument: the film stays the same to the byte.
		var before = new List<string>
		{
			"-hide_banner", "-loglevel", "error", "-n", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", "1920x1080", "-r", "30", "-i", "-", "-an",
			"-c:v", "libx264", "-preset", "medium", "-crf", "19", "-pix_fmt", "yuv420p", "-movflags", "+faststart", "war.mp4",
		};
		Assert.Equal(before, CWikiVideoPlan.FfmpegArguments("war.mp4", 1920, 1080, 30));
		Assert.Equal(before, CWikiVideoPlan.FfmpegArguments("war.mp4", 1920, 1080, 30, EWikiVideoPreset.Normal));
	}

	[Fact]
	public void Quality_and_low_change_only_the_crf_and_the_speed()
	{
		List<string> normal = CWikiVideoPlan.FfmpegArguments("war.mp4", 1920, 1080, 30);
		List<string> quality = CWikiVideoPlan.FfmpegArguments("war.mp4", 3840, 2160, 30, EWikiVideoPreset.Quality);
		List<string> low = CWikiVideoPlan.FfmpegArguments("war.mp4", 1920, 1080, 30, EWikiVideoPreset.Low);
		Assert.Equal("3840x2160", quality[quality.IndexOf("-s") + 1]);
		Assert.Equal("slow", quality[quality.IndexOf("-preset") + 1]);
		Assert.Equal("20", quality[quality.IndexOf("-crf") + 1]);
		Assert.Equal("veryslow", low[low.IndexOf("-preset") + 1]);
		Assert.Equal("26", low[low.IndexOf("-crf") + 1]);
		Assert.Equal(normal.Count, low.Count);
		Assert.Equal(new[] { "-preset", "-crf" }, normal.Where((a, i) => a != low[i]).Select(a => normal[normal.IndexOf(a) - 1]));
		Assert.Contains("-n", low);
		Assert.Equal("war.mp4", low[^1]);
	}

	[Fact]
	public void Discord_is_offered_only_where_low_does_not_fit()
	{
		// Past nine tenths of 20 MB: the estimate runs up to a tenth under the film.
		Assert.True(CWikiVideoPresets.DiscordOffered(20_000_001));
		Assert.True(CWikiVideoPresets.DiscordOffered(18_000_001));
		Assert.False(CWikiVideoPresets.DiscordOffered(18_000_000));
		Assert.False(CWikiVideoPresets.DiscordOffered(3_200_000));
		// Asked where Low fits, it is made as Low; else as asked, and every other preset as asked.
		Assert.Equal(EWikiVideoPreset.Low, CWikiVideoPresets.Made(EWikiVideoPreset.Discord, 3_200_000));
		Assert.Equal(EWikiVideoPreset.Discord, CWikiVideoPresets.Made(EWikiVideoPreset.Discord, 140_000_000));
		Assert.Equal(EWikiVideoPreset.Quality, CWikiVideoPresets.Made(EWikiVideoPreset.Quality, 3_200_000));
		// A lower limit, as the switch's trial asks: Low's 3.2 MB no longer fits under 2 MB.
		Assert.Equal(EWikiVideoPreset.Discord, CWikiVideoPresets.Made(EWikiVideoPreset.Discord, 3_200_000, 2_000_000));
	}

	[Fact]
	public void Discords_film_is_made_smaller_and_slower_as_its_length_asks()
	{
		// Seven and a half seconds: the rate is ample, the film as drawn.
		Assert.Equal(new CWikiVideoDiscord(1920, 1080, 30), CWikiVideoDiscord.For(7.5, 30, 1920, 1080));
		// A whole war at 4 days a second, 519 seconds: some 280 kilobits a second, 960 by 540 at 15 frames.
		Assert.Equal(new CWikiVideoDiscord(960, 540, 15), CWikiVideoDiscord.For(519, 30, 1920, 1080));
		// Never more frames a second than asked.
		Assert.Equal(8, CWikiVideoDiscord.For(519, 8, 1920, 1080).Fps);
		// Longer than the ladder reaches: its last step.
		Assert.Equal(new CWikiVideoDiscord(640, 360, 10), CWikiVideoDiscord.For(100_000, 30, 1920, 1080));
		// A lower limit carried to the film.
		Assert.Equal(2_000_000, CWikiVideoDiscord.For(7.5, 30, 1920, 1080, 2_000_000).Target);
		Assert.Equal(CWikiVideoDiscord.Limit, CWikiVideoDiscord.For(7.5, 30, 1920, 1080).Target);
	}

	[Fact]
	public void Discords_film_keeps_the_shape_of_the_picture_asked_for()
	{
		// A square film stays square down the ladder, and a wide one wide: the width is the height's in the film's own
		// shape, not 16:9's whatever was asked - the part is scaled to exactly this size.
		Assert.Equal(new CWikiVideoDiscord(1080, 1080, 30), CWikiVideoDiscord.For(7.5, 30, 1080, 1080));
		Assert.Equal(new CWikiVideoDiscord(360, 360, 10), CWikiVideoDiscord.For(100_000, 30, 1080, 1080));
		Assert.Equal(new CWikiVideoDiscord(2560, 1080, 30), CWikiVideoDiscord.For(7.5, 30, 2560, 1080));
		CWikiVideoDiscord wide = CWikiVideoDiscord.For(100_000, 30, 2560, 1080);
		Assert.Equal((852, 360), (wide.Width, wide.Height));
		// Even both ways, as yuv420p asks.
		CWikiVideoDiscord odd = CWikiVideoDiscord.For(100_000, 30, 1001, 1001);
		Assert.Equal((0, 0), (odd.Width % 2, odd.Height % 2));
	}

	[Fact]
	public void Discords_bit_rate_aims_under_the_limit_and_comes_down_on_a_retry()
	{
		// 92% of 20 MB less 16 bytes a frame of index, over 100 seconds.
		Assert.Equal((long)((20_000_000 * 0.92 - 3_000 * 16) * 8 / 100), CWikiVideoDiscord.BitRate(100, 3_000));
		Assert.Equal(CWikiVideoDiscord.LeastBitRate, CWikiVideoDiscord.BitRate(1_000_000, 30_000_000));
		Assert.True(CWikiVideoDiscord.Fits(19_999_999));
		Assert.False(CWikiVideoDiscord.Fits(20_000_000));
		Assert.False(CWikiVideoDiscord.Fits(2_000_000, 2_000_000));
		// Came out at 21 MB: the next try lower by the overshoot of the aim and a tenth more.
		long rate = 1_000_000, again = CWikiVideoDiscord.Retry(rate, 21_000_000);
		Assert.Equal((long)(rate * 18_400_000.0 / 21_000_000 * 0.9), again);
		Assert.True(again < rate);
	}

	[Fact]
	public void Discords_part_is_lossless_at_its_size_and_its_passes_write_the_file_last()
	{
		var film = new CWikiVideoDiscord(1280, 720, 15);
		List<string> part = film.PartArguments("war.mp4.discord-part.mkv", 1920, 1080);
		Assert.Equal("1920x1080", part[part.IndexOf("-s") + 1]);
		Assert.Equal("15", part[part.IndexOf("-r") + 1]);
		Assert.Equal("scale=1280:720:flags=lanczos,format=yuv420p", part[part.IndexOf("-vf") + 1]);
		Assert.Equal("0", part[part.IndexOf("-qp") + 1]);
		List<string> first = CWikiVideoDiscord.PassArguments("p.mkv", "war.pass", 280_000, 1, "war.mp4");
		List<string> second = CWikiVideoDiscord.PassArguments("p.mkv", "war.pass", 280_000, 2, "war.mp4");
		Assert.Equal("280000", first[first.IndexOf("-b:v") + 1]);
		Assert.Equal(new[] { "-f", "null", "-" }, first.TakeLast(3));
		Assert.DoesNotContain("war.mp4", first);
		Assert.Equal("2", second[second.IndexOf("-pass") + 1]);
		Assert.Contains("-n", second);
		Assert.Equal("war.mp4", second[^1]);
		Assert.Equal("war.mp4.discord-part.mkv", CWikiVideoDiscord.PartPath("war.mp4"));
	}

	[Fact]
	public void A_short_film_is_sampled_whole_and_a_long_one_in_eight_windows_across_it()
	{
		long from = 100 * CGameState.HoursPerDay;
		// 15 days at 2 a second and 30 frames: 225 frames, more than 8 windows of 15 - 8 windows.
		IReadOnlyList<(long From, long To)> poland = CWikiVideoSampling.Windows(from, from + 15 * 24 - 1, 2, 30);
		Assert.Equal(CWikiVideoSampling.WindowCount, poland.Count);
		// 3 days: 45 frames, sampled whole.
		Assert.Equal(new[] { (from, from + 3 * 24 - 1) }, CWikiVideoSampling.Windows(from, from + 3 * 24 - 1, 2, 30));
		// A war: eight windows in order, each on a day's first hour, inside the span, of half a second's frames.
		long to = from + 2_000 * 24 - 1;
		IReadOnlyList<(long From, long To)> war = CWikiVideoSampling.Windows(from, to, 4, 30);
		Assert.Equal(8, war.Count);
		Assert.All(war, w => Assert.Equal(0, w.From % CGameState.HoursPerDay));
		Assert.All(war, w => Assert.InRange(w.From, from, to));
		Assert.All(war, w => Assert.Equal(15, CWikiVideoTiming.Frames(w.From, w.To, 4, 30)));
		Assert.True(war.Zip(war.Skip(1)).All(p => p.First.To < p.Second.From));
		// The first near the start, the last near the end.
		Assert.InRange(war[0].From, from, from + 200 * 24);
		Assert.InRange(war[^1].To, to - 200 * 24, to);
		Assert.Equal(15, CWikiVideoSampling.FramesEach(30));
		Assert.Equal(4, CWikiVideoSampling.FramesEach(1));
		Assert.Equal(30, CWikiVideoSampling.FramesEach(120));
	}

	[Fact]
	public void The_film_is_estimated_from_its_windows_key_frames_and_the_rest()
	{
		static CMp4Frames Window(int key, int other, int count, params int[] extraKeys)
		{
			int[] sizes = Enumerable.Range(0, count).Select(i => i == 0 || extraKeys.Contains(i) ? key : other).ToArray();
			bool[] keys = Enumerable.Range(0, count).Select(i => i == 0 || extraKeys.Contains(i)).ToArray();
			return new CMp4Frames(sizes, keys, sizes.Sum() + 2_000);
		}
		// 1,000 frames: four key frames of 100,000 and 996 others of 1,000, the index and the header.
		var two = new[] { Window(100_000, 1_000, 15), Window(100_000, 1_000, 15) };
		Assert.Equal(4 * 100_000 + 996 * 1_000 + 1_000 * 16 + 1_000, CWikiVideoSampling.Estimate(two, 1_000));
		// A key frame of its own inside a window - a cut x264 found - counted at its rate over the film.
		var cut = new[] { Window(100_000, 1_000, 11, 5), Window(100_000, 1_000, 11) };
		double keys = 4 + 1 / 20.0 * 996;
		Assert.Equal((long)Math.Round(keys * 100_000 + (1_000 - keys) * 1_000) + 1_000 * 16 + 1_000, CWikiVideoSampling.Estimate(cut, 1_000));
		// A film sampled whole is its own file.
		CMp4Frames whole = Window(100_000, 1_000, 45);
		Assert.Equal(whole.FileBytes, CWikiVideoSampling.Estimate(new[] { whole }, 45));
		Assert.Equal(0, CWikiVideoSampling.Estimate(Array.Empty<CMp4Frames>(), 45));
	}

	[Fact]
	public void The_sample_is_packed_with_the_chosen_preset_and_low_at_once()
	{
		Assert.Equal(new[] { EWikiVideoPreset.Normal, EWikiVideoPreset.Low }, CWikiVideoSampling.Sampled(EWikiVideoPreset.Normal));
		Assert.Equal(new[] { EWikiVideoPreset.Quality, EWikiVideoPreset.Low }, CWikiVideoSampling.Sampled(EWikiVideoPreset.Quality));
		Assert.Equal(new[] { EWikiVideoPreset.Low }, CWikiVideoSampling.Sampled(EWikiVideoPreset.Low));
		Assert.Equal(new[] { EWikiVideoPreset.Low }, CWikiVideoSampling.Sampled(EWikiVideoPreset.Discord));
		// Quality's drawn apart from Low's, whose frames made from Quality's pack smaller than its own.
		Assert.Equal(new[] { new[] { EWikiVideoPreset.Quality }, new[] { EWikiVideoPreset.Low } }, CWikiVideoSampling.Samplings(EWikiVideoPreset.Quality));
		Assert.Equal(new[] { new[] { EWikiVideoPreset.Normal, EWikiVideoPreset.Low } }, CWikiVideoSampling.Samplings(EWikiVideoPreset.Normal));
		// Were both drawn at Quality's size: its own output as drawn, Low's made the film's size first.
		List<string> arguments = CWikiVideoSampling.Arguments("est", 3, 3840, 2160, 30, 1920, 1080, CWikiVideoSampling.Sampled(EWikiVideoPreset.Quality));
		Assert.Contains("-y", arguments);
		Assert.DoesNotContain("-n", arguments);
		Assert.Equal(2, arguments.Count(a => a == "-c:v"));
		Assert.Single(arguments, a => a == "-vf");
		Assert.Equal("scale=1920:1080:flags=lanczos", arguments[arguments.IndexOf("-vf") + 1]);
		Assert.True(arguments.IndexOf(Path.Combine("est", "3-quality.mp4")) < arguments.IndexOf("-vf"));
		Assert.Equal(Path.Combine("est", "3-low.mp4"), arguments[^1]);
	}

	/// <summary>A box: its size, its type and its body.</summary>
	private static byte[] Box(string type, params byte[][] body)
	{
		byte[] inner = body.SelectMany(b => b).ToArray();
		return BigEndian(8 + inner.Length).Concat(Encoding.ASCII.GetBytes(type)).Concat(inner).ToArray();
	}

	private static byte[] BigEndian(int value) => new[] { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value };

	private static byte[] Ints(params int[] values) => values.SelectMany(BigEndian).ToArray();

	[Fact]
	public void A_samples_frames_are_read_from_its_index()
	{
		// stsz: version and flags, no fixed size, four frames; stss: frames 1 and 3 key frames - after the sizes, as a muxer may.
		byte[] stsz = Box("stsz", Ints(0, 0, 4, 900, 40, 700, 30));
		byte[] stss = Box("stss", Ints(0, 2, 1, 3));
		byte[] file = Box("ftyp", Encoding.ASCII.GetBytes("isom")).Concat(Box("moov", Box("mvhd", Ints(0)),
			Box("trak", Box("mdia", Box("minf", Box("stbl", Box("stsd", Ints(0)), stsz, stss)))))).Concat(Box("mdat", new byte[1_670])).ToArray();
		CMp4Frames frames = CMp4Frames.Read(file)!;
		Assert.Equal(new[] { 900, 40, 700, 30 }, frames.Sizes);
		Assert.Equal(new[] { true, false, true, false }, frames.Keys);
		Assert.Equal(file.Length, frames.FileBytes);

		// No sync box: every frame a key frame. A fixed size: each frame that.
		byte[] all = Box("moov", Box("trak", Box("mdia", Box("minf", Box("stbl", Box("stsz", Ints(0, 500, 3)))))));
		CMp4Frames same = CMp4Frames.Read(all)!;
		Assert.Equal(new[] { 500, 500, 500 }, same.Sizes);
		Assert.All(same.Keys, Assert.True);

		// Not an MP4, or one cut short: nothing.
		Assert.Null(CMp4Frames.Read(Encoding.ASCII.GetBytes("not a film at all")));
		Assert.Null(CMp4Frames.Read(file.AsSpan(0, 60)));
	}
}
