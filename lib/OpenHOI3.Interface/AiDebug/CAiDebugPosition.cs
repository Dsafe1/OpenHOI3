namespace OpenHOI3.Interface.AiDebug;

/// <summary>
/// One of an agent's scored positions as the AI debugger shows it: the province, its score in thousandths, and the line's
/// want, have, standing and cap for it (<c>docs/mechanics/moving.md</c>, sections 3 and 7.3; <c>docs/aidebug.md</c>).
/// </summary>
public sealed record CAiDebugPosition(int Province, long Score, int Want, int Have, int Standing, int Cap);
