using System;
using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>The unit counters travelling to where they come to stand (<c>docs/mechanics/mapunits.md</c>, section 13).</summary>
public class CounterMotionTests
{
	private const float Frame = 1f / 60f;
	private const float Width = 5616f;
	private static readonly CCounterMotionLook Look = new(Move: 0.3f, Turn: 0.24f, Fade: 0.18f, Touch: 0.2f, Way: 160f);

	private double _now = 100;
	private long _hour = 1000;

	private static CMapCounter Counter(int unit) => new()
	{
		Unit = new CUnit(EUnitKind.Division, new CCountryTag("GER")) { Id = unit }, Colour = default, TypeKey = "", Size = 1, Figures = "", Name = "",
	};

	private CCounterMotion Started()
	{
		var motion = new CCounterMotion(Look, Width);
		motion.Looked(_now, _hour);
		return motion;
	}

	private void Later(CCounterMotion motion, float seconds = 0.5f, int hours = 1)
	{
		motion.Looked(_now += seconds, _hour += hours);
	}

	private static CCounterGlide Draw(CCounterMotion motion, CMapCounter counter, int province, Vector2 at, int? frame = null, float heading = 0f,
		bool top = true, Vector2? from = null, bool appears = false)
	{
		motion.Begin();
		CCounterGlide glide = motion.Take(counter, province, at, frame, heading, top, from, appears);
		motion.End(_ => true, _ => null);
		return glide;
	}

	private static void Run(CCounterMotion motion, float seconds)
	{
		for (float t = 0; t < seconds; t += Frame)
		{
			motion.Step(Frame);
		}
	}

	[Fact]
	public void A_glide_answers_at_once_settles_softly_and_never_runs_past_its_end()
	{
		var glide = new CGlide();
		glide.Start(new Vector2(-10f, 0f), 0.3f);
		float last = -10f, quickest = 0f, quickestAt = 0f, first = 0f, end = 0f;
		for (int frame = 1; glide.Runs; frame++)
		{
			glide.Step(0.01f);
			float step = glide.Left.X - last;
			Assert.InRange(glide.Left.X, last, 1e-4f);
			if (step > quickest)
			{
				(quickest, quickestAt) = (step, frame * 0.01f);
			}
			first = frame == 3 ? glide.Left.X : first;
			end = step;
			last = glide.Left.X;
		}
		Assert.InRange(quickestAt, 0.08f, 0.13f);               // a third of the way in time
		Assert.True(first > -9.6f);                              // under way within two frames
		Assert.True(end < quickest * 0.05f);                     // and stopping without a knock
		Assert.Equal(Vector2.Zero, glide.Left);
	}

	[Fact]
	public void Begun_again_on_the_way_it_goes_on_from_there_with_its_speed()
	{
		var glide = new CGlide();
		glide.Start(new Vector2(-10f, 0f), 0.3f);
		for (int frame = 0; frame < 6; frame++)
		{
			glide.Step(Frame);
		}
		Vector2 left = glide.Left, speed = glide.Speed;
		Assert.True(speed.X > 0);
		glide.Start(left - new Vector2(20f, 5f), 0.3f);
		Assert.Equal(left.X - 20f, glide.Left.X, 3);
		Assert.Equal(speed.X, glide.Speed.X, 2);
	}

	[Fact]
	public void Told_an_end_close_ahead_it_does_not_shoot_over_it()
	{
		var glide = new CGlide();
		glide.Start(new Vector2(-10f, 0f), 0.3f);
		glide.Step(0.1f);
		glide.Start(new Vector2(-0.2f, 0f), 0.3f);
		while (glide.Runs)
		{
			glide.Step(0.005f);
			Assert.InRange(glide.Left.X, -0.2001f, 1e-4f);
		}
	}

