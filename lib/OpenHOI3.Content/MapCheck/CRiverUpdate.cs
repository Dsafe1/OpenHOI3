using System.Collections.Generic;

namespace OpenHOI3.Content.MapCheck;

/// <summary>What a change of the map did to its rivers and borders.</summary>
/// <param name="Provinces">Whose findings may be others now.</param>
public sealed record CRiverUpdate(IReadOnlySet<int> Provinces, IReadOnlyList<CCrossingChange> Changes)
{
	public static readonly CRiverUpdate None = new(new HashSet<int>(), System.Array.Empty<CCrossingChange>());
}
