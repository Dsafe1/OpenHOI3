using System;

namespace OpenHOI3.Content.MapEdit;

/// <summary>A file a save is to write.</summary>
/// <param name="Source">The file it was read from, or where a new one goes.</param>
/// <param name="Read">What marks the contents that were read; null for a file there must not be yet.</param>
/// <param name="Now">What it is to hold; null to take it away.</param>
/// <param name="Kept">Done once it is written.</param>
internal sealed record CPendingFile(string Source, byte[]? Read, byte[]? Now, Action Kept);
