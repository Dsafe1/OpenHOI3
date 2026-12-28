using System.Collections.Generic;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.AiDebug;

/// <summary>Which sectors the AI debugger draws where only the selected units' are asked for (<c>docs/aidebug.md</c>, section 4).</summary>
public static class CAiDebugSectors
{
	/// <summary>
	/// The sectors of the units chosen and of every command under them, in whichever theatre; a division has its corps'.
	/// None where nothing is chosen.
	/// </summary>
	public static List<CAiDebugSector> Of(CAiDebugSnapshot snapshot, IReadOnlyCollection<int> chosen)
	{
		var wanted = new HashSet<int>();
		foreach (int id in chosen)
		{
			wanted.Add(snapshot.Units.TryGetValue(id, out CAiDebugUnit? unit) && unit.Kind == EUnitKind.Division ? unit.ParentId : id);
		}
		var sectors = new List<CAiDebugSector>();
		foreach (CAiDebugTheatre theatre in snapshot.Theatres)
		{
			foreach (CAiDebugSector sector in theatre.Sectors)
			{
				if (IsUnder(sector.Command))
				{
					sectors.Add(sector);
				}
			}
		}
		return sectors;

		bool IsUnder(int id)
		{
			while (id != 0)
			{
				if (wanted.Contains(id))
				{
					return true;
				}
				id = snapshot.Units.TryGetValue(id, out CAiDebugUnit? unit) ? unit.ParentId : 0;
			}
			return false;
		}
	}
}
