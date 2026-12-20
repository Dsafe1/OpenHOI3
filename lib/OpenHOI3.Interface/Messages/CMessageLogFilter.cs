using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Messages;

namespace OpenHOI3.Interface.Messages;

/// <summary>
/// The log's six category filters as the original keeps them: a number for each category, in the categories' order,
/// taken from the player's <c>categories</c> as a game is entered. A category is shown where its number is 1 and its
/// box is ticked where it is 0; a box ticked turns a 1 to 0 and a box cleared a 0 to 1, and nothing else changes a
/// number. Ours: six noughts are read as six ones. See <c>docs/mechanics/messages.md</c>, section 5.1.
/// </summary>
public sealed class CMessageLogFilter
{
	/// <summary>How many categories there are, and numbers the original holds.</summary>
	public const int Count = 6;

	private readonly int[] _values = new int[Count];

	/// <param name="categories">
	/// The settings' numbers: the first six are taken, and one the list does not reach is nought, the original reading
	/// the file's numbers over six noughts of its own.
	/// </param>
	public CMessageLogFilter(IReadOnlyList<int> categories)
	{
		for (int index = 0; index < Count && index < categories.Count; index++)
		{
			_values[index] = categories[index];
		}
		// Ours (docs/compatibility.md, entry 56): six noughts are every category shown, where the original hides all six.
		if (_values.All(value => value == 0))
		{
			System.Array.Fill(_values, 1);
		}
	}

	/// <summary>The six numbers as they stand, for the player's settings.</summary>
	public IReadOnlyList<int> Values => _values.ToArray();

	/// <summary>Whether a category's messages are given rows: only where its number is 1.</summary>
	public bool Shown(EMessageCategory category) => _values[(int)category] == 1;

	/// <summary>Whether a category's box is ticked as a game is entered: only where its number is 0.</summary>
	public bool Ticked(EMessageCategory category) => _values[(int)category] == 0;

	/// <summary>
	/// A category's box as it stands after a click. True where that changed the number: ticked over a 1, or cleared over
	/// a 0. A number that is neither stays as it is whatever the box says - hidden, with no way to show it.
	/// </summary>
	public bool BoxSet(EMessageCategory category, bool ticked)
	{
		ref int value = ref _values[(int)category];
		if (ticked && value == 1)
		{
			value = 0;
			return true;
		}
		if (!ticked && value == 0)
		{
			value = 1;
			return true;
		}
		return false;
	}
}
