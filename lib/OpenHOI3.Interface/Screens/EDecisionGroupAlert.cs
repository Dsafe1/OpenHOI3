namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Where a group of an enhanced game's decision list stands with the "decisions available" alert: every decision in it
/// counts, some do, or none - all quietened (<see cref="CDecisionGroup"/>).
/// </summary>
public enum EDecisionGroupAlert
{
	AllActive,
	Mixed,
	AllQuiet,
}
