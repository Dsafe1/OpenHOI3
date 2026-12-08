using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// How far a video's counters go from one frame to the next (<c>video.md</c>, section 4, <i>Moving</i>): each counter set
/// beside the nearest of its colour in the frame before, in map pixels - standing still, gliding (a map pixel or less), or a
/// step - and those with none of its colour within a few map pixels, which came, went or jumped. A counter gliding moves a
/// fraction of a map pixel a frame; a step is a stack's counter drawn at another place as stacks merge and part.
/// </summary>
internal sealed class CCounterSteps
{
	private List<(double X, double Y, CWikiMapShade Shade)> _before = new();
	private long _counters, _still, _gliding, _steps, _far;

	/// <summary>Beyond this many map pixels a counter is no step of one before it, but one come or jumped.</summary>
	private const double Far = 12;

	public void Frame(IEnumerable<CWikiMapMarker> markers)
	{
		var now = markers.Select(m => (X: m.Between?.X ?? m.At.X, Y: m.Between?.Y ?? m.At.Y, m.Shade)).ToList();
		if (_before.Count > 0)
		{
			foreach ((double x, double y, CWikiMapShade shade) in now)
			{
				double nearest = double.MaxValue;
				foreach ((double bx, double by, CWikiMapShade bshade) in _before)
				{
					if (bshade.Equals(shade))
					{
						nearest = Math.Min(nearest, Math.Sqrt((bx - x) * (bx - x) + (by - y) * (by - y)));
					}
				}
				_counters++;
				if (nearest < 1e-6)
				{
					_still++;
				}
				else if (nearest <= 1)
				{
					_gliding++;
				}
				else if (nearest <= Far)
				{
					_steps++;
				}
				else
				{
					_far++;
				}
			}
		}
		_before = now;
	}

	public string Told() => _counters == 0 ? "counters' steps: none" :
		$"counters' steps from the frame before: {_counters} counters, {_still} still ({Share(_still)}), {_gliding} a map pixel or less ({Share(_gliding)}), " +
		$"{_steps} a step of up to {Far} ({Share(_steps)}), {_far} farther or new ({Share(_far)})";

	private string Share(long part) => $"{100.0 * part / _counters:0.0}%";
}
