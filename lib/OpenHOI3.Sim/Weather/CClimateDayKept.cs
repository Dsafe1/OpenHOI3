namespace OpenHOI3.Sim.Weather;

/// <summary>
/// A province's <see cref="CClimateDay"/> as it was last worked out, and by whom and when: good while both are still those
/// of the table that asks (<see cref="CClimateDays"/>).
/// </summary>
internal sealed class CClimateDayKept
{
	public CClimateDays? By;
	public int Making;
	public CClimateDay Day;
}
