using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// When each frame of a video is (<c>docs/mechanics/video.md</c>, section 4, <i>The frames</i>): a frame
/// <c>24 × days a second / frames a second</c> hours of the war, each showing the last hour of its share, a day's last
/// hour where the frames a second are the days - as every video was made before they could be chosen - and the labels
/// gliding as far in a day of the war however many frames it takes.
/// </summary>
public sealed class WikiVideoTimingTests
{
	private static readonly long From = (long)new CDate(1939, 9, 1).DayNumber * CGameState.HoursPerDay;

	private static List<long> Moments(long from, long to, int daysPerSecond, int fps) =>
		Enumerable.Range(0, CWikiVideoTiming.Frames(from, to, daysPerSecond, fps))
			.Select(n => Math.Min(CWikiVideoTiming.Moment(from, n, daysPerSecond, fps), to)).ToList();

	[Fact]
	public void As_many_frames_a_second_as_days_is_a_frame_a_day_at_each_days_last_hour_as_before()
	{
		foreach (int speed in new[] { 1, 2, 7, 8, 30, 60, 120 })
		{
			// The frames and their hours as a video walked them before the frames a second were its own: a day each, its last
			// hour, the last day's cut to the last hour.
			long to = From + 40 * CGameState.HoursPerDay + 23;
			Assert.Equal(Enumerable.Range(0, 41).Select(d => From + d * 24L + 23), Moments(From, to, speed, speed));
			long midDay = From + 40 * CGameState.HoursPerDay + 5;
			List<long> cut = Moments(From, midDay, speed, speed);
			Assert.Equal(41, cut.Count);
			Assert.Equal(Enumerable.Range(0, 40).Select(d => From + d * 24L + 23).Append(midDay), cut);
			Assert.Equal(CWikiVideoTiming.DayGlide, CWikiVideoTiming.Glide(speed, speed));
			Assert.Equal(10, CWikiVideoTiming.FramesIn(10, speed, speed));
		}
	}

	[Fact]
	public void A_frame_is_its_share_of_the_wars_hours_the_last_hour_of_it_rounded_up()
	{
		// 4 days and 30 frames a second: 3.2 hours a frame, so its 4th, 7th, 10th hour and on, counted from 1.
		Assert.Equal(3.2, CWikiVideoTiming.HoursPerFrame(4, 30), 9);
		List<long> two = Moments(From, From + 47, 4, 30);
		Assert.Equal(new long[] { 3, 6, 9, 12, 15, 19, 22, 25, 28, 31, 35, 38, 41, 44, 47 }, two.Select(h => h - From));
		// 8 days and 30 frames, the default: 6.4 hours, 15 frames for four days, the last the fourth day's last hour.
		List<long> four = Moments(From, From + 4 * 24 - 1, 8, 30);
		Assert.Equal(15, four.Count);
		Assert.Equal(From + 95, four[^1]);
		// Two days a frame: the second day's last hour, then the fourth's; a last share less than whole still a frame.
		Assert.Equal(new long[] { 47, 95, 100 }, Moments(From, From + 100, 60, 30).Select(h => h - From));
	}

	[Fact]
	public void A_frame_shorter_than_an_hour_never_shows_an_hour_before_the_first_and_may_show_one_twice()
	{
		// A day a second at 60 frames: 0.4 hours a frame, 60 frames for the day.
		List<long> day = Moments(From, From + 23, 1, 60);
		Assert.Equal(60, day.Count);
		Assert.Equal(From, day[0]);
		Assert.Equal(From, day[1]);
		Assert.Equal(From + 1, day[2]);
		Assert.Equal(From + 23, day[^1]);
		Assert.True(day.Zip(day.Skip(1)).All(p => p.Second >= p.First));
	}

	[Fact]
	public void A_caption_waits_ten_days_of_the_war_in_frames()
	{
		Assert.Equal(75, CWikiVideoTiming.FramesIn(10, 4, 30));
		Assert.Equal(1, CWikiVideoTiming.FramesIn(10, 60, 1));
	}

	[Fact]
	public void A_label_glides_as_far_in_a_day_however_many_frames_the_day_takes()
	{
		double glide = CWikiVideoTiming.Glide(1, 4);
		Assert.Equal(1 - Math.Pow(0.82, 0.25), glide, 12);
		// Four frames toward a place a hundred pixels east: 0.82 of the way still to go, as one frame of a day leaves.
		var view = new CWikiMapView(0, 0, 1920, 1080);
		var labels = new CWikiVideoLabels(view) { Glide = glide };
		labels.Place(new[] { new CWikiVideoArmy(1, 0, 1_000_000, 500, 500, new HashSet<int> { 1 }) }, (_, _) => 1);
		CWikiMapLabel placed = null!;
		for (int frame = 0; frame < 4; frame++)
		{
			placed = Assert.Single(labels.Place(new[] { new CWikiVideoArmy(1, 0, 1_000_000, 600, 500, new HashSet<int> { 1 }) }, (_, _) => 1));
		}
		var daily = new CWikiVideoLabels(view);
		daily.Place(new[] { new CWikiVideoArmy(1, 0, 1_000_000, 500, 500, new HashSet<int> { 1 }) }, (_, _) => 1);
		CWikiMapLabel day = Assert.Single(daily.Place(new[] { new CWikiVideoArmy(1, 0, 1_000_000, 600, 500, new HashSet<int> { 1 }) }, (_, _) => 1));
		Assert.Equal(518, day.At.X);
		Assert.InRange(placed.At.X, 517, 519);
	}
}
