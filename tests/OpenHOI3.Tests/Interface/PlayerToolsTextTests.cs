using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The tooltips of the note's boxes (<c>docs/mechanics/buildqueue.md</c>, section 10) and of the button that breaks a
/// unit up (<c>docs/mechanics/unitpanel.md</c>, section 7.2).
/// </summary>
public class PlayerToolsTextTests
{
	private static string Localise(string key) => key switch
	{
		CProductionNoteText.OrderTipKey => "Your own note.",
		CUnitSplitButton.TipKey => "Split into $NUM$ units.",
		CUnitSplitButton.HeadquartersTipKey => "It stays, with $NUM$ units.",
		CUnitSplitButton.NotPossibleKey => "Not a headquarters.",
		_ => key,
	};

	[Fact]
	public void A_box_says_what_it_is_for_and_a_note_too_long_for_it_whole()
	{
		Assert.Equal("Your own note.", CProductionNoteText.Box(Localise, CProductionNoteText.OrderTipKey, "To Malta", fits: true).Text);
		Assert.Equal("To Malta", CProductionNoteText.Box(Localise, CProductionNoteText.OrderTipKey, "To Malta", fits: false).Text);
	}

	[Fact]
	public void A_waiting_units_line_gains_the_note_only_where_the_box_is_too_narrow_for_it()
	{
		var line = new CTooltip { Text = "1. Regiment" };
		Assert.Same(line, CProductionNoteText.DeployLine(line, "To Malta", fits: true));
		Assert.Same(line, CProductionNoteText.DeployLine(line, "", fits: false));
		Assert.Equal("1. Regiment\n\nTo Malta", CProductionNoteText.DeployLine(line, "To Malta", fits: false).Text);
		Assert.Equal("To Malta", CProductionNoteText.DeployLine(CTooltip.Empty, "To Malta", fits: false).Text);
	}

	[Fact]
	public void The_button_counts_the_brigades_and_says_why_it_is_greyed()
	{
		var unit = new CUnit(EUnitKind.Division, new CCountryTag("ENG"));
		var type = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		for (int brigade = 0; brigade < 7; brigade++)
		{
			unit.SubUnits.Add(new CSubUnit(type));
		}
		Assert.Equal("Split into 7 units.", CUnitSplitButton.Tooltip(Localise, unit, enabled: true).Text);
		Assert.Equal("Split into 7 units.\n\nNot a headquarters.", CUnitSplitButton.Tooltip(Localise, unit, enabled: false).Text);
	}
}
