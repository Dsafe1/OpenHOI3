using System;
using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The reader after the hours beside the frame (<see cref="CSimulation.AfterHoursBeside"/>): run on the hours' own thread
/// once they are done and before they are collected, while nothing else reads the game - what the map's counters are read
/// by (docs/mechanics/tick.md, section 2).
/// </summary>
public class SimulationAfterHoursTests
{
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

	[Fact]
	public void It_reads_after_the_last_hour_and_before_the_collecting()
	{
		CSimulation simulation = Running();
		var seen = new List<(int Thread, int Hour, long Executed, bool Busy)>();
		int hoursTold = 0;
		simulation.HourPassed += () => hoursTold++;
		simulation.AfterHoursBeside = () => seen.Add((Environment.CurrentManagedThreadId, simulation.State.Hour,
			simulation.Executed, simulation.IsBusy));

		simulation.BeginAdvance(1.0);
		int hours = simulation.Finish();

		Assert.Equal(1, hours);
		// On the hours' own task - which Finish's wait may run on the waiting thread where it had not started.
		(_, int hour, long executed, bool busy) = Assert.Single(seen);
		// After the hour - the game as it left it, every command it ran counted - and while the game was still the worker's:
		// nothing the hour told had been told yet.
		Assert.Equal(1, hour);
		Assert.Equal(simulation.Executed, executed);
		Assert.True(busy);
		Assert.Equal(1, hoursTold);
	}

	[Fact]
	public void With_no_hour_due_or_no_reader_nothing_is_read()
	{
		CSimulation simulation = Running();
		int read = 0;
		simulation.AfterHoursBeside = () => read++;

		// A tenth of the half second an hour takes at this speed: no hour is due, and the queue is drained here instead.
		simulation.BeginAdvance(0.05);
		simulation.Finish();
		Assert.Equal(0, read);

		simulation.ForgetListeners();
		simulation.BeginAdvance(1.0);
		Assert.Equal(1, simulation.Finish());
		Assert.Equal(0, read);
		Assert.Equal(0, simulation.LastAfterHoursMilliseconds);
	}

	private sealed class Order : CCommand
	{
		public override void Execute(CGameState state)
		{
		}
	}

	[Fact]
	public void A_drain_beside_the_frame_that_ran_an_order_is_read_after_too()
	{
		CSimulation simulation = Running();
		var seen = new List<(long Executed, bool Busy)>();
		simulation.AfterHoursBeside = () => seen.Add((simulation.Executed, simulation.IsBusy));

		// No hour due, an order queued: the queue is drained beside the frame, and what it ran is read after it.
		simulation.Post(new Order());
		simulation.BeginAdvance(0.05);
		simulation.Finish();

		(long executed, bool busy) = Assert.Single(seen);
		Assert.Equal(simulation.Executed, executed);
		Assert.True(busy);
	}
}
