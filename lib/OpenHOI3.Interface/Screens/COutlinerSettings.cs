using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The settings' <c>outliner</c> list kept in step with the outliner, as the original keeps it
/// (<c>docs/mechanics/outliner.md</c>, section 3): a section's number while its switch is on, <see cref="Open"/> while
/// the outliner is open - a number put on the end where it is not there yet, and taken out where it is - so the list's
/// order is the order things were turned on in, which is how the file writes it.
/// </summary>
public static class COutlinerSettings
{
	/// <summary>The number that is the outliner open.</summary>
	public const int Open = 10;

	/// <summary>The list with a number on or off: unchanged - the same list - where it already stands so.</summary>
	public static IReadOnlyList<int> With(IReadOnlyList<int> list, int number, bool on)
	{
		bool there = list.Contains(number);
		if (on == there)
		{
			return list;
		}
		return on ? list.Append(number).ToArray() : list.Where(held => held != number).ToArray();
	}
}
