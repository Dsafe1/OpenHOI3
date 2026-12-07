namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a country lost in a war (<see cref="CWikiRecord.WarLosses"/>): men, a hundred to a strength point, wherever its
/// army's units lost them; its wings' air strength, in thousandths; warships sunk in battle; convoy ships lost to raids.
/// </summary>
public sealed class CWikiLosses
{
	/// <summary>
	/// Its army's units' strength lost on land, in thousandths: what the men are worked out from, the losses of every row
	/// summed exact and rounded once (<see cref="Men"/>), never a row at a time.
	/// </summary>
	public long LandStrength { get; set; }

	/// <summary>The men its army lost, a hundred to a strength point: <see cref="LandStrength"/> rounded once.</summary>
	public long Men => CWikiRecord.Men(LandStrength);

	public long Air { get; set; }
	public int Ships { get; set; }
	public int Convoy { get; set; }

	public static CWikiLosses Sum(System.Collections.Generic.IEnumerable<CWikiLosses> all)
	{
		var total = new CWikiLosses();
		foreach (CWikiLosses l in all)
		{
			total.LandStrength += l.LandStrength;
			total.Air += l.Air;
			total.Ships += l.Ships;
			total.Convoy += l.Convoy;
		}
		return total;
	}
}
