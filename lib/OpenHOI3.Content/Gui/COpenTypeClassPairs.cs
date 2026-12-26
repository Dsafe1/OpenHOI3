using System.Collections.Generic;

namespace OpenHOI3.Content.Gui;

/// <summary>
/// One pair adjustment of a typeface's <c>GPOS</c> table by classes (format 2): the first glyphs it covers, each glyph's
/// class on either side - class nought where a class table does not name it - and the adjustment for each pair of classes,
/// in the typeface's units. It applies to any pair whose first glyph it covers, nought included, and ends its lookup there.
/// </summary>
public sealed class COpenTypeClassPairs : IOpenTypePairs
{
	public COpenTypeClassPairs(HashSet<int> covered, Dictionary<int, int> firstClasses, Dictionary<int, int> secondClasses,
		int secondCount, int[] adjustments)
	{
		Covered = covered;
		FirstClasses = firstClasses;
		SecondClasses = secondClasses;
		SecondCount = secondCount;
		Adjustments = adjustments;
	}

	public HashSet<int> Covered { get; }

	public Dictionary<int, int> FirstClasses { get; }

	public Dictionary<int, int> SecondClasses { get; }

	public int SecondCount { get; }

	/// <summary>By the first's class times <see cref="SecondCount"/> plus the second's.</summary>
	public int[] Adjustments { get; }

	/// <summary>The adjustment for a pair, or null where the first glyph is not covered or a class is past the table.</summary>
	public int? Of(int first, int second)
	{
		if (!Covered.Contains(first))
		{
			return null;
		}
		int one = FirstClasses.GetValueOrDefault(first);
		int two = SecondClasses.GetValueOrDefault(second);
		int at = one * SecondCount + two;
		return two < SecondCount && at < Adjustments.Length ? Adjustments[at] : null;
	}
}
