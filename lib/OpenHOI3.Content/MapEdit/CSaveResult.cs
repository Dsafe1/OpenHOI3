using System.Collections.Generic;

namespace OpenHOI3.Content.MapEdit;

/// <summary>What a save of the map editor did.</summary>
/// <param name="Files">The files written, whole paths.</param>
/// <param name="Problem">Why it was not done, or not wholly; null where it was.</param>
/// <param name="Reads">Whether the map has to be read again before anything more is changed: provinces were made or done away with.</param>
public sealed record CSaveResult(IReadOnlyList<string> Files, string? Problem, bool Reads = false);
