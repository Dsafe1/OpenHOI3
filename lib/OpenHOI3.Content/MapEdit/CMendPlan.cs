using System.Collections.Generic;

namespace OpenHOI3.Content.MapEdit;

/// <summary>What Mend proposes: nothing is painted until it is taken.</summary>
public sealed record CMendPlan(CMendKind Kind, IReadOnlyList<CMendedProvince> Provinces, IReadOnlyList<CPaintedPixel> Pixels);
