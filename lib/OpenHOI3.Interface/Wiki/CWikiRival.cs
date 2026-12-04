namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Another commander, unit or country met in battle, from one subject's side (<see cref="CWikiRivals"/>): the battles they
/// stood in opposing camps of, and those the subject's camp won and lost; or, for a comrade, the battles fought in one camp.
/// </summary>
public sealed record CWikiRival(string Id, int Met, int Won, int Lost);
