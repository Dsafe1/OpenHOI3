namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// How a campaign's result is judged (<see cref="CWikiCampaignResult"/>): not at all, the record unable to tell; still being
/// fought; closed by its land's country surrendering; one side having gained clearly more of the ground fought over; or
/// neither.
/// </summary>
public enum EWikiCampaignResult
{
	Unknown,
	Ongoing,
	Surrendered,
	Gained,
	Inconclusive,
}
