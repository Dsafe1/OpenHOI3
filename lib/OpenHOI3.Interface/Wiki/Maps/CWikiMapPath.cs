using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>A line through points in order - a unit's road - its shade, and whether it is drawn faint: the part gone by.</summary>
public sealed class CWikiMapPath
{
	public List<CWikiMapPoint> Points { get; } = new();

	public CWikiMapShade Shade { get; init; }

	public bool Faint { get; init; }

	/// <summary>
	/// Each point's hour, in order, where the path is keyed by time - a unit's road on a slider: then a moment draws it only
	/// through the points at or before its hour (<see cref="At"/>, <see cref="CWikiMapScene.LayersOf"/>). Empty for a path
	/// drawn whole at every moment.
	/// </summary>
	public List<long> Hours { get; } = new();

	/// <summary>Whether the path is keyed by time: an hour for each of its points.</summary>
	public bool IsTimed => Hours.Count > 0;

	/// <summary>The path as a moment at an hour draws it: a timed one through its points of that hour or before; an untimed one itself.</summary>
	public CWikiMapPath At(long hour)
	{
		if (!IsTimed)
		{
			return this;
		}
		var cut = new CWikiMapPath { Shade = Shade, Faint = Faint };
		for (int i = 0; i < Points.Count && i < Hours.Count && Hours[i] <= hour; i++)
		{
			cut.Points.Add(Points[i]);
			cut.Hours.Add(Hours[i]);
		}
		return cut;
	}
}
