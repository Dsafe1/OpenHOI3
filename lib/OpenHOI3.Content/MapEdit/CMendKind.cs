using System.Collections.Generic;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.MapEdit;

/// <summary>The provinces painted too cold or too warm whose history files name one terrain: what Mend takes on at a time (<c>docs/mapeditor.md</c>, section 2).</summary>
/// <param name="Wanted">The terrain their history files name.</param>
/// <param name="Provinces">In the order of their numbers.</param>
/// <param name="HasColour">Whether a palette number stands for it, so that it can be painted as what it is.</param>
/// <param name="Spare">Where none does, a number painted nowhere it could have, or null where there is none left.</param>
/// <param name="Look">Where none does, the number whose picture it would best be drawn with: what is painted there now, where that is of its kind.</param>
public sealed record CMendKind(CTerrain Wanted, IReadOnlyList<int> Provinces, bool HasColour, byte? Spare, byte Look);
