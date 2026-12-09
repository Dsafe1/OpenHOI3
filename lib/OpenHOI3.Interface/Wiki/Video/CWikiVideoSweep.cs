using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// One change of hands drawn as a sweep (<c>docs/mechanics/video.md</c>, section 4, <i>Borders that move</i>): a province -
/// or a region handed over at one hour - turning from its holder's colour to its taker's over a window of hours, a texel
/// turned once the sweep's level reaches its field: 0 where the taker comes from, 1 at the far side. Its texels and field,
/// and the ring of texels about it that its edge is drawn into (<see cref="CWikiVideoSweepField.Ring"/>), in the view's
/// raster. Made by <see cref="CWikiVideoSweeps"/>.
/// </summary>
public sealed class CWikiVideoSweep
{
	/// <summary>Its number among the film's sweeps, from 1, in the order they begin.</summary>
	public int Number { get; internal set; }

	/// <summary>
	/// Its number in the view's raster and the levels while under way (<see cref="CWikiVideoSweeps.SweepAt"/>,
	/// <see cref="CWikiVideoSweeps.Levels"/>), from 1: the lowest no other sweep under way has as it begins, given back as it
	/// ends - so a film's slots are as many as the most sweeps under way at once, however many sweeps it has.
	/// </summary>
	public int Slot { get; internal set; }

	/// <summary>The provinces it turns: one, or a region handed over at one hour to one taker.</summary>
	public required int[] Provinces { get; init; }

	/// <summary>Each province's holder before it, in <see cref="Provinces"/>' order.</summary>
	public required string[] Before { get; init; }

	/// <summary>Who takes it.</summary>
	public required string After { get; init; }

	/// <summary>The hour the record tells the change of hands, the first province's where a region's.</summary>
	public required long Hour { get; init; }

	/// <summary>The window, in hours of the war: the level 0 at its start, 1 at its end.</summary>
	public double Start { get; internal set; }

	public double End { get; internal set; }

	public EWikiVideoSweepSeeds Seeds { get; init; }

	/// <summary>Its texels, as indices into the view's raster, and each one's field.</summary>
	public int[] Texels { get; init; } = Array.Empty<int>();

	public float[] Field { get; init; } = Array.Empty<float>();

	/// <summary>The texels about it within <see cref="CWikiVideoSweepField.RingDepth"/>, each with its nearest texel's field.</summary>
	public int[] RingTexels { get; init; } = Array.Empty<int>();

	public float[] RingField { get; init; } = Array.Empty<float>();

	/// <summary>The rectangle of its texels and ring, in the view's texels: first column and row, last column and row.</summary>
	public (int X0, int Y0, int X1, int Y1) Box { get; init; }

	/// <summary>How far through its window it is at an hour: 0 to 1.</summary>
	public double Level(double hour) => End <= Start ? (hour >= End ? 1 : 0) : Math.Clamp((hour - Start) / (End - Start), 0, 1);

	/// <summary>A province's holder before the sweep; null where it is none of the sweep's.</summary>
	public string? BeforeOf(int province)
	{
		int at = Array.IndexOf(Provinces, province);
		return at < 0 ? null : Before[at];
	}

	/// <summary>Whether a province is one it turns.</summary>
	public bool Turns(int province) => Array.IndexOf(Provinces, province) >= 0;

	public override string ToString() =>
		$"sweep {Number}: {string.Join(",", Provinces)} {string.Join(",", new HashSet<string>(Before))}->{After} {Start:0.#}..{End:0.#} ({Seeds}, {Texels.Length} texels)";
}
