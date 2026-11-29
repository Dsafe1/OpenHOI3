using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Ai;

/// <summary>
/// One record of <see cref="CAlliedObjectives"/>: a province, and the countries of it - who asked, in the asked
/// country's list; whom, in the asker's - in the order they came. A record may hold none: the original's taking back
/// keeps an emptied record on the asked country's side (<c>docs/mechanics/provinceview.md</c>, section 6).
/// </summary>
public sealed record CAlliedObjective(int Province, IReadOnlyList<CCountryTag> Countries);
