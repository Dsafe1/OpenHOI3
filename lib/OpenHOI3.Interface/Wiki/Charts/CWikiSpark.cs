using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A sparkline (<c>wiki.md</c>, section 5b): a word-sized line of a figure over time, set in running text beside the figure
/// the sentence states - its values in order, evenly spaced, from nought or its least to its most, its last point marked.
/// It writes no figure of its own: the sentence's are exact, and its words on hover say what it is.
/// </summary>
public sealed class CWikiSpark
{
	public CWikiSpark(IEnumerable<long> values, string tip)
	{
		Values = values.ToArray();
		Tip = tip;
	}

	public long[] Values { get; }

	public string Tip { get; }

	/// <summary>Its size in the text's units: some five letters wide, a line's height.</summary>
	public const double Width = 44, Height = 12;

	/// <summary>
	/// Its line as points in a box of its size, y counting down: each value's place between the least and the most -
	/// the least nought where every value is at or above it - and its last point, which a renderer marks.
	/// </summary>
	public double[] Points(double width = Width, double height = Height)
	{
		if (Values.Length == 0)
		{
			return Array.Empty<double>();
		}
		long low = Math.Min(0, Values.Min()), high = Values.Max();
		double span = Math.Max(1, high - low);
		var points = new double[Values.Length * 2];
		for (int i = 0; i < Values.Length; i++)
		{
			points[2 * i] = Values.Length == 1 ? width / 2 : width * i / (Values.Length - 1);
			points[2 * i + 1] = height - 1 - (height - 2) * (Values[i] - low) / span;
		}
		return points;
	}
}
