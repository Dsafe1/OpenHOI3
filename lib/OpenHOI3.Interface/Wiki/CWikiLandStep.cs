using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country coming into land from none, or losing the last of it (<see cref="CWikiCountryLand"/>): the hour, which, the
/// <c>province_owner</c> row that did it, how (<see cref="ESettlement"/>) and the other country - the one the land came
/// from for a gain, the one it went to for a loss (empty where the record names none).
/// </summary>
public sealed record CWikiLandStep(long Hour, bool Gained, int Row, ESettlement How, string Other);
