using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// An event fired, as the record tells it (<c>event</c>), with its answer where the record has one (<c>event_answer</c>):
/// the hour, the country it fired for (its tag, empty for none) and the province it named (0 for none); the option chosen,
/// by its place in the event's list (-1 for no answer), the hour it was answered and who answered.
/// </summary>
public sealed record CWikiEventFiring(long Hour, string Country, int Province, int Option, long Answered, EEventAnswerer By);
