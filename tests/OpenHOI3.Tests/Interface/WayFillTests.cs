using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>The arrows of units' ways filling evenly between the game's hours (<c>docs/mechanics/mapunits.md</c>, section 14).</summary>
public class WayFillTests
{
	private const float Frame = 1f / 120f;
	private static readonly int[] Way = { 2, 3, 4 };

	/// <summary>A game played for the flow: a unit that walks so much of a leg an hour, its hours due and worked out as the client's are.</summary>
	private sealed class Game
	{
		public readonly CHourFlow Flow = new();
		public readonly CWayFill Fill = new();
		public readonly List<float> Shown = new();
		public readonly CClock Clock = new() { Paused = false };
		public float Pace = 0.02f;
		public float Work = 0.012f;
		public int Here = 1;
		public float Walked;
		public long Hour = 100;
		public Func<int> HoursInABurst = () => 1;
		private readonly List<int> _path = new(Way);
		private double _now = 50;
		private double _busyUntil = -1;
		private double _owed;

		public Game(int speed)
		{
			Clock.Speed = speed;
			Look();
		}

		public bool Bursts => Clock.IsTopSpeed;

		/// <summary>What is shown, in legs from where the unit set out.</summary>
		public float Whole => Here - 1 + Fill.At;

		public float True => Here - 1 + Walked;

		public void Look()
		{
			if (!Flow.Look(_now, Hour))
			{
				Fill.Take(0, Array.Empty<int>(), 0f, 0f, 0f);
			}
			Tell();
		}

		public void Tell() => Fill.Take(Here, _path, Walked, Flow.Ahead ? Pace : null, Walked > 0f ? Flow.Passed : 0f);

		public void Order(params int[] path)
		{
			_path.Clear();
			_path.AddRange(path);
			Walked = 0f;
			Tell();
		}

		private void RunHours()
		{
			for (int hours = Bursts ? HoursInABurst() : 1; hours > 0; hours--)
			{
				Hour++;
				Walked += Pace;
				while (Walked >= 1f && _path.Count > 0)
				{
					Walked -= 1f;
					Here = _path[0];
					_path.RemoveAt(0);
				}
			}
		}

		public void Run(double seconds)
		{
			for (double end = _now + seconds; _now < end;)
			{
				_now += Frame;
				_owed += Frame;
				bool busy = _busyUntil >= 0;
				if (busy && _now >= _busyUntil)
				{
					RunHours();
					Look();
					_busyUntil = -1;
					busy = false;
				}
				bool ahead = Flow.Ahead;
				float share = Flow.Step(Frame, Bursts ? EHourPace.Bursts : EHourPace.Timed, Clock.Paused,
					(float)Math.Max(0, Clock.SecondsUntilDue - _owed), busy);
				if (ahead != Flow.Ahead)
				{
					Tell();
				}
				Fill.Step(share, Frame, Clock.Paused);
				Shown.Add(Whole);
				if (!busy)
				{
					if (Clock.HourDue(_owed))
					{
						_busyUntil = _now + Work;
					}
					_owed = 0;
				}
			}
		}

		public float[] Steps => Shown.Zip(Shown.Skip(1), (a, b) => b - a).ToArray();
	}

	[Theory]
	[InlineData(0, 5.0)]
	[InlineData(1, 2.0)]
	[InlineData(2, 1.0)]
	[InlineData(3, 0.5)]
	public void Between_two_hours_it_goes_on_evenly_at_the_pace_the_unit_has(int speed, double hour)
	{
		var game = new Game(speed);
		game.Run(4 * hour);
		game.Shown.Clear();
		game.Run(6 * hour);
		float[] steps = game.Steps;
		float even = game.Pace * Frame / (float)hour;
		Assert.All(steps, step => Assert.True(step >= 0f));                     // never back
		Assert.InRange(steps.Average(), even * 0.93f, even * 1.02f);
		// No frame leaps and hardly any stands: what is over an hour's own few frames is within a tenth of even.
		Assert.True(steps.Max() < even * 1.6f, $"{steps.Max() / even}");
		Assert.True(steps.Count(step => step < even * 0.5f) <= steps.Length * 0.05, $"{steps.Count(step => step < even * 0.5f)} of {steps.Length}");
		Assert.InRange(game.Whole, game.True - 1e-4f, game.True + game.Pace + 1e-4f);
	}

