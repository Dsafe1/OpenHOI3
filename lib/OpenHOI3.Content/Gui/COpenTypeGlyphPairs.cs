using System.Collections.Generic;

namespace OpenHOI3.Content.Gui;

/// <summary>
/// Pairs of glyphs each with its adjustment in the typeface's units: the old <c>kern</c> table's format 0, or one pair
/// adjustment of the <c>GPOS</c> table by glyphs (format 1), which applies only to the pairs it lists.
/// </summary>
public sealed class COpenTypeGlyphPairs : IOpenTypePairs
{
	private readonly Dictionary<long, int> _pairs = new();

	public int Count => _pairs.Count;

	/// <summary>Adds a pair; one given again keeps the first, as a lookup stops at the first record that matches.</summary>
	public void Add(int first, int second, int adjustment) => _pairs.TryAdd(Key(first, second), adjustment);

	public int? Of(int first, int second) => _pairs.TryGetValue(Key(first, second), out int found) ? found : null;

	private static long Key(int first, int second) => ((long)first << 16) | (uint)second;
}
