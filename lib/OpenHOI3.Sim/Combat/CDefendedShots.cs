using System.Collections.Generic;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// The shots a wing or a ship can still meet with its defence in an hour, under an enhanced game's fixes
/// <c>air_defence_counts</c> and <c>sea_defence_counts</c>: as a unit on land meets as many shots as its defence is
/// whole, each of them avoided at the better chance. See <c>docs/mechanics/aircombat.md</c>, section 8, and
/// <c>docs/mechanics/navalcombat.md</c>, section 5.
/// </summary>
public static class CDefendedShots
{
	/// <summary>
	/// Whether a target can still meet a shot with its defence this hour, and the shot spent where it can:
	/// <paramref name="defence"/> is its figure of defence by what the hour made of its defence, the whole part so many
	/// shots and the rest a chance in a hundred of one more, judged by <paramref name="spare"/> - the roll the original
	/// makes for each shot and reads nowhere, so a fix draws nothing more. <paramref name="met"/> counts what each
	/// target has met of the side's hour of shooting.
	/// </summary>
	public static bool Meets(CSubUnit target, long defence, Dictionary<CSubUnit, long> met, int spare)
	{
		long slots = defence / CFixedPoint.Scale;
		if ((spare & int.MaxValue) % 100 < defence % CFixedPoint.Scale * 100 / CFixedPoint.Scale)
		{
			slots++;
		}
		long used = met.TryGetValue(target, out long before) ? before : 0;
		if (slots <= used)
		{
			return false;
		}
		met[target] = used + 1;
		return true;
	}
}
