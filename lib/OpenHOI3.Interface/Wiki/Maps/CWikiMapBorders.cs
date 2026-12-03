using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A layer of the lines between provinces. Where one province meets another a line is drawn - none between two seas: a
/// strong one where their shades differ, their holders differ or the pair is stressed (a front), else a thin one where
/// <see cref="ProvinceLines"/> is set. A map with no such layer draws no lines. Two layers' holders and stressed pairs are
/// taken together, a later one's holder of a province over an earlier one's.
/// </summary>
public sealed class CWikiMapBorders : CWikiMapLayer
{
	/// <summary>Who held each land province, a country's tag; a province not named held by nobody.</summary>
	public Dictionary<int, string> Holders { get; } = new();

	/// <summary>
	/// The side each land province's holder stood on, numbered from 1 as the scene's <see cref="CWikiMapScene.Sides"/>; a
	/// province not named on none. Lines do not hang on it: it is for a mode that colours the land by side.
	/// </summary>
	public Dictionary<int, int> Sides { get; } = new();

	/// <summary>Pairs of provinces whose line is strong whatever their shades and holders, each the lower id first.</summary>
	public HashSet<(int, int)> Stressed { get; } = new();

	/// <summary>Whether a line is drawn between provinces of one shade and one holder.</summary>
	public bool ProvinceLines { get; init; } = true;

	/// <summary>Stresses the line between two provinces, in either order.</summary>
	public void Stress(int a, int b) => Stressed.Add((Math.Min(a, b), Math.Max(a, b)));

	public bool IsStressed(int a, int b) => Stressed.Contains((Math.Min(a, b), Math.Max(a, b)));
}
