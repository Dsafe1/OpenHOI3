using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Events;

/// <summary>
/// An event an effect ordered for a later day in an enhanced game: which, the scope it fires in - with FROM and its state
/// of chance as they were when it was ordered - and the hour it is due. <c>docs/mechanics/events.md</c>, section 14.
/// </summary>
public sealed record CDelayedEvent(CEvent Event, CEventScope Scope, long DueHour);