	[Fact]
	public void A_counter_first_drawn_is_at_its_place_and_one_whose_unit_moves_travels_from_where_it_was()
	{
		CCounterMotion motion = Started();
		CMapCounter counter = Counter(1);
		Assert.False(Draw(motion, counter, 7, new Vector2(100, 100)).Moves);
		Later(motion);
		CCounterGlide glide = Draw(motion, counter, 8, new Vector2(120, 100));
		Assert.Equal(new Vector2(100, 100), glide.Goal + glide.Offset);
		Assert.True(glide.Crosses);
		Run(motion, 0.1f);
		Assert.InRange((glide.Goal + glide.Offset).X, 105f, 119f);
		Run(motion, 0.3f);
		Assert.Equal(new Vector2(120, 100), glide.Goal + glide.Offset);
		Assert.False(motion.Runs);
		Assert.False(motion.Step(Frame));
	}

	[Fact]
	public void An_order_changed_on_the_way_turns_it_round_where_it_is()
	{
		CCounterMotion motion = Started();
		CMapCounter counter = Counter(1);
		Draw(motion, counter, 7, new Vector2(100, 100));
		Later(motion);
		CCounterGlide glide = Draw(motion, counter, 7, new Vector2(102.5f, 99), frame: 0, heading: 0.5f);
		Run(motion, 0.08f);
		Vector2 at = glide.Goal + glide.Offset;
		Later(motion, 0.08f, 0);
		Draw(motion, counter, 7, new Vector2(100, 100));
		Vector2 now = glide.Goal + glide.Offset;
		Assert.InRange(Vector2.Distance(at, now), 0f, 0.001f);
		Assert.False(glide.Crosses);
	}

	[Fact]
	public void It_travels_the_short_way_round_the_map()
	{
		CCounterMotion motion = Started();
		CMapCounter counter = Counter(1);
		Draw(motion, counter, 7, new Vector2(5610, 100));
		Later(motion);
		CCounterGlide glide = Draw(motion, counter, 8, new Vector2(6, 100));
		Assert.Equal(-12f, glide.Offset.X, 3);
	}

	[Theory]
	[InlineData(3.0f, -3.0f)]
	[InlineData(-3.0f, 3.0f)]
	[InlineData(0.1f, 1.2f)]
	public void A_pointer_turns_the_shorter_way(float from, float to)
	{
		CCounterMotion motion = Started();
		CMapCounter counter = Counter(1);
		Draw(motion, counter, 7, Vector2.Zero, 0, from);
		Later(motion);
		CCounterGlide glide = Draw(motion, counter, 7, Vector2.Zero, 0, to);
		float total = 0f, last = glide.Heading + glide.Turned;
		Assert.Equal(0f, CCounterGlide.Shorter(last - from), 4);
		while (motion.Step(Frame))
		{
			float looks = glide.Heading + glide.Turned;
			total += MathF.Abs(looks - last);
			last = looks;
		}
		Assert.True(total <= MathF.PI + 0.01f);
		Assert.Equal(MathF.Abs(CCounterGlide.Shorter(to - from)), total, 3);
		Assert.Equal(to, last, 4);
	}

	[Fact]
	public void A_pointer_comes_out_looking_its_way_and_goes_in_looking_as_it_did()
	{
		CCounterMotion motion = Started();
		CMapCounter counter = Counter(1);
		Draw(motion, counter, 7, Vector2.Zero);
		Later(motion);
		CCounterGlide glide = Draw(motion, counter, 7, Vector2.Zero, frame: 0, heading: 2f);
		Assert.Equal((0f, 0f, 2f), (glide.Pointer, glide.Turned, glide.Heading));
		Run(motion, 0.4f);
		Assert.Equal(1f, glide.Pointer);
		Later(motion);
		Draw(motion, counter, 7, Vector2.Zero);
		Run(motion, 0.05f);
		Assert.Equal((0, 2f), (glide.Frame!.Value, glide.Heading));
		Assert.InRange(glide.Pointer, 0.1f, 0.99f);
		Run(motion, 0.4f);
		Assert.Null(glide.Frame);
		Assert.Equal(0f, glide.Pointer);
	}

