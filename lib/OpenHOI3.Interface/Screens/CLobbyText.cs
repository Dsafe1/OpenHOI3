using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Messages;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the lobby's rows and its country panel say, as the original writes them. See <c>docs/mechanics/frontend.md</c>,
/// section 3; <c>reversing/findings/FINDINGS-frontend.md</c>, B.2 to B.6.
/// </summary>
public static class CLobbyText
{
	/// <summary>The name a loaded save goes by in the year label: SAVED_GAMES, "Saved Game".</summary>
	public const string SavedGameKey = "SAVED_GAMES";

	/// <summary>
	/// The tooltip of the main menu's "Buy Bonus Items" button, greyed - ours: the original's opens the GamersGate store,
	/// which OpenHOI3 does not reach.
	/// </summary>
	public const string StoreNotOffered =
		"Buying bonus items is not offered: OpenHOI3 opens no store. What is installed, a DLC's content among it, is read as it is.";

	/// <summary>
	/// The tooltip of the lobby's Scenarios tab, greyed - ours, the original having no such text: the historical starts alone
	/// are offered (<c>docs/compatibility.md</c>, entries 1 and 17).
	/// </summary>
	public const string ScenariosNotOffered =
		"Scenarios are not offered: OpenHOI3 plays the historical starts, the bookmarks of Historical Start.";

	/// <summary>The tooltip of the lobby's Custom Games tab, greyed - ours, as <see cref="ScenariosNotOffered"/>.</summary>
	public const string CustomGamesNotOffered =
		"Custom games are not offered: OpenHOI3 plays the historical starts, the bookmarks of Historical Start.";

	/// <summary>
	/// The mod's window beside the Saved Games tab, with the button that opens the player's folder of saves - ours, the
	/// original having none (<c>docs/mechanics/frontend.md</c>, section 3). Shown while that tab is; with none declared
	/// there is no button.
	/// </summary>
	public const string SaveFolderWindowName = "openhoi_lobby_save_folder";

	/// <summary>The button of <see cref="SaveFolderWindowName"/>.</summary>
	public const string SaveFolderButtonName = "open_save_folder";

	/// <summary>A box to type in there, where the mod's window has one: the list keeps the saves whose name holds what is typed.</summary>
	public const string SaveSearchName = "search_text";

	public const string SaveFolderKey = "OPENHOI_OPEN_SAVE_FOLDER";
	public const string SaveFolderTipKey = "OPENHOI_OPEN_SAVE_FOLDER_TIP";
	public const string SaveFolder = "Open folder";
	public const string SaveFolderTip = "Opens the folder your saved games are kept in: $FOLDER$";

	/// <summary>The button's text: the mod's, or the words in its place.</summary>
	public static string SaveFolderText(Func<string, string> localise) => CReplayText.Text(localise, SaveFolderKey, SaveFolder);

	/// <summary>The button's tooltip: the mod's text, or the words in its place, with the folder put in.</summary>
	public static string SaveFolderTooltip(Func<string, string> localise, string folder)
	{
		return CReplayText.Text(localise, SaveFolderTipKey, SaveFolderTip).Replace("$FOLDER$", folder);
	}

	/// <summary>
	/// The mod's window laid in a row of the Saved Games list whose save is an earlier version's, which the mod's
	/// <c>.mod</c> file says it loads - ours (<c>docs/mechanics/frontend.md</c>, section 3). With none declared such a row
	/// is listed all the same, unmarked.
	/// </summary>
	public const string SaveCompatWindowName = "openhoi_lobby_save_compat";

	/// <summary>The element of <see cref="SaveCompatWindowName"/> that carries the tooltip: an icon, or a button.</summary>
	public const string SaveCompatMarkName = "save_compat";

	public const string SaveCompatTipKey = "OPENHOI_SAVE_COMPAT_TIP";
	public const string SaveCompatTip =
		"Saved with $VERSION$. This version declares it can load that version's saves; a game saved from it is kept with this version's saves.";

	/// <summary>The mark's tooltip: the mod's text, or the words in its place, with the earlier version's folder put in.</summary>
	public static string SaveCompatTooltip(Func<string, string> localise, string userDir)
	{
		return CReplayText.Text(localise, SaveCompatTipKey, SaveCompatTip).Replace("$VERSION$", userDir);
	}

	private static readonly string[] Months =
	{
		"January", "February", "March", "April", "May", "June",
		"July", "August", "September", "October", "November", "December",
	};

	/// <summary>
	/// The day alone, with no hour and no space first: "16 July, 1941" - ours, for the main menu's section that continues
	/// the newest save, slim in the room beside the entries (frontendlook.md, section 4.5).
	/// </summary>
	public static string Day(Func<string, string> localise, long hours)
	{
		string dated = Date(localise, hours);
		return dated[(dated.IndexOf(',', StringComparison.Ordinal) + 1)..].Trim();
	}

	/// <summary>A row's date: " 13:00, 1 January, 1936", a space first.</summary>
	public static string Date(Func<string, string> localise, long hours)
	{
		long at = Math.Max(hours, 0);
		return CMessageText.Date(localise, CDate.FromDayNumber((int)(at / CGameState.HoursPerDay)), (int)(at % CGameState.HoursPerDay));
	}

