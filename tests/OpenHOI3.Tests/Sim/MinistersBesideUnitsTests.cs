using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Ai;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The production and tech ministers' scripts run on a thread beside the unit pass where the scripts can run them aside
/// (<c>CTick.RunMinistersBesideUnits</c>; <c>docs/mechanics/ministers.md</c>, *Ours*): what they post comes out on the
/// queue as the steps in turn put it, and what they read of the theatres' needs is what they read in turn.
/// </summary>
public class MinistersBesideUnitsTests
{
	/// <summary>Lua standing in: each run posts a variable named for its minister and the hour, to a list of its own aside.</summary>
	private sealed class Ministers : IAiScripts
	{
		public Ministers(bool aside)
		{
			Aside = aside;
		}

		public bool Aside { get; }

		/// <summary>The threads the runs went on.</summary>
		public HashSet<int> Threads { get; } = new();

		/// <summary>Whether every run found the theatres' needs read before it, where it ran aside.</summary>
		public bool NeedsWereRead { get; private set; } = true;

		/// <summary>Where set, each run asks the needs of every country, not its own alone: what each ask threw, if anything.</summary>
		public List<Exception?>? AskedOthers { get; init; }

		private List<CCommand>? _posting;

		public int? NonHistoricalRelation(CGameState state, CCountry country, CCountry other) => null;

		public int DiploScore(CGameState state, string function, CCountry actor, CCountry recipient, CCountry observer) => 0;

		public bool MayRunAside(CGameState state) => Aside;

		public Action RunAside(CGameState state, IReadOnlyList<CCountry> countries, uint salt, Action<IAiScripts, CCountry> run)
		{
			var posted = new List<List<CCommand>>();
			foreach (CCountry country in countries)
			{
				_posting = new List<CCommand>();
				run(this, country);
				posted.Add(_posting);
				_posting = null;
			}
			return () =>
			{
				foreach (List<CCommand> each in posted)
				{
					state.Outbox.AddRange(each);
				}
			};
		}

		public void RunProduction(CGameState state, CCountry country) => Run(state, country, "production");

		public void RunTech(CGameState state, CCountry country, bool sliders = true, bool research = true) =>
			Run(state, country, "tech");

		private void Run(CGameState state, CCountry country, string minister)
		{
			lock (Threads)
			{
				Threads.Add(Environment.CurrentManagedThreadId);
			}
			if (Aside && state.TheatreNeedsRead?.ContainsKey(country) != true)
			{
				NeedsWereRead = false;
			}
			CProductionAi.TheatreNeeds(state, country);
			if (AskedOthers is not null)
			{
				foreach (CCountry other in state.Countries)
				{
					AskedOthers.Add(Record.Exception(() => CProductionAi.TheatreNeeds(state, other)));
				}
			}
			(_posting ?? state.Outbox).Add(new CSetVariableCommand(country.Tag, minister, CFixedPoint.FromInt((int)state.TotalHours)));
		}
	}

	private static CGameState World(Ministers scripts)
	{
		var tags = new[] { "GER", "ENG", "FRA", "ITA" };
		var countries = tags.Select(tag => new CCountry { Tag = new CCountryTag(tag), Name = tag, DefinitionFile = "" }).ToArray();
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int i = 0; i < countries.Length; i++)
		{
			provinces.Add(new CProvince(i + 1, "", isSea: false) { Owner = countries[i].Tag, Controller = countries[i].Tag });
			countries[i].ProductionCountdown = 1;
			countries[i].TechCountdown = 1;
			countries[i].Capital = i + 1;
		}
		return new CGameState(new CDate(1936, 1, 1), provinces, countries) { AiScripts = scripts };
	}

	private static List<string> Posted(CGameState state) => state.Outbox.Select(command => command is CSetVariableCommand set
		? $"{set.Country.Value} {set.Name} {set.Value}" : command.GetType().Name).ToList();

	[Fact]
	public void The_ministers_run_aside_post_in_the_order_the_steps_in_turn_post()
	{
		var inTurn = new Ministers(aside: false);
		var aside = new Ministers(aside: true);
		CGameState first = World(inTurn);
		CGameState second = World(aside);

		for (int hour = 0; hour < 24; hour++)
		{
			CTick.RunHour(first);
			CTick.RunHour(second);
		}

		List<string> expected = Posted(first);
		// Each country's two ministers once in the day, in their own hours.
		Assert.Equal(8, expected.Count(line => line.Contains(" production ") || line.Contains(" tech ")));
		Assert.Equal(expected, Posted(second));
		// Aside, the theatres' needs read before the scripts and let go after; the thread they ran on is the pool's - the
		// game's own where it came to wait for them before they had begun.
		Assert.True(aside.NeedsWereRead);
		Assert.Null(second.TheatreNeedsRead);
		Assert.Equal(new[] { Environment.CurrentManagedThreadId }, inTurn.Threads);
	}

	/// <summary>
	/// Aside, a country whose needs were not read before the pass is asked for in a throw - reading it would read the agents
	/// the pass is writing - where in turn every country's are read as they stand. Caught where it is thrown, as the Lua
	/// catches it, the refusal is kept and thrown again on the game's thread once the scripts are over: the hour stops.
	/// </summary>
	[Fact]
	public void Aside_the_needs_of_a_country_not_read_before_the_pass_are_refused_and_the_refusal_stops_the_hour()
	{
		var inTurn = new Ministers(aside: false) { AskedOthers = new List<Exception?>() };
		var aside = new Ministers(aside: true) { AskedOthers = new List<Exception?>() };
		CGameState first = World(inTurn);
		CGameState second = World(aside);

		Exception? stopped = null;
		for (int hour = 0; hour < 24 && stopped is null; hour++)
		{
			CTick.RunHour(first);
			stopped = Record.Exception(() => CTick.RunHour(second));
		}

		Assert.NotEmpty(inTurn.AskedOthers!);
		Assert.All(inTurn.AskedOthers!, Assert.Null);
		// Each run asked its own country's, read, and the three others', refused where their ministers were not due too: the
		// first refusal is what the hour threw.
		Assert.All(aside.AskedOthers!, thrown => Assert.True(thrown is null or InvalidOperationException));
		Assert.NotNull(stopped);
		Assert.Same(aside.AskedOthers!.First(thrown => thrown is not null), stopped);
		Assert.Null(second.TheatreNeedsRead);
	}
}
