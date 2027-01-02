using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// The blocks of a <c>meter</c> as they are lit (<c>docs/mechanics/uilanguage.md</c>, section 10.2): when each was, and so how
/// hot it still is. Those lit the first time it is asked were lit before it was seen and are cold.
/// </summary>
public sealed class CUiBlockHeat
{
	private readonly List<double> _litAt = new();
	private bool _seen;
	private double _cool = 0.5;

	/// <summary>How many blocks are lit now, at a time; each new one begins hot.</summary>
	public void Take(int lit, double now, double cool)
	{
		_cool = cool;
		while (_litAt.Count < lit)
		{
			_litAt.Add(_seen ? now : double.NegativeInfinity);
		}
		if (_litAt.Count > lit)
		{
			_litAt.RemoveRange(lit, _litAt.Count - lit);
		}
		_seen = true;
	}

	/// <summary>How hot a lit block is, one as it is lit and nought once it has cooled.</summary>
	public double Of(int block, double now) => block < 0 || block >= _litAt.Count || _cool <= 0 ? 0 : Math.Clamp(1 - (now - _litAt[block]) / _cool, 0, 1);

	/// <summary>Whether any is still hot. The last lit is the last to cool.</summary>
	public bool Any(double now) => _litAt.Count > 0 && Of(_litAt.Count - 1, now) > 0;
}