	[Fact]
	public void It_is_at_the_province_as_the_unit_comes_into_it_and_goes_on_from_there()
	{
		var game = new Game(3) { Pace = 0.25f };
		game.Run(1.95);
		Assert.InRange(game.Fill.At, 0.85f, 1f);
		game.Run(0.6);
		Assert.Equal(2, game.Here);
		Assert.All(game.Steps, step => Assert.InRange(step, 0f, 0.012f));        // over the province's edge as anywhere
	}

	[Fact]
	public void An_hour_that_goes_past_the_province_is_as_even_as_any()
	{
		var game = new Game(3) { Pace = 0.15f };                                  // the seventh hour ends 0.05 into the next leg
		game.Run(1);
		game.Shown.Clear();
		game.Run(4);
		Assert.Equal(2, game.Here);
		float even = game.Pace * Frame / 0.5f;
		Assert.All(game.Steps, step => Assert.InRange(step, 0f, even * 1.6f));
	}

	[Fact]
	public void At_the_top_speed_it_flows_a_little_behind_the_game_and_never_ahead_of_it()
	{
		var random = new Random(5);
		var game = new Game(CClock.SpeedCount - 1) { Pace = 0.01f, Work = 0.05f, HoursInABurst = () => random.Next(3, 8) };
		game.Run(1);
		game.Shown.Clear();
		for (int second = 0; second < 8; second++)
		{
			game.Run(0.25);
			Assert.InRange(game.Whole, game.True - 0.25f, game.True + 1e-4f);
		}
		float[] steps = game.Steps;
		float even = steps.Average();
		Assert.All(steps, step => Assert.True(step >= 0f));
		Assert.True(steps.Max() < even * 1.7f, $"{steps.Max() / even}");
		Assert.All(steps, step => Assert.True(step > even * 0.4f));              // it never stands
	}

	[Fact]
	public void The_longer_wait_a_day_turns_in_does_not_make_it_stand()
	{
		var game = new Game(CClock.SpeedCount - 1) { Pace = 0.003f, Work = 0.07f, HoursInABurst = () => 5 };
		game.Run(2);
		game.Shown.Clear();
		game.Work = 0.25f;                                                        // as measured in a game of 1936
		game.Run(0.3);
		game.Work = 0.07f;
		game.Run(1);
		float[] steps = game.Steps;
		Assert.All(steps, step => Assert.True(step > steps.Average() * 0.25f));
	}

	[Fact]
	public void It_stands_with_the_game_and_goes_on_from_there()
	{
		var game = new Game(0);
		game.Run(7);
		game.Clock.Paused = true;
		game.Run(0.1);
		float stood = game.Whole;
		game.Run(3);
		Assert.Equal(stood, game.Whole);
		game.Clock.Paused = false;
		game.Run(1);
		Assert.True(game.Whole > stood);
		Assert.All(game.Steps, step => Assert.InRange(step, 0f, 0.001f));
	}

	[Fact]
	public void At_the_top_speed_stopped_it_catches_up_and_stands()
	{
		var game = new Game(CClock.SpeedCount - 1) { Work = 0.05f, HoursInABurst = () => 4 };
		game.Run(0.8);
		game.Clock.Paused = true;
		game.Run(0.5);
		Assert.InRange(game.Whole, game.True - 0.02f, game.True);
		game.Run(2);
		Assert.Equal(game.True, game.Whole);
	}

	[Fact]
	public void What_was_shown_too_soon_waits_until_it_is_true()
	{
		var game = new Game(2) { Pace = 0.1f };
		game.Run(3.8);
		game.Pace = 0.02f;                                                        // slowed: mud, a battle
		game.Run(6);
		Assert.All(game.Steps, step => Assert.True(step >= 0f));
		Assert.InRange(game.Whole, game.True - 1e-4f, game.True + 0.1f);
	}

	[Fact]
	public void Sped_up_to_the_top_it_never_goes_back()
	{
		var game = new Game(0) { Pace = 0.1f, Work = 0.05f };
		game.Run(4.5);
		game.Clock.Speed = CClock.SpeedCount - 1;
		game.Run(1);
		game.Clock.Speed = 1;
		game.Run(3);
		Assert.All(game.Steps, step => Assert.True(step >= 0f));
	}

	[Fact]
	public void Held_where_it_is_the_unit_is_shown_there()
	{
		var fill = new CWayFill();
		fill.Take(1, Way, 0.5f, 0.1f, 0f);
		fill.Step(0.5f, Frame, false);
		Assert.Equal(0.55f, fill.At, 4);
		fill.Take(1, Way, 0.5f, 0f, 0f);                                          // it walks no farther
		for (int frame = 0; frame < 120; frame++)
		{
			fill.Step(0.1f, Frame, false);
		}
		Assert.Equal(0.5f, fill.At, 3);
	}

