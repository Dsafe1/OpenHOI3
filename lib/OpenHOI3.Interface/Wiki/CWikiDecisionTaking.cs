using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A decision taken, as the record tells it (<c>decision</c>): the hour, the country that took it (its tag, empty for none)
/// and who took it - the AI, a person, or not known where the record did not keep it.
/// </summary>
public sealed record CWikiDecisionTaking(long Hour, string Country, EDecisionTaker By);
