using System.Collections.Generic;

namespace OpenHOI3.Content.MapCheck;

/// <summary>A river as it is followed from its source, every pixel of it.</summary>
/// <param name="Places">Its pixels from the source on, <c>y * width + x</c>; the junction it ends at is the last of them.</param>
/// <param name="Into">The place beyond the junction, where the other river is; -1 with none.</param>
public sealed record CRiverCourse(IReadOnlyList<int> Places, ERiverEnd End, int Into);
