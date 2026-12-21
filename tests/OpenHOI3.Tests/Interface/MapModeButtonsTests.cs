using OpenHOI3.Interface.Map;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Tests.Interface;

/// <summary>The sixteen map mode buttons by the minimap, against <c>docs/mechanics/minimap.md</c>, section 4.</summary>
public class MapModeButtonsTests
{
	[Fact]
	public void Only_the_supply_modes_button_is_ever_greyed_and_only_in_the_Arcade_game_mode()
	{
		var normal = new CGamePlaySettings();
		var arcade = new CGamePlaySettings { GameMode = CGamePlaySettings.ArcadeMode };
		for (int button = 1; button <= CMapModeButtons.Count; button++)
		{
			Assert.False(CMapModeButtons.IsGreyed(button, normal));
			Assert.Equal(button == 8, CMapModeButtons.IsGreyed(button, arcade));
		}
		Assert.Equal("mapmode_8", CMapModeButtons.Name(CMapModeButtons.Supply));
	}
}
