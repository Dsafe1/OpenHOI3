using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The tick "Auto renew": what is taken off the research queue as levels are finished with it off, and what is not,
/// against <c>docs/mechanics/technologyscreen.md</c>, section 6.1. The days are the research's own.
/// </summary>
public class AutoRenewTests
{
	/// <summary>A hundred short of a whole level, which any day's leadership finishes.</summary>
	private static readonly CFixed15 Nearly = new(32768 - 100);

	private readonly CCountry _player = new() { Tag = new CCountryTag("GER"), Name = "GER", DefinitionFile = "", Capital = 1 };
	private readonly CCountry _other = new() { Tag = new CCountryTag("ITA"), Name = "ITA", DefinitionFile = "", Capital = 1 };
	private readonly CAutoRenew _renewals = new();
	private readonly CGameState _state;

	public AutoRenewTests()
	{
		_state = new CGameState(new CDate(1936, 1, 1), Array.Empty<CProvince>(), new[] { _player, _other },
			Array.Empty<CBuilding>(), technologies: new[] { Technology("arms", 9), Technology("guns", 9), Technology("once", 1), Technology("last", 2) });
		_state.Played.Add(_player.Tag);
		_state.PactMessaged += message =>
		{
			if (CAutoRenew.Tells(message, _player.Tag))
			{
				_renewals.Hear(message);
			}
		};
	}

	private static CTechnology Technology(string name, int levels) => new(name, levels, new CModifier(name))
	{
		Difficulty = 0, StartYear = 1918, FirstOffset = 1932, AdditionalOffset = levels > 1 ? 2 : 0, OnCompletion = "theory",
	};

	private void Queue(CCountry country, params string[] technologies)
	{
		country.ResearchQueue.Clear();
		country.ResearchQueue.AddRange(technologies);
	}

	private void Day(CCountry country) => CResearch.RunDaily(_state, country, new CFixed15(32768 * 10));

	/// <summary>The hour over: the orders due, given and run.</summary>
	private int HourOver(bool renews)
	{
		IReadOnlyList<CCommand> due = _renewals.Due(_state, _player, renews);
		foreach (CCommand command in due)
		{
			Assert.True(command.MayExecute(_state));
			command.Execute(_state);
		}
		return due.Count;
	}

	[Fact]
	public void TickedTheNextLevelStaysAtTheEnd()
	{
		Queue(_player, "arms", "guns");
		_player.ResearchProgress["arms"] = Nearly;
		Day(_player);

		Assert.Equal(0, HourOver(renews: true));
		Assert.Equal(new[] { "guns", "arms" }, _player.ResearchQueue);
		// Ticked off afterwards, what was renewed before stays.
		Assert.Equal(0, HourOver(renews: false));
		Assert.Equal(new[] { "guns", "arms" }, _player.ResearchQueue);
	}

	[Fact]
	public void UntickedTheRenewedLevelIsTakenOffAndItsProgressKept()
	{
		Queue(_player, "arms", "guns");
		_player.ResearchProgress["arms"] = Nearly;
		Day(_player);
		CFixed15 over = _player.ResearchProgress["arms"];
		Assert.True(over.Raw > 0);

		Assert.Equal(1, HourOver(renews: false));
		Assert.Equal(new[] { "guns" }, _player.ResearchQueue);
		Assert.Equal(1, _player.TechnologyLevels["arms"]);
		Assert.Equal(over, _player.ResearchProgress["arms"]);
	}

	[Fact]
	public void SeveralFinishedOnOneDayAllGo()
	{
		Queue(_player, "arms", "last", "guns");
		_player.ResearchProgress["arms"] = Nearly;
		_player.ResearchProgress["guns"] = Nearly;
		Day(_player);

		Assert.Equal(2, HourOver(renews: false));
		Assert.Equal(new[] { "last" }, _player.ResearchQueue);
	}

	[Fact]
	public void ALevelQueuedByHandStaysUntilItIsFinishedItself()
	{
		Queue(_player, "arms", "guns");
		_player.ResearchProgress["arms"] = Nearly;
		Day(_player);
		HourOver(renews: false);

		_player.ResearchQueue.Add("arms");
		_player.ResearchProgress["arms"] = CFixed15.Zero;
		_player.ResearchProgress["guns"] = Nearly;
		Day(_player);
		Assert.Equal(1, HourOver(renews: false));
		Assert.Equal(new[] { "arms" }, _player.ResearchQueue);

		_player.ResearchProgress["arms"] = Nearly;
		Day(_player);
		Assert.Equal(1, HourOver(renews: false));
		Assert.Empty(_player.ResearchQueue);
		Assert.Equal(2, _player.TechnologyLevels["arms"]);
	}

	[Fact]
	public void NothingIsOrderedWhereNothingWentBackOn()
	{
		_player.TechnologyLevels["last"] = 1;
		Queue(_player, "once", "last");
		_player.ResearchProgress["once"] = Nearly;
		_player.ResearchProgress["last"] = Nearly;
		Day(_player);

		Assert.Empty(_player.ResearchQueue);
		Assert.Equal(0, HourOver(renews: false));
	}

	[Fact]
	public void AnotherCountrysLevelIsNoneOfThePlayers()
	{
		_state.Played.Add(_other.Tag);                   // another player's, in a game between machines
		Queue(_player, "arms");
		Queue(_other, "arms");
		_other.ResearchProgress["arms"] = Nearly;
		Day(_other);

		Assert.Equal(0, HourOver(renews: false));
		Assert.Equal(new[] { "arms" }, _player.ResearchQueue);
		Assert.Equal(new[] { "arms" }, _other.ResearchQueue);
	}

	[Theory]
	[InlineData(1)]
	[InlineData(2)]
	[InlineData(3)]
	public void WithThePageOrAPartOfItTheAisTheTickDoesNothing(int technology)
	{
		new CSetAutomationCommand(_player.Tag, EAutomation.Technology, technology).Execute(_state);
		Assert.True(CAutoRenew.LeftToAi(_state, _player.Tag));
		Queue(_player, "arms");
		_player.ResearchProgress["arms"] = Nearly;
		Day(_player);

		Assert.Equal(0, HourOver(renews: false));
	}

	[Fact]
	public void TheChoiceIsKeptInTheSettingsAndIsOnUntilThePlayerSaysOtherwise()
	{
		var problems = new List<string>();
		Assert.True(CEnhancedSettings.Default.AutoRenewResearch);
		Assert.True(CEnhancedSettingsFile.Parse("right_drag = no\n", "test", problems.Add).AutoRenewResearch);
		string text = CEnhancedSettingsFile.Write(CEnhancedSettings.Default with { AutoRenewResearch = false });
		Assert.Contains("auto_renew_research = no\n", text);
		Assert.False(CEnhancedSettingsFile.Parse(text, "test", problems.Add).AutoRenewResearch);
		Assert.Empty(problems);
	}
}