	/// <summary>WORLD_YEAR: "§Y$NAME$§W, $DAY$ of $MONTH$, $YEAR$" - the start's name or "Saved Game", and the world's date.</summary>
	public static string YearLabel(Func<string, string> localise, string name, CDate date)
	{
		return CTextTemplate.Fill(localise("WORLD_YEAR"), ("NAME", name),
			("DAY", date.Day.ToString(CultureInfo.InvariantCulture)), ("MONTH", localise(Months[Math.Clamp(date.Month, 1, 12) - 1])),
			("YEAR", date.Year.ToString(CultureInfo.InvariantCulture)));
	}

	/// <summary>ATWAR "At War." where the country is on a side of any war, else ATPEACE "At Peace."; its enemies are not named.</summary>
	public static string Wars(Func<string, string> localise, CGameState state, CCountry country)
	{
		bool atWar = state.Wars.Any(war => war.Attackers.Contains(country.Tag) || war.Defenders.Contains(country.Tag));
		return localise(atWar ? "ATWAR" : "ATPEACE");
	}

	/// <summary>The form of government's name, which the panel's <c>selected_fog</c> shows.</summary>
	public static string Government(Func<string, string> localise, CCountry country)
	{
		return country.GovernmentType.Length > 0 ? localise(country.GovernmentType) : "";
	}

	/// <summary>The name of who holds the head of state's post, or nothing.</summary>
	public static string HeadOfState(CCountry country)
	{
		return country.Government.TryGetValue(HeadOfStatePost, out CMinister? head) ? head.Name : "";
	}

	public const string HeadOfStatePost = "head_of_state";

	/// <summary>
	/// The country whose flag a players' box row's shield shows while its player has chosen none: the first declared, the
	/// rebels in every install - the skull. The original gives the shield no country, and its draw takes no country as the
	/// first of the flags (<c>docs/mechanics/frontend.md</c>, section 9; <c>reversing/findings/FINDINGS-multiplayerlobby.md</c>,
	/// section 1). Null in a world of no countries.
	/// </summary>
	public static CCountry? UnchosenShield(CGameState state)
	{
		return state.Countries.Count > 0 ? state.Countries[0] : null;
	}

	/// <summary>Whether a country may be played: it owns a province. The rebels and a country of no land may not.</summary>
	public static bool MayPlay(CGameState state, CCountry country)
	{
		return COwnedCounts.Of(state).Count(country.Tag) > 0;
	}

	/// <summary>
	/// The first line of Play's tooltip in a game between machines of fewer than two players: MP_FEW_PLAYERS, said ahead of
	/// every reason though the number of players keeps nothing from starting - Play works all the same
	/// (<c>docs/mechanics/frontend.md</c>, section 9). Null in a game of one, or of two or more.
	/// </summary>
	public static string? FewPlayers(Func<string, string> localise, bool betweenMachines, int players)
	{
		return betweenMachines && players < 2 ? localise("MP_FEW_PLAYERS") : null;
	}

	/// <summary>
	/// Why the players of a game between machines keep Play from being pressed, or null where none does: the players
	/// taken in turn, the host first, the first with no country giving NOT_SELECT and the first whose country owns no
	/// province - or is not in the world - NOT_EXIST with its name, whichever comes first
	/// (<c>docs/mechanics/frontend.md</c>, section 9). A choice is never refused: a player left on a country of no land, as
	/// when the host chooses another bookmark, holds the start until it chooses again.
	/// </summary>
	public static string? WhyNotPlayers(Func<string, string> localise, CGameState state, IEnumerable<CCountryTag?> countries)
	{
		foreach (CCountryTag? tag in countries)
		{
			if (tag is not { } chosen)
			{
				return localise("NOT_SELECT");
			}
			CCountry? country = state.Country(chosen);
			if (country is null || !MayPlay(state, country))
			{
				return CTextTemplate.Fill(localise("NOT_EXIST"), ("TAG", country?.Name ?? chosen.Value));
			}
		}
		return null;
	}

	/// <summary>
	/// Why Play may not be pressed, the first that fails, or null where it may: NOT_SELECT with no country, NOT_EXIST with
	/// one owning no land, then on the saved games' tab CANT_START_REASON_SELECT_SAVE_GAME with no save loaded, and on the
	/// start's tab CANT_START_REASON_SELECT_BOOKMARK with one loaded or with no bookmark chosen - as after a save is let go for
	/// the start (<c>docs/mechanics/bookmarks.md</c>, section 2).
	/// </summary>
	public static string? WhyNotPlay(Func<string, string> localise, CGameState state, CCountry? chosen, bool savesShown,
		bool saveLoaded, bool bookmarkChosen = true)
	{
		if (chosen is null)
		{
			return localise("NOT_SELECT");
		}
		if (!MayPlay(state, chosen))
		{
			return CTextTemplate.Fill(localise("NOT_EXIST"), ("TAG", chosen.Name));
		}
		return WhyNotStart(localise, savesShown, saveLoaded, bookmarkChosen);
	}

	/// <summary>Why no game may be started whoever plays it - an observer game, which nobody does - or null where one may.</summary>
	public static string? WhyNotStart(Func<string, string> localise, bool savesShown, bool saveLoaded, bool bookmarkChosen)
	{
		if (savesShown && !saveLoaded)
		{
			return localise("CANT_START_REASON_SELECT_SAVE_GAME");
		}
		if (!savesShown && (saveLoaded || !bookmarkChosen))
		{
			return localise("CANT_START_REASON_SELECT_BOOKMARK");
		}
		return null;
	}
}