	[Fact]
	public void A_long_way_is_not_flown_it_goes_here_and_appears_there()
	{
		CCounterMotion motion = Started();
		CMapCounter counter = Counter(1);
		Draw(motion, counter, 7, new Vector2(100, 100));
		Later(motion);
		CCounterGlide glide = Draw(motion, counter, 8, new Vector2(900, 100));
		Assert.Equal(Vector2.Zero, glide.Offset);
		Assert.Equal(0f, glide.Shown);
		CCounterGlide left = Assert.Single(motion.Leaving);
		Assert.Equal(new Vector2(100, 100), left.Goal + left.Offset);
		Run(motion, 0.3f);
		Assert.Empty(motion.Leaving);
		Assert.Equal(1f, glide.Shown);
	}

	[Fact]
	public void A_unit_gone_fades_where_it_was_and_one_the_camera_left_is_forgotten()
	{
		CCounterMotion motion = Started();
		Draw(motion, Counter(1), 7, new Vector2(100, 100));
		// The camera alone moved: not drawn, and nothing to be seen of it.
		motion.Begin();
		motion.End(_ => true, _ => null);
		Assert.Empty(motion.Leaving);
		Draw(motion, Counter(1), 7, new Vector2(100, 100));
		Later(motion);
		motion.Begin();
		motion.End(_ => true, _ => null);
		Assert.True(Assert.Single(motion.Leaving).Going);
		Run(motion, 0.1f);
		Assert.InRange(motion.Leaving[0].Shown, 0.01f, 0.9f);
		Run(motion, 0.2f);
		Assert.Empty(motion.Leaving);
	}

	[Fact]
	public void A_unit_new_to_the_map_fades_in_from_its_port_and_one_the_camera_finds_is_just_there()
	{
		CCounterMotion motion = Started();
		CCounterGlide found = Draw(motion, Counter(1), 7, new Vector2(100, 100), from: new Vector2(90, 100), appears: true);
		Assert.False(found.Moves);
		Later(motion);
		CCounterGlide made = Draw(motion, Counter(2), 7, new Vector2(100, 100), from: new Vector2(90, 100), appears: true);
		Assert.Equal((0f, -10f), (made.Shown, made.Offset.X));
	}

