using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// How a film's figures lie to the front (<c>docs/mechanics/video.md</c>, section 4, <i>Written</i>), counted over every
/// frame by the frames alone and not by the placer's own account: how many are written over a front's line, how many over
/// a province as it changes hands, how many over an enemy of their own land, and how far they move from frame to frame.
/// </summary>
internal sealed class CFiguresOverFront
{
	/// <summary>The map pixels between two points of a figure looked at.</summary>
	private const int Step = 3;

	private readonly CMap _map;
	private Dictionary<int, string> _before = new();
	private List<CWikiMapLabel> _last = new();
	private int _figures, _overFront, _overChange, _straddling, _moved, _jumps;
	private double _way;

	public CFiguresOverFront(CMap map)
	{
		_map = map;
	}

	public void Frame(CWikiMapMoment moment)
	{
		CWikiMapBorders borders = moment.Layers.OfType<CWikiMapBorders>().First();
		List<CWikiMapLabel> labels = moment.Layers.OfType<CWikiMapItems<CWikiMapLabel>>().SelectMany(l => l.Items).ToList();
		foreach (CWikiMapLabel label in labels)
		{
			(double w, double t) = CWikiVideoLabels.SizeOf(label.Text, label.Height);
			int across = (int)(w / Step), up = (int)(t / Step);
			bool front = false, change = false;
			var sides = new HashSet<int>();
			var row = new int[across + 1];
			for (int j = 0; j <= up; j++)
			{
				int left = 0;
				for (int i = 0; i <= across; i++)
				{
					int id = _map.ProvinceAt((int)(label.At.X - w / 2) + i * Step, (int)(label.At.Y - t / 2) + j * Step);
					front |= (i > 0 && id != left && borders.IsStressed(id, left)) || (j > 0 && id != row[i] && borders.IsStressed(id, row[i]));
					change |= borders.Holders.TryGetValue(id, out string? now) && _before.TryGetValue(id, out string? was) && now != was;
					if (borders.Sides.TryGetValue(id, out int side))
					{
						sides.Add(side);
					}
					row[i] = id;
					left = id;
				}
			}
			_figures++;
			_overFront += front ? 1 : 0;
			_overChange += change ? 1 : 0;
			_straddling += sides.Count > 1 ? 1 : 0;
			// The nearest of the last frame's, as the eye follows it: a figure with none within a quarter of a second's reach is new.
			double nearest = _last.Select(l => Math.Sqrt(Math.Pow(l.At.X - label.At.X, 2) + Math.Pow(l.At.Y - label.At.Y, 2))).DefaultIfEmpty(double.MaxValue).Min();
			if (nearest < 400)
			{
				_moved++;
				_way += nearest;
				_jumps += nearest > 2 * label.Height ? 1 : 0;
			}
		}
		_last = labels;
		_before = new Dictionary<int, string>(borders.Holders);
	}

	public string Told() => _figures == 0 ? "no figures written" :
		$"{_figures} figures written: {Share(_overFront)} over a front's line, {Share(_overChange)} over a province as it changed hands, " +
		$"{Share(_straddling)} over two sides' land; {(_moved == 0 ? 0 : _way / _moved):0.0} map pixels a frame, {_jumps} jumps of more than two capitals";

	private string Share(int count) => $"{count} ({100.0 * count / _figures:0.0}%)";
}
