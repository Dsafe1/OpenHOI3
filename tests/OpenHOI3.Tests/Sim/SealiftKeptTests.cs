using System;
using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The lift of a country's transports kept for its unit-AI pass (<c>CUnitAiPassKept</c>; <c>docs/performance.md</c>,
/// section 15): the same figure as worked out afresh, kept only while a pass runs, and every change that moves it seen by
/// the next pass and by any ask outside one.
/// </summary>
public sealed class SealiftKeptTests
{
	private static readonly CCountryTag Fra = new("FRA");

	private static int _nextId;

	private static CUnit Transports(CCountry country, int ships, int carrying = 120)
	{
		var type = new CSubUnitType("transport_ship", EUnitBranch.Naval);
		type.Stats.Values.Set("transport_capability", CFixedPoint.FromInt(carrying));
		var fleet = new CUnit(EUnitKind.Navy, country.Tag) { Id = ++_nextId, Location = 1, Name = "transports" };
		for (int index = 0; index < ships; index++)
		{
			var ship = new CSubUnit(type) { Id = ++_nextId, Unit = fleet };
			CUnits.RebuildStats(ship);
			fleet.SubUnits.Add(ship);
		}
		country.Units.Add(fleet);
		return fleet;
	}

	private static CCountry France() => new() { Tag = Fra, Name = "FRA", DefinitionFile = "" };

	[Fact]
	public void Outside_a_pass_the_lift_follows_every_change_at_once()
	{
		CCountry france = France();
		CUnit first = Transports(france, 3);
		Assert.Equal(360, CSealift.SumCapacity(france));

		// A fleet built and placed.
		Transports(france, 2);
		Assert.Equal(600, CSealift.SumCapacity(france));
		// A ship sunk out of a fleet.
		first.SubUnits.RemoveAt(0);
		Assert.Equal(480, CSealift.SumCapacity(france));
		// A fleet removed.
		first.IsRemoved = true;
		Assert.Equal(240, CSealift.SumCapacity(france));
	}

	[Fact]
	public void A_pass_keeps_the_figure_it_first_worked_out_and_the_next_pass_works_it_out_again()
	{
		CCountry france = France();
		Transports(france, 3);
		var pass = new CUnitAiPassKept(france, check: false);

		Assert.Equal(CSealift.SumCapacityNow(france), pass.Lift());
		// Nothing inside a pass can move it; something that did would not be seen until the pass ended.
		Transports(france, 1);
		Assert.Equal(360, pass.Lift());
		Assert.Equal(480, new CUnitAiPassKept(france, check: false).Lift());
	}

	[Fact]
	public void The_check_throws_where_the_kept_lift_and_the_figure_worked_out_again_part()
	{
		CCountry france = France();
		Transports(france, 3);
		var pass = new CUnitAiPassKept(france, check: true);
		Assert.Equal(360, pass.Lift());
		Assert.Equal(360, pass.Lift());

		Transports(france, 1);

		Assert.Throws<InvalidOperationException>(() => pass.Lift());
	}

	[Fact]
	public void Hours_of_a_country_with_transports_and_the_check_on_leave_no_pass_kept_behind()
	{
		CCountry france = France();
		france.Capital = 1;
		france.ActingCapital = 1;
		Transports(france, 3);
		var provinces = new List<CProvince>
		{
			new(0, "", isSea: false),
			new(1, "Brest", isSea: false) { Owner = Fra, Controller = Fra },
		};
		var state = new CGameState(new CDate(1940, 1, 1), provinces, new[] { france }) { CheckKept = true };

		for (int hour = 0; hour < 30; hour++)
		{
			CTick.RunHour(state);
			Assert.Null(france.UnitAi.Kept);
		}
		Assert.True(france.UnitAi.LastPassHour >= 0);
	}
}
