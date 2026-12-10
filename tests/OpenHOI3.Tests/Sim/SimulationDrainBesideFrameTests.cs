using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The queue drained beside the client's frames where no hour is due (<see cref="CSimulation.BeginAdvance"/>): the same
/// drain at the same place in the order as on the frame's thread, held as an hour is until collected, and recorded the
/// same (docs/mechanics/tick.md, section 2).
/// </summary>
public class SimulationDrainBesideFrameTests
{
	/// <summary>A game below the top speed - half a second of real time an hour - its clock running.</summary>
	private static CSimulation Running()
	{
		var provinces = new[] { new CProvince(0, "", isSea: false) };
		var simulation = new CSimulation(new CGameState(new CDate(1936, 1, 1), provinces, Array.Empty<CCountry>())
		{
			EndDate = new CDate(1948, 1, 1),
		});
		simulation.Clock.Paused = false;
		simulation.Clock.Speed = CClock.SpeedCount - 2;
		return simulation;
	}

	/// <summary>An order that logs its running and, as an order of the AI's may, has the game post another after it.</summary>
	private sealed class Chain : CCommand
	{
		private readonly List<string> _log;
		private readonly int _more;

		public Chain(List<string> log, string name, int more)
		{
			_log = log;
			Name = name;
			_more = more;
		}

		public string Name { get; }

		public override void Execute(CGameState state)
		{
			_log.Add(Name);
			if (_more > 0)
			{
				state.Outbox.Add(new Chain(_log, Name + "'", _more - 1));
			}
		}
	}

	/// <summary>A command that tells whatever shows the game something, as a message to the player is told.</summary>
	private sealed class Teller : CCommand
	{
		private readonly CSimulation _simulation;
		private readonly List<int> _threads;

		public Teller(CSimulation simulation, List<int> threads)
		{
			_simulation = simulation;
			_threads = threads;
		}

		public override void Execute(CGameState state) => _simulation.OnMain(() => _threads.Add(Environment.CurrentManagedThreadId));
	}

	[Fact]
	public void OrdersQueuedWithNoHourDueAreDrainedBesideTheFrame()
	{
		CSimulation simulation = Running();
		var log = new List<string>();
		simulation.Post(new Chain(log, "first", 0));
		int turn = simulation.Turn;
		long hours = simulation.State.TotalHours;

		simulation.BeginAdvance(0.016);
		Assert.True(simulation.IsBusy);
		Assert.True(simulation.IsDraining);
		// Posted while the drain runs, it waits for it as for an hour, and runs in the drain after.
		simulation.Post(new Chain(log, "second", 0));
		Assert.Equal(0, simulation.Finish());

		Assert.False(simulation.IsBusy);
		Assert.False(simulation.IsDraining);
		Assert.Equal(new[] { "first" }, log);
		Assert.Equal(turn + 1, simulation.Turn);
		Assert.Equal(hours, simulation.State.TotalHours);

		simulation.BeginAdvance(0.016);
		simulation.Finish();
		Assert.Equal(new[] { "first", "second" }, log);
	}

	[Fact]
	public void AnEmptyQueueIsDrainedInLineAndStillCountsATurn()
	{
		CSimulation simulation = Running();
		int turn = simulation.Turn;

		simulation.BeginAdvance(0.016);

		Assert.False(simulation.IsBusy);
		Assert.Equal(turn + 1, simulation.Turn);
	}

	[Fact]
	public void APausedGamesOrdersAreDrainedBesideTheFrameToo()
	{
		CSimulation simulation = Running();
		simulation.Clock.Paused = true;
		var log = new List<string>();
		simulation.Post(new Chain(log, "paused", 0));
		long hours = simulation.State.TotalHours;

		simulation.BeginAdvance(1.0);

		Assert.True(simulation.IsBusy);
		Assert.Equal(0, simulation.Finish());
		Assert.Equal(new[] { "paused" }, log);
		Assert.Equal(hours, simulation.State.TotalHours);
	}