	[Fact]
	public void Another_order_shows_what_is_walked_of_it_at_once_and_one_added_to_the_way_changes_nothing()
	{
		var fill = new CWayFill();
		fill.Take(1, Way, 0.5f, 0.1f, 0f);
		fill.Step(0.5f, Frame, false);
		fill.Take(1, new[] { 2, 3, 4, 9 }, 0.5f, 0.1f, 0f);
		Assert.True(fill.WentOn);
		Assert.Equal(0.55f, fill.At, 4);
		fill.Take(1, new[] { 7 }, 0f, 0.1f, 0f);
		Assert.False(fill.WentOn);
		Assert.Equal(0f, fill.At);
		fill.Step(1f, Frame, false);
		fill.Take(1, new[] { 7 }, 0f, 0.1f, 0f);                                 // the same order again before it has begun
		Assert.Equal(0.1f, fill.At, 4);
		fill.Take(1, new[] { 7, 8 }, 0.4f, 0.1f, 0f);
		fill.Take(1, new[] { 7, 8 }, 0.1f, 0.1f, 0f);                            // begun anew the same way
		Assert.Equal(0.1f, fill.At, 4);
	}

	[Fact]
	public void One_come_upon_in_the_middle_of_an_hour_is_shown_where_it_would_be()
	{
		var fill = new CWayFill();
		fill.Take(1, Way, 0.5f, 0.1f, 0.5f);
		Assert.Equal(0.55f, fill.At, 4);
	}

	[Fact]
	public void The_last_of_the_leg_before_is_shown_between_the_counter_and_the_province()
	{
		var fill = new CWayFill();
		fill.Take(1, Way, 0.8f, 0f, 0f);
		fill.Take(2, new[] { 3, 4 }, 0.1f, 0f, 0f);
		Assert.Equal(-0.2f, fill.At, 4);
		Assert.Equal(0.8f, fill.Filled(follows: true, gone: 0f), 4);
		Assert.Equal(0.6f, fill.Filled(follows: true, gone: 0.5f), 4);
		Assert.Equal(0f, fill.Filled(follows: true, gone: 0.9f));                // the counter has passed it
		Assert.Equal(0f, fill.Filled(follows: false, gone: 1f));
		fill.Step(1f, Frame, false);
		Assert.Equal(1.1f, fill.Filled(follows: true, gone: 0.5f), 4);
		fill.Take(3, new[] { 4 }, 0f, 1f, 0f);
		Assert.Equal(-0.9f, fill.At, 4);
	}

	[Fact]
	public void Several_provinces_in_an_hour_are_one_way_walked()
	{
		var fill = new CWayFill();
		fill.Take(1, new[] { 2, 3, 4, 5 }, 0f, 2.4f, 0f);                         // an aircraft
		fill.Step(1f, Frame, false);
		Assert.Equal(2.4f, fill.At, 4);
		fill.Take(3, new[] { 4, 5 }, 0.4f, 2f, 0f);
		Assert.Equal(0.4f, fill.At, 4);
		fill.Take(5, new[] { 6 }, 0.1f, null, 0f);                                // and one shown a fifth of the way there
		Assert.Equal(-0.8f, fill.At, 4);
	}

	[Fact]
	public void The_leg_behind_a_counter_does_not_loop_as_it_shrinks()
	{
		foreach (float left in new[] { 12f, 6f, 3f, 1f, 0.4f })
		{
			var way = new[] { new Vector2(left * 0.3f, left), new Vector2(0, 0), new Vector2(-60, 5) };
			List<CArrowSample> band = CArrowBand.Build(way, shortFirst: true);
			Assert.Equal(40, band.Count);
			Assert.All(band.Take(20), cut => Assert.True(((cut.Left + cut.Right) / 2f).Length() <= left * 1.3f));
			// What follows it is as it is without it.
			List<CArrowSample> plain = CArrowBand.Build(way);
			Assert.Equal(plain[25].Left, band[25].Left);
		}
		Assert.Equal(CArrowBand.Build(new[] { new Vector2(0, 0), new Vector2(20, 0) }), CArrowBand.Build(new[] { new Vector2(0, 0), new Vector2(20, 0) }, shortFirst: true));
	}

	[Fact]
	public void A_jump_of_the_games_is_told()
	{
		var flow = new CHourFlow();
		Assert.False(flow.Look(1, 100));
		Assert.True(flow.Look(2, 101));
		Assert.False(flow.Look(3, 90));
		Assert.False(flow.Look(4, 500));
		Assert.True(flow.Look(4.1, 500));
	}
}
