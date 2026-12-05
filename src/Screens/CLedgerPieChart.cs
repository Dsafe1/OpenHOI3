using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Ledger;

namespace OpenHOI3.Screens;

/// <summary>
/// One pie of the Statistics screen's pie pages, as the original draws it: a hundred wedges from three o'clock against
/// the clock, each slice as many as its whole percent, and beside each label a block of the slice's colour - a line ten
/// wide. Every point is in the terms of what it is added to. See <c>docs/mechanics/statistics.md</c>, section 4.
/// </summary>
public sealed partial class CLedgerPieChart : Control
{
	private readonly List<(Rect2 Block, Color Colour)> _bars = new();
	private readonly Vector2[] _wedge = new Vector2[3];
	private IReadOnlyList<CLedgerSlice> _slices = Array.Empty<CLedgerSlice>();
	private IReadOnlyList<CLedgerPieFan> _fans = Array.Empty<CLedgerPieFan>();
	private Vector2 _middle;

	/// <param name="middle">The circle's middle.</param>
	/// <param name="radii">Its radius across and down: the pie's size.</param>
	public void Show(IReadOnlyList<CLedgerSlice> slices, Vector2 middle, Vector2 radii)
	{
		_slices = slices;
		_middle = middle;
		var percents = new int[slices.Count];
		for (int slice = 0; slice < slices.Count; slice++)
		{
			percents[slice] = slices[slice].Percent;
		}
		_fans = CLedgerPieShape.Fans(percents, radii.X, radii.Y);
		QueueRedraw();
	}

	/// <summary>The line of a slice's colour beside its label, between two points at one height.</summary>
	public void AddBar(Vector2 from, Vector2 to, Color colour)
	{
		float half = CLedgerPiePlacement.BarWidth / 2f;
		_bars.Add((new Rect2(Mathf.Min(from.X, to.X), from.Y - half, Mathf.Abs(to.X - from.X), CLedgerPiePlacement.BarWidth), colour));
		QueueRedraw();
	}

	public override void _Draw()
	{
		foreach (CLedgerPieFan fan in _fans)
		{
			Color colour = _slices[fan.Slice].Colour.ToGodot();
			// A wedge at a time, as the original's fan is: a slice of the whole round is no polygon of one outline.
			_wedge[0] = _middle;
			for (int point = 0; point + 1 < fan.Rim.Count; point++)
			{
				_wedge[1] = _middle + fan.Rim[point].ToGodot();
				_wedge[2] = _middle + fan.Rim[point + 1].ToGodot();
				DrawColoredPolygon(_wedge, colour);
			}
		}
		foreach ((Rect2 block, Color colour) in _bars)
		{
			DrawRect(block, colour);
		}
	}
}