	[Fact]
	public void WhatADrainBesideTheFrameTellsIsToldAsItIsCollectedOnTheCollectingThread()
	{
		CSimulation simulation = Running();
		var threads = new List<int>();
		simulation.Post(new Teller(simulation, threads));

		simulation.BeginAdvance(0.016);
		simulation.Finish();

		Assert.Equal(new[] { Environment.CurrentManagedThreadId }, threads);
	}

	/// <summary>
	/// A schedule of frames, each with the real time it took, whether the clock stands, and an order posted before it - each
	/// order posting two more after it, as the AI's may - played in line and beside the frame.
	/// </summary>
	private static (List<string> Ran, List<string> Recorded, int Turn, long Hours) Play(bool beside)
	{
		CSimulation simulation = Running();
		var log = new List<string>();
		var ran = new List<string>();
		simulation.CommandRan = (command, may) => ran.Add($"{simulation.Turn} {(command as Chain)?.Name ?? command.GetType().Name} {may}");
		CReplay recording = CReplay.Recording();
		simulation.State.Replay = recording;
		var seconds = new[] { 0.2, 0.2, 0.2, 0.6, 0.1, 0.1, 0.5, 0.2, 0.3, 0.3, 0.05, 0.6, 0.2, 0.2, 0.2, 0.2 };
		for (int frame = 0; frame < seconds.Length * 3; frame++)
		{
			simulation.Clock.Paused = frame % 7 == 5;
			if (frame % 4 == 1 || frame % 5 == 3)
			{
				simulation.Post(new Chain(log, $"order{frame}", 2));
			}
			if (beside)
			{
				simulation.BeginAdvance(seconds[frame % seconds.Length]);
				simulation.Finish();
			}
			else
			{
				simulation.Advance(seconds[frame % seconds.Length]);
			}
		}
		List<string> recorded = recording.Entries.Select(entry => entry is CReplayPost post
			? $"post {post.Turn} {((Chain)post.Command).Name}"
			: entry.ToString()).ToList();
		return (ran, recorded, simulation.Turn, simulation.State.TotalHours);
	}

	[Fact]
	public void DrainsBesideTheFrameRunAndAreRecordedAsTheDrainsInLine()
	{
		var inLine = Play(beside: false);
		var besideTheFrame = Play(beside: true);

		Assert.True(inLine.Hours > 5);
		Assert.Contains(inLine.Recorded, entry => entry.StartsWith(nameof(CReplayDrain), StringComparison.Ordinal));
		Assert.Equal(inLine.Ran, besideTheFrame.Ran);
		Assert.Equal(inLine.Recorded, besideTheFrame.Recorded);
		Assert.Equal(inLine.Turn, besideTheFrame.Turn);
		Assert.Equal(inLine.Hours, besideTheFrame.Hours);
	}

	[Fact]
	public void AGameRecordedWithItsDrainsBesideTheFramePlaysBackTheSame()
	{
		CSimulation recorded = Running();
		long start = recorded.State.TotalHours;
		var log = new List<string>();
		CReplay recording = CReplay.Recording();
		recorded.State.Replay = recording;
		for (int frame = 0; frame < 30; frame++)
		{
			if (frame % 3 == 0)
			{
				recorded.Post(new Chain(log, $"order{frame}", 2));
			}
			recorded.BeginAdvance(0.2);
			recorded.Finish();
		}
		// Ended on an hour, whose tick a playback runs everything before.
		recorded.RunHours(1);

		CSimulation replayed = Running();
		// The recording's posts hold the commands the recorded game was given, which log where they logged; what they post
		// is made again by the game played back, and logs there too.
		replayed.State.Replay = CReplay.Replaying(recording.Entries);
		int ran = log.Count;
		replayed.RunHours((int)(recorded.State.TotalHours - start));

		Assert.True(ran > 20);
		Assert.Equal(log.Take(ran), log.Skip(ran));
	}
}
