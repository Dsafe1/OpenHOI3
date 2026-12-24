using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the bar over a playback says and lists (<c>docs/replay.md</c>, section 16): that the game is a replay, the
/// country looked through, and the countries that may be looked through instead - those owning land, the ones a
/// person played first, then the rest by name.
/// </summary>
public static class CReplayBarText
{
	public const string TitleKey = "OPENHOI_REPLAY_BAR";
	public const string ChooseKey = "OPENHOI_REPLAY_BAR_CHOOSE";
	public const string ChooseTipKey = "OPENHOI_REPLAY_BAR_CHOOSE_TIP";

	public const string Title = "Replay";
	public const string Choose = "Change country";
	public const string ChooseTip = "Looks on through another country: its screens, its units and what it knows of the map. "
		+ "The game played back is not changed.";

	public const string PreviousKey = "OPENHOI_REPLAY_BAR_PREVIOUS";
	public const string PreviousTipKey = "OPENHOI_REPLAY_BAR_PREVIOUS_TIP";
	public const string NextKey = "OPENHOI_REPLAY_BAR_NEXT";
	public const string NextTipKey = "OPENHOI_REPLAY_BAR_NEXT_TIP";

	public const string Previous = "<<";
	public const string Next = ">>";

	public const string PreviousTip = "Goes back to the save before this point - or, where the replay has run on past a "
		+ "save, to that save: $DATE$ - and stops there. Right click to choose the save; one marked * is loaded at once. "
		+ "The replay stands at save $AT$ of $COUNT$; 0 is its start.";

	public const string NextTip = "Goes on to the next save, $DATE$, and stops there: loaded at once where the game was "
		+ "loaded there as it was played, else run to at the top speed. Right click to choose the save; one marked * is "
		+ "loaded at once. The replay stands at save $AT$ of $COUNT$; 0 is its start.";

	public const string SavesStartKey = "OPENHOI_REPLAY_SAVES_START";
	public const string SavesStart = "the start";

	/// <summary>
	/// A seek button's tooltip with where the playback stands said: <c>$AT$</c> the save it stands at or last passed,
	/// nought for its start, of <c>$COUNT$</c> saves, and <c>$DATE$</c> when the save it goes to stands in the game -
	/// "?" until that is read, or where there is none (docs/replay.md, section 18).
	/// </summary>
	public static string SeekTip(Func<string, string> localise, string tip, int? target, CReplaySeekView view)
	{
		string date = target is { } to && view.Hours is { } hours && hours[to] >= 0 ? When(localise, hours[to]) : "?";
		return tip.Replace("$AT$", view.At.ToString(System.Globalization.CultureInfo.InvariantCulture))
			.Replace("$COUNT$", view.Count.ToString(System.Globalization.CultureInfo.InvariantCulture))
			.Replace("$DATE$", date);
	}

	/// <summary>When a place stands, as the list of saved games writes a save's: "13:00, 1 January, 1936".</summary>
	public static string When(Func<string, string> localise, long hours) => CLobbyText.Date(localise, hours).Trim();

	/// <summary>
	/// A row of the list of saves a right click opens: when the place stands, and the saves that name it - or, for the
	/// first, that it is the start; "?" for a time not read. Marked where the place is loaded at once, not run to.
	/// </summary>
	public static string SaveRow(Func<string, string> localise, CReplaySeekView view, int place)
	{
		(string when, string names) = SaveParts(localise, view, place);
		return (names.Length == 0 ? when : when + " - " + names) + (view.AtOnce(place) ? " *" : "");
	}

	/// <summary>The same in its two parts, for a mod's row that sets them apart.</summary>
	public static (string When, string Names) SaveParts(Func<string, string> localise, CReplaySeekView view, int place)
	{
		string when = view.Hours is { } hours && hours[place] >= 0 ? When(localise, hours[place]) : "?";
		IReadOnlyList<string> named = view.Saves is { } saves ? saves[place] : Array.Empty<string>();
		return (when, place == 0 ? CReplayText.Text(localise, SavesStartKey, SavesStart) : string.Join(", ", named));
	}

	/// <summary>The country looked through as the bar writes it: its flag, where text draws one, and its name.</summary>
	public static string Country(CCountry country) => "@" + country.Tag.Value + " " + country.Name;

	/// <summary>A row of the list: the name, marked where a person played the country.</summary>
	public static string Row(CCountry country, bool played) => played ? country.Name + " *" : country.Name;

	/// <summary>The countries of the list in its order.</summary>
	public static List<CCountry> Countries(CGameState state)
	{
		COwnedCounts owned = COwnedCounts.Of(state);
		return state.Countries.Where(country => owned.Count(country.Tag) > 0 || state.Played.Contains(country.Tag))
			.OrderByDescending(country => state.Played.Contains(country.Tag))
			.ThenBy(country => country.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}
}
