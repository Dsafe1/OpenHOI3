namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a country lost in a war (<see cref="CWikiRecord.WarLosses"/>): men, a hundred to a strength point, wherever its
/// army's units lost them; its wings' air strength, in thousandths; warships sunk in battle; convoy ships lost to raids.
/// </summary>
public sealed class CWikiLosses
{
	public long Men { get; set; }
	public long Air { get; set; }
	public int Ships { get; set; }
	public int Convoy { get; set; }

	public static CWikiLosses Sum(System.Collections.Generic.IEnumerable<CWikiLosses> all)
	{
		var total = new CWikiLosses();
		foreach (CWikiLosses l in all)
		{
			total.Men += l.Men;
			total.Air += l.Air;
			total.Ships += l.Ships;
			total.Convoy += l.Convoy;
		}
		return total;
	}
}
