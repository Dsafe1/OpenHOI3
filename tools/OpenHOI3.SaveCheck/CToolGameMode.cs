using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim.Settings;

/// <summary>
/// The game mode a trial makes its new game in: <c>arcade</c> among a command's arguments makes it in the Arcade game
/// mode, as the lobby's Game Mode row sets it before Play - so that its two days before the first hour are run in it
/// (<c>docs/mechanics/supply.md</c>, section 19). A save keeps its own mode.
/// </summary>
internal static class CToolGameMode
{
	public const string ArcadeSwitch = "arcade";

	/// <summary>The mode the arguments ask for: Arcade with the switch, else Normal.</summary>
	public static int Of(IEnumerable<string> args) => args.Contains(ArcadeSwitch) ? CGamePlaySettings.ArcadeMode : 0;

	/// <summary>
	/// The mode a save was played in, its <c>gameplaysettings</c>' second figure - for a check that sets a new game beside
	/// a save, which has to make its game in the save's mode or measures one game against another.
	/// </summary>
	public static int OfSave(ClausewitzNode save)
	{
		List<ClausewitzNode>? options = save.Get("gameplaysettings")?.Get("setgameplayoptions")?.Children;
		return options is { Count: > 1 } && int.TryParse(options[1].Value, out int mode) ? mode : 0;
	}
}
