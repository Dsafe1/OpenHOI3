using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// What the AI keeps of a command's stretch of the front under the choice <c>front_sectors</c>
/// (<c>docs/mechanics/sectors.md</c>, sections 3, 4 and 7): saved, since later moves hang on it.
/// </summary>
public sealed class CSector
{
	/// <summary>
	/// The positions of a command with none below it, by number; empty for one with commands below, whose sector is theirs
	/// together.
	/// </summary>
	public List<int> Provinces { get; set; } = new();

	/// <summary>The day the command's sector was last cut among the commands under it, or 0 for never.</summary>
	public int CutDay { get; set; }
}
