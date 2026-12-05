using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Ledger;

/// <summary>
/// A pie as the original draws it (<c>docs/mechanics/statistics.md</c>, section 4): a hundred wedges of a hundredth
/// of the round each, begun at three o'clock and going against the clock, every slice taking as many as its whole
/// percent and following the one before. Hundredths the slices do not add up to are left undrawn, a gap under the
/// three o'clock line.
/// </summary>
public static class CLedgerPieShape
{
	/// <summary>The wedges of a whole round.</summary>
	public const int Wedges = 100;

	/// <summary>
	/// A fan for each slice of one hundredth or more, in the slices' order: the point the slice before it ended on - the
	/// rim at three o'clock for the first - and then a point for each of its hundredths.
	/// </summary>
	/// <param name="radiusAcross">The pie's size across, which is its radius that way.</param>
	/// <param name="radiusDown">Its size down, its radius that way.</param>
	public static IReadOnlyList<CLedgerPieFan> Fans(IReadOnlyList<int> percents, float radiusAcross, float radiusDown)
	{
		var fans = new List<CLedgerPieFan>();
		var last = new Vector2(radiusAcross, 0f);
		int drawn = 0;
		for (int slice = 0; slice < percents.Count; slice++)
		{
			if (percents[slice] < 1)
			{
				continue;
			}
			var rim = new List<Vector2>(percents[slice] + 1) { last };
			for (int wedge = 0; wedge < percents[slice]; wedge++)
			{
				drawn++;
				float angle = (float)(drawn * (Math.PI * 2.0) / Wedges);
				// Up the screen is the smaller y: the original's y runs up, and its pie turns against the clock.
				last = new Vector2((float)(Math.Cos(angle) * radiusAcross), -(float)(Math.Sin(angle) * radiusDown));
				rim.Add(last);
			}
			fans.Add(new CLedgerPieFan(slice, rim));
		}
		return fans;
	}
}
