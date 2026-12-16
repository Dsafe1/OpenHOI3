using System.Collections.Generic;

namespace OpenHOI3.Content.MapEdit;

/// <summary>What a save of the map editor did.</summary>
/// <param name="Files">The files written, whole paths.</param>
/// <param name="Problem">Why it was not done, or not wholly; null where it was.</param>
public sealed record CSaveResult(IReadOnlyList<string> Files, string? Problem);
