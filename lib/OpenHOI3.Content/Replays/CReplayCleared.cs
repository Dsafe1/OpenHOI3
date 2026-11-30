namespace OpenHOI3.Content.Replays;

/// <summary>What clearing the recordings no save leads to took away: how many, and how many bytes their files held.</summary>
public sealed record CReplayCleared(int Recordings, long Bytes);
