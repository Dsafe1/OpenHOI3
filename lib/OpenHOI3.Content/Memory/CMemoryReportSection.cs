using System.Collections.Generic;

namespace OpenHOI3.Content.Memory;

/// <summary>A part of a memory report under a heading of its own (<see cref="CMemoryReport"/>).</summary>
public sealed record CMemoryReportSection(string Title, IReadOnlyList<string> Lines);
