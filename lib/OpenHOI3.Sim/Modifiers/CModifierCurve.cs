using System.Collections.Generic;

namespace OpenHOI3.Sim.Modifiers;

/// <summary>
/// One kind of a triggered modifier's that goes with a variable: its value at each of the points written, a straight line
/// between two of them, and the first's and the last's beyond the ends. Nought is a point worth nothing where the file gives
/// it none. See <c>docs/mechanics/modifiers.md</c>, section 5.1.
/// </summary>
public sealed class CModifierCurve
{
	private readonly List<(CFixedPoint At, CFixedPoint Value)> _points;

	public CModifierCurve(string kind, IEnumerable<(CFixedPoint At, CFixedPoint Value)> points)
	{
		Kind = kind;
		_points = new List<(CFixedPoint, CFixedPoint)>(points);
		if (!_points.Exists(point => point.At.Raw == 0))
		{
			_points.Add((CFixedPoint.Zero, CFixedPoint.Zero));
		}
		_points.Sort((a, b) => a.At.Raw.CompareTo(b.At.Raw));
	}

	/// <summary>The kind of modifier, as the file spells it.</summary>
	public string Kind { get; }

	/// <summary>The points, the least first, nought among them.</summary>
	public IReadOnlyList<(CFixedPoint At, CFixedPoint Value)> Points => _points;

	/// <summary>The value at a figure, what is left over of a thousandth cut.</summary>
	public CFixedPoint ValueAt(CFixedPoint figure)
	{
		if (figure.Raw <= _points[0].At.Raw)
		{
			return _points[0].Value;
		}
		for (int i = 1; i < _points.Count; i++)
		{
			(CFixedPoint at, CFixedPoint value) = _points[i];
			if (figure.Raw > at.Raw)
			{
				continue;
			}
			(CFixedPoint before, CFixedPoint from) = _points[i - 1];
			return new CFixedPoint(from.Raw + (value.Raw - from.Raw) * (figure.Raw - before.Raw) / (at.Raw - before.Raw));
		}
		return _points[^1].Value;
	}
}
