using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Headless;
using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Tests.Interface;

/// <summary>What an observer game's set-up window asks, and what is kept of it (<c>docs/mechanics/observer.md</c>, section 2).</summary>
public class ObserverSetupTests
{
	private const string File = """
		player = BOL
		answers = { 1 = "Normal" 2 = "Normal Soviets" 3 = 2 }
		watch = GER
		choices = { 3 2 4 99 }
		""";

	private readonly List<string> _warned = new();

	private static CEvent Event(int id, params string[] options)
	{
		var made = new CEvent(false, "test", 1) { Id = id, Title = "Event " + id };
		made.Options.AddRange(options.Select(name => new CEventOption { Name = name }));
		return made;
	}

	private static CGameState State()
	{
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) },
			new[] { new CCountry { Tag = new CCountryTag("BOL"), Name = "Bolivia", DefinitionFile = "" } });
		state.Events = new[]
		{
			Event(1, "Easy", "Normal"), Event(2, "Easy Soviets", "Normal Soviets", "Hard Soviets"), Event(3, "OK", "OK"), Event(4, "A", "B"),
		};
		return state;
	}

	private CObserverSetup Setup(IReadOnlyDictionary<int, string>? remembered = null) =>
		new(State(), CHeadlessFile.Parse(File, "test", _warned.Add), remembered, _warned.Add);

	[Fact]
	public void The_events_listed_are_asked_in_order_at_the_mods_answers()
	{
		CObserverSetup setup = Setup();
		Assert.Equal(new[] { 3, 2, 4 }, setup.Rows.Select(row => row.Event.Id));
		Assert.Equal(new[] { 1, 1, 0 }, setup.Rows.Select(row => row.Chosen));
		// The event the game does not have is told of, and nothing else is.
		Assert.Contains("99", Assert.Single(_warned));
	}

	[Fact]
	public void The_answers_are_the_rows_and_the_mods_for_events_not_asked_about()
	{
		CObserverSetup setup = Setup();
		setup.Rows[1].Step(1);
		Dictionary<int, string> answers = setup.Answers().ToDictionary(answer => answer.Key, answer => answer.Value);
		Assert.Equal("Normal", answers[1]);
		Assert.Equal("Hard Soviets", answers[2]);
		// Two options of one name: told by its place.
		Assert.Equal("2", answers[3]);
		Assert.Equal("A", answers[4]);
	}

	[Fact]
	public void A_step_goes_round_the_ends()
	{
		CObserverRow row = Setup().Rows[1];
		row.Step(2);
		Assert.Equal(0, row.Chosen);
		row.Step(-1);
		Assert.Equal(2, row.Chosen);
	}

	[Fact]
	public void Only_what_differs_from_the_mod_is_remembered_and_comes_back_through_the_settings()
	{
		CObserverSetup setup = Setup();
		Assert.Null(setup.ToRemember());
		setup.Rows[1].Step(1);
		string written = CEnhancedSettingsFile.Write(CEnhancedSettings.Default with { ObserverChoices = setup.ToRemember() });
		Assert.Contains("observer_choices = { 2 = \"Hard Soviets\" }\n", written);
		_warned.Clear();
		CObserverSetup again = Setup(CEnhancedSettingsFile.Parse(written, "test", _warned.Add).ObserverChoices);
		Assert.Equal(2, again.Rows[1].Chosen);
		again.Reset();
		Assert.Equal(1, again.Rows[1].Chosen);
		// An option gone with a new version of the mod: the mod's own.
		Assert.Equal(1, Setup(new Dictionary<int, string> { [2] = "Gone" }).Rows[1].Chosen);
	}

	[Fact]
	public void With_nobody_in_a_persons_place_nothing_is_asked()
	{
		var setup = new CObserverSetup(State(), CHeadlessFile.Parse("choices = { 2 }", "test", _warned.Add), null, _warned.Add);
		Assert.Empty(setup.Rows);
	}

	[Fact]
	public void The_files_two_keys_are_read_and_what_is_no_id_reported()
	{
		CHeadlessSetup setup = CHeadlessFile.Parse("watch = GER\nchoices = { 5 no 6 }\nwatch = nowhere\n", "test", _warned.Add);
		Assert.Equal(new CCountryTag("GER"), setup.Watch);
		Assert.Equal(new[] { 5, 6 }, setup.Choices);
		Assert.Equal(2, _warned.Count);
	}
}
