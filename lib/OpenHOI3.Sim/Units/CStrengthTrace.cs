namespace OpenHOI3.Sim.Units;

/// <summary>
/// Tells the playthrough record (<c>docs/mechanics/playthrough.md</c>) of strength a brigade, ship or air wing lost and why, at each place strength is taken off one.
/// Changes nothing; a ship sunk or a brigade lost whole is not told here, the game's own lists saying it.
/// </summary>
public static class CStrengthTrace
{
	/// <summary>Strength lost, in thousandths; nothing where none was.</summary>
	public static void Lost(CGameState state, CSubUnit subUnit, long strength, ELossCause cause)
	{
		if (strength > 0)
		{
			state.Playthrough.StrengthLost(state, subUnit, strength, cause);
		}
	}
}
