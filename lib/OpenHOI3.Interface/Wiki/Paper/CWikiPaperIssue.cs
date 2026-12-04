using System.Globalization;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki.Paper;

/// <summary>
/// An issue of a country's weekly paper (<c>docs/mechanics/wiki.md</c>, section 4.2): its country and the day it is dated,
/// which closes the seven days it covers. Issues fall every seventh day of the game's calendar, counted from 4 January
/// 1936, the same days in every playthrough; the game's years have no leap day, so the days are named by date alone,
/// never by a weekday.
/// </summary>
public readonly record struct CWikiPaperIssue(string Tag, int Day)
{
	/// <summary>A day an issue is dated: 4 January 1936, and every seventh day before and after it.</summary>
	public static readonly int Anchor = new CDate(1936, 1, 4).DayNumber;

	public const int DaysCovered = 7;

	/// <summary>The day of the first issue dated on or after a day: the issue that covers it.</summary>
	public static int Covering(int day) => day + Mod(Anchor - day, DaysCovered);

	private static int Mod(int a, int b) => ((a % b) + b) % b;

	public CDate Date => CDate.FromDayNumber(Day);

	/// <summary>The first hour of the seven days it covers.</summary>
	public long From => (long)(Day - DaysCovered + 1) * CGameState.HoursPerDay;

	/// <summary>The hour after the last it covers: the first of the day after its date.</summary>
	public long To => (long)(Day + 1) * CGameState.HoursPerDay;

	public CWikiPaperIssue Previous => this with { Day = Day - DaysCovered };

	public CWikiPaperIssue Next => this with { Day = Day + DaysCovered };

	/// <summary>Its address: <c>wiki://paper/GER/1940-05-18</c>.</summary>
	public CWikiAddress Address => new(EWikiKind.Paper, $"{Tag}/{Write(Date)}");

	/// <summary>A day as an address writes it: 1940-05-18.</summary>
	public static string Write(CDate date) =>
		string.Create(CultureInfo.InvariantCulture, $"{date.Year:D4}-{date.Month:D2}-{date.Day:D2}");

	/// <summary>A day as an address gives it - 1940-05-18, or 1940.5.18 as the game writes one - or false.</summary>
	public static bool TryRead(string text, out CDate date)
	{
		date = CDate.Zero;
		string[] parts = text.Trim().Split('-', '.');
		if (parts.Length != 3 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int year)
			|| !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int month)
			|| !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int day))
		{
			return false;
		}
		date = new CDate(year, month, day);
		// The game's calendar has no 29 February, and no month of more than its days.
		return month is >= 1 and <= 12 && day >= 1 && CDate.FromDayNumber(date.DayNumber) == date;
	}
}
