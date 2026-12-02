namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// What a country lost in a war (<see cref="CPediaRecord.WarLosses"/>): men, a hundred to a strength point, wherever its
/// army's units lost them; its wings' air strength, in thousandths; warships sunk in battle; convoy ships lost to raids.
/// </summary>
public sealed class CPediaLosses
{
	public long Men { get; set; }
	public long Air { get; set; }
	public int Ships { get; set; }
	public int Convoy { get; set; }

	public static CPediaLosses Sum(System.Collections.Generic.IEnumerable<CPediaLosses> all)
	{
		var total = new CPediaLosses();
		foreach (CPediaLosses l in all)
		{
			total.Men += l.Men;
			total.Air += l.Air;
			total.Ships += l.Ships;
			total.Convoy += l.Convoy;
		}
		return total;
	}
}
