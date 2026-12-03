using System;
using System.Collections.Generic;
using System.Threading;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A reader of the game beside the frame in the hours' place (<see cref="CSimulation.BeginReading"/>, the Wiki making a
/// page; <c>docs/mechanics/tick.md</c>, section 2): the game is held as for hours until it is collected - busy, a command
/// posted waits - no hour runs with it, and it is collected as none.
/// </summary>
public class SimulationReadingTests
{
	private sealed class Probe : CCommand
	{
		private readonly List<string> _log;

		public Probe(List<string> log) => _log = log;

		public override void Execute(CGameState state) => _log.Add("ran");
	}

	[Fact]
	public void The_game_is_held_while_it_is_read_beside_the_frame_and_no_hour_runs()
	{
		var simulation = new CSimulation(new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) }, Array.Empty<CCountry>())
		{
			EndDate = new CDate(1948, 1, 1),
		});
		simulation.Clock.Paused = false;
		using var go = new ManualResetEventSlim();
		bool read = false;
		simulation.BeginReading(() =>
		{
			go.Wait();
			read = true;
		});

		Assert.True(simulation.IsBusy);
		Assert.Equal(0, simulation.Collect());
		Assert.True(simulation.IsBusy);
		Assert.Throws<InvalidOperationException>(() => simulation.BeginAdvance(10));
		var log = new List<string>();
		simulation.Post(new Probe(log));

		go.Set();
		Assert.Equal(0, simulation.Finish());
		Assert.False(simulation.IsBusy);
		Assert.True(read);
		Assert.Equal(new CDate(1936, 1, 1), simulation.State.Date);
		Assert.Equal(0, simulation.State.Hour);
		// The command posted while it read waited, and runs as the queue is next drained.
		Assert.Empty(log);
		simulation.Pump();
		Assert.Equal(new[] { "ran" }, log);
	}
}
