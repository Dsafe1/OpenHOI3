using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Modifiers;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the Strategic Effects window's second view says, an enhanced game's: the event modifiers the player's country
/// holds - each one's name, every value of it, and the day it runs out, coloured as that day comes near - and the names
/// of the windows the mod declares for it, the two tabs over the window and the expiry in each row. See
/// <c>docs/mechanics/strategiceffects.md</c>, section 7.
/// </summary>
public static class CEventEffectsText
{
	/// <summary>The mod's window of the two tabs, put into <c>modifier_window</c>.</summary>
	public const string TabsWindowName = "openhoi_modifier_tabs";

	/// <summary>The tab of the triggered modifiers, the window's own view.</summary>
	public const string StrategicTabName = "strategic_tab";

	/// <summary>The tab of the event modifiers.</summary>
	public const string EventTabName = "event_tab";

	/// <summary>The window's heading, put away where the tabs stand in its place.</summary>
	public const string HeadingName = "modifier_label";

	/// <summary>The mod's window put into each row of the event view: the expiry under the name.</summary>
	public const string ExpiryWindowName = "openhoi_modifier_expiry";

	/// <summary>The expiry's first line, the word before the date.</summary>
	public const string ExpiresLabelName = "modifier_expires_label";

	/// <summary>The expiry's last line, the date - or, for a modifier that never runs out, the word that says so.</summary>
	public const string ExpiresDateName = "modifier_expires_date";

	/// <summary>The word before the date, "Expires:".</summary>
	public const string ExpiresKey = "OPENHOI_MODIFIER_EXPIRES";

	/// <summary>What stands in the date's place for a modifier given for ever, "Permanent".</summary>
	public const string PermanentKey = "OPENHOI_MODIFIER_PERMANENT";

	/// <summary>A date within this many days is orange.</summary>
	public const int MonthDays = 30;

	/// <summary>A date within this many days is red.</summary>
	public const int WeekDays = 7;

	private static readonly string[] Months =
	{
		"January", "February", "March", "April", "May", "June",
		"July", "August", "September", "October", "November", "December",
	};

	/// <summary>
	/// The rows: the country's event modifiers, the soonest to run out first and those given for ever last, those that run
	/// out together in the order they were given.
	/// </summary>
	public static List<CTimedModifier> Rows(CCountry country)
	{
		return country.EventModifiers.OrderBy(given => given.IsForEver).ThenBy(given => given.IsForEver ? 0 : given.UntilHour)
			.ToList();
	}

	/// <summary><c>modifier_name</c>: its key, localised.</summary>
	public static string Name(Func<string, string> localise, CTimedModifier given) => localise(given.Modifier.Name);

	/// <summary><c>modifier_effect</c>: every value of it, a line a kind.</summary>
	public static string Effect(Func<string, string> localise, CTimedModifier given) =>
		CModifierText.AllValues(localise, given.Modifier);

	/// <summary>The expiry's first line: "Expires:", or nothing for one given for ever.</summary>
	public static string Label(Func<string, string> localise, CTimedModifier given) =>
		given.IsForEver ? "" : localise(ExpiresKey);

	/// <summary>
	/// The expiry's last line: the day it runs out, "1 January, 1936" as the original writes a day - the day of the hour it
	/// lasts to - or "Permanent" for one given for ever.
	/// </summary>
	public static string Date(Func<string, string> localise, CTimedModifier given)
	{
		if (given.IsForEver)
		{
			return localise(PermanentKey);
		}
		CDate day = CDate.FromDayNumber((int)(given.UntilHour / CGameState.HoursPerDay));
		return string.Format(CultureInfo.InvariantCulture, "{0} {1}, {2}", day.Day,
			localise(Months[Math.Clamp(day.Month, 1, 12) - 1]), day.Year);
	}

	/// <summary>The days left, counted up: a modifier that runs out later today has one.</summary>
	public static long DaysLeft(CGameState state, CTimedModifier given)
	{
		long hours = Math.Max(0, given.UntilHour - state.TotalHours);
		return (hours + CGameState.HoursPerDay - 1) / CGameState.HoursPerDay;
	}

	/// <summary>Red within a week, orange within a month, else neither - and neither for one given for ever.</summary>
	public static EExpiryUrgency Urgency(CGameState state, CTimedModifier given)
	{
		if (given.IsForEver)
		{
			return EExpiryUrgency.None;
		}
		long days = DaysLeft(state, given);
		return days <= WeekDays ? EExpiryUrgency.Week : days <= MonthDays ? EExpiryUrgency.Month : EExpiryUrgency.None;
	}
}
