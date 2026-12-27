using OpenHOI3.Sim.Combat;

namespace OpenHOI3.Sim.Units;

/// <summary>A stored ship hit in a port strike, with its strength before the first hit and after the last.</summary>
public sealed class CDepotRaidHit
{
	public CDepotRaidHit(CSubUnit ship, CFixedPoint before)
	{
		Ship = ship;
		Before = before;
		After = before;
	}

	public CSubUnit Ship { get; }

	public CFixedPoint Before { get; }

	public CFixedPoint After { get; set; }

	public bool IsSunk => After < CNavalLosses.LeastStrengthAfloat;
}
