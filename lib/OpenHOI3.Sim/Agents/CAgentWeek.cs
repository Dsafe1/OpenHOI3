namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The original's week for the AI's agents: the one hour in seven days at which each agent's area is set again
/// (<c>docs/mechanics/agents.md</c>, section 3, step 1). Kept in one place because more than the agents ask it: the
/// enhanced mode's choice <c>stranded_land_blocks</c> looks at its blocks in the same hour
/// (<c>docs/mechanics/war.md</c>, section 11), and is said to - so a reading that moves the agents' hour moves both.
/// </summary>
public static class CAgentWeek
{
	/// <summary>
	/// Whether this is the week's hour: hour 1 of a day of the year divisible by 7, counted from nought on 1 January -
	/// so the last week of a year is a day or two long, 31 December being the 364th day. Of the date alone, so the same
	/// after a load.
	/// </summary>
	public static bool IsWeeklyHour(CGameState state)
	{
		CDate date = state.Date;
		int dayOfYear = date.DayNumber - new CDate(date.Year, 1, 1).DayNumber;
		return state.TotalHours % CGameState.HoursPerDay == 1 && dayOfYear % 7 == 0;
	}
}