	/// <summary>The hours run on at so many a second, a look and a drawing each frame, the unit's counter told as new in the first.</summary>
	private List<float> ShownAtSpeed(CCounterMotionLook look, int hoursAFrame, out CCounterGlide standing, out bool standingMoved)
	{
		var motion = new CCounterMotion(look, Width);
		CMapCounter old = Counter(1), made = Counter(2);
		standingMoved = false;
		motion.Looked(_now, _hour);
		standing = Draw(motion, old, 7, new Vector2(100, 100));
		for (int frame = 0; frame < 120; frame++)
		{
			Later(motion, Frame, hoursAFrame);
			Draw(motion, old, 7, new Vector2(100, 100));
			motion.Step(Frame);
			standingMoved |= standing.Moves;
		}
		var shown = new List<float>();
		for (int frame = 0; frame < 60; frame++)
		{
			Later(motion, Frame, hoursAFrame);
			motion.Begin();
			motion.Take(old, 7, new Vector2(100, 100), null, 0f, true);
			CCounterGlide glide = motion.Take(made, 8, new Vector2(130, 100), null, 0f, true, null, appears: frame == 0);
			motion.End(_ => true, _ => null);
			shown.Add(glide.Shown);
			standingMoved |= standing.Moves || standing.Shown != 1f;
			motion.Step(Frame);
		}
		return shown;
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[InlineData(4)]
	public void A_counter_new_to_the_map_fades_in_by_the_wall_s_clock_once_however_fast_the_game_runs(int hoursAFrame)
	{
		List<float> shown = ShownAtSpeed(Look with { Appear = 0.3f }, hoursAFrame, out CCounterGlide standing, out bool moved);
		Assert.Equal(0f, shown[0]);
		for (int frame = 1; frame < shown.Count; frame++)
		{
			Assert.True(shown[frame] >= shown[frame - 1]);       // never back: an hour passed is no new fade
		}
		Assert.InRange(shown.FindIndex(part => part >= 1f), 17, 19);
		Assert.False(moved);
		Assert.Equal(1f, standing.Shown);
	}

	[Fact]
	public void Without_the_mod_s_appear_it_fades_as_the_game_s_speed_cuts_it()
	{
		Assert.InRange(ShownAtSpeed(Look, 0, out _, out _).FindIndex(part => part >= 1f), 10, 12);
		Assert.InRange(ShownAtSpeed(Look, 4, out _, out _).FindIndex(part => part >= 1f), 4, 6);
	}

	[Fact]
	public void A_counter_back_while_it_still_fades_out_comes_up_from_as_much_as_there_is()
	{
		var motion = new CCounterMotion(Look with { Appear = 0.3f }, Width);
		motion.Looked(_now, _hour);
		CMapCounter counter = Counter(1);
		Draw(motion, counter, 7, new Vector2(100, 100));
		Later(motion);
		motion.Begin();
		motion.End(_ => true, _ => null);
		Run(motion, 0.05f);
		float left = Assert.Single(motion.Leaving).Shown;
		Assert.InRange(left, 0.3f, 0.99f);
		Later(motion, 0.05f);
		CCounterGlide back = Draw(motion, counter, 7, new Vector2(100, 100), appears: true);
		Assert.Empty(motion.Leaving);
		Assert.Equal(left, back.Shown, 4);
		Run(motion, 0.4f);
		Assert.Equal(1f, back.Shown);
		Assert.False(motion.Runs);
	}

	[Fact]
	public void A_jump_of_the_game_puts_everything_where_it_is()
	{
		foreach (int hours in new[] { -5, 3000 })
		{
			CCounterMotion motion = Started();
			CMapCounter counter = Counter(1);
			Draw(motion, counter, 7, new Vector2(100, 100));
			Later(motion, 0.5f, hours);
			Assert.False(Draw(motion, counter, 8, new Vector2(120, 100)).Moves);
		}
	}

	[Fact]
	public void At_the_top_speed_each_way_is_over_before_the_next_begins()
	{
		CCounterMotion motion = Started();
		CMapCounter counter = Counter(1);
		float x = 100;
		CCounterGlide glide = Draw(motion, counter, 1, new Vector2(x, 100));
		// A province every fifth of a second, twelve hours each: sixty hours a second.
		for (int leg = 2; leg < 30; leg++)
		{
			for (int hour = 0; hour < 12; hour++)
			{
				Run(motion, Frame);
				Later(motion, Frame, 1);
				Draw(motion, counter, leg - 1, new Vector2(x, 100));
			}
			if (leg > 4)
			{
				Assert.Equal(0f, glide.Offset.X);
			}
			x += 15;
			Later(motion, 0f, 0);
			Draw(motion, counter, leg, new Vector2(x, 100));
		}
		Assert.InRange(motion.Pace.HoursASecond, 40f, 70f);
	}

	[Fact]
	public void The_times_are_the_mods_up_to_the_speeds_one_follows_a_unit_at()
	{
		var pace = new CCounterPace();
		pace.Look(0, 0);
		for (int hour = 1; hour < 20; hour++)
		{
			Assert.True(pace.Look(hour * 0.5, hour));            // the fourth speed's two hours a second
		}
		Assert.Equal(0.3f, pace.Seconds(0.3f));
		Assert.Equal(0.3f, pace.SecondsOf(0.3f, 40f, 9f), 4);
		Assert.Equal(0.225f + 0.075f * 0.2f, pace.SecondsOf(0.3f, 3f, null), 4);
		Assert.Equal(0.12f, pace.SecondsOf(0.3f, 40f, 0.2f), 4);
		Assert.Equal(0f, pace.SecondsOf(0.3f, 40f, 0.03f));     // too short a time to be seen
	}

	[Fact]
	public void No_more_than_so_many_move_at_once()
	{
		CCounterMotion motion = Started();
		var counters = new List<CMapCounter>();
		for (int unit = 0; unit < CCounterMotion.Most + 50; unit++)
		{
			counters.Add(Counter(unit));
		}
		int moving = 0;
		for (int time = 0; time < 2; time++)
		{
			motion.Begin();
			moving = 0;
			foreach (CMapCounter counter in counters)
			{
				moving += motion.Take(counter, time, new Vector2(time * 10, 0), null, 0f, true).Moves ? 1 : 0;
			}
			motion.End(_ => true, _ => null);
			Later(motion);
		}
		Assert.Equal(CCounterMotion.Most, moving);
	}

	[Fact]
	public void A_counter_selected_answers_once_and_is_as_it_was()
	{
		CCounterMotion motion = Started();
		CCounterGlide glide = Draw(motion, Counter(1), 7, Vector2.Zero);
		motion.Answer(1);
		motion.Answer(2);
		float most = 0f;
		int rises = 0, falls = 0;
		float last = 0f;
		while (motion.Step(0.01f))
		{
			most = MathF.Max(most, glide.Touch);
			rises += glide.Touch > last ? 1 : 0;
			falls += glide.Touch < last ? 1 : 0;
			last = glide.Touch;
		}
		Assert.InRange(most, 0.95f, 1.0001f);
		Assert.True(rises < falls);
		Assert.Equal(0f, glide.Touch);
	}

	[Fact]
	public void Points_hung_on_units_glide_with_them_and_a_new_one_is_there_at_once()
	{
		var points = new CPointGlides<int>();
		void Tell(params (int Key, float X)[] all)
		{
			points.Begin();
			foreach ((int key, float x) in all)
			{
				points.Tell(key, new Vector2(x, 0), _ => 0.2f, 160f, Width);
			}
			points.End();
		}
		Tell((1, 10), (2, 20));
		Assert.False(points.Runs);
		Tell((1, 30), (2, 20), (3, 5));
		Assert.Equal((-20f, 0f, 0f), (points.ShiftOf(1).X, points.ShiftOf(2).X, points.ShiftOf(3).X));
		Assert.True(points.Step(0.1f));
		Tell((2, 20));
		Assert.False(points.Runs);
		Tell((2, 400));                                          // too far to travel
		Assert.False(points.Runs);
	}

	[Fact]
	public void The_players_box_is_kept_in_his_settings_and_on_until_he_says_otherwise()
	{
		var problems = new List<string>();
		Assert.True(CEnhancedSettings.Default.UnitMotion);
		Assert.False(CEnhancedSettingsFile.Parse("unit_motion = no", "test", problems.Add).UnitMotion);
		string text = CEnhancedSettingsFile.Write(CEnhancedSettings.Default with { UnitMotion = false });
		Assert.False(CEnhancedSettingsFile.Parse(text, "test", problems.Add).UnitMotion);
		Assert.Empty(problems);
	}

	[Fact]
	public void The_mods_times_are_read_from_its_map_look()
	{
		var problems = new List<string>();
		CMapLook look = CMapLookReader.Parse("""
			map_look = { layer_fade = 0.4 openhoi_counter_motion = { move = 0.3 turn = 0.25 fade = 9 appear = 0.28 wobble = 1 } }
			""", problems.Add);
		Assert.Equal((0.3f, 0.25f, 2f, 0f, 160f), (look.CounterMotion!.Move, look.CounterMotion.Turn, look.CounterMotion.Fade,
			look.CounterMotion.Touch, look.CounterMotion.Way));
		Assert.Equal(0.28f, look.CounterMotion.Appear);
		Assert.Equal(0f, CCounterMotionLook.None.Appear);
		Assert.True(look.CounterMotion.Any);
		Assert.Equal(2, problems.Count);                         // a fade held to its most, and a key not known
		Assert.Null(CMapLookReader.Parse("map_look = { }", problems.Add).CounterMotion);
	}
}
