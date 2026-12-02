namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// What a country lost in a war (<see cref="CPediaRecord.WarLosses"/>): men in its land battles, a hundred to a strength
/// point; air strength in air battles and in bombing, in thousandths; warships sunk in battle; convoy ships lost to raids.
/// </summary>
public sealed class CPediaLosses
{
	public long Men { get; set; }
	public long Air { get; set; }
	public long Bombing { get; set; }
	public int Ships { get; set; }
	public int Convoy { get; set; }

	public static CPediaLosses Sum(System.Collections.Generic.IEnumerable<CPediaLosses> all)
	{
		var total = new CPediaLosses();
		foreach (CPediaLosses l in all)
		{
			total.Men += l.Men;
			total.Air += l.Air;
			total.Bombing += l.Bombing;
			total.Ships += l.Ships;
			total.Convoy += l.Convoy;
		}
		return total;
	}
}
