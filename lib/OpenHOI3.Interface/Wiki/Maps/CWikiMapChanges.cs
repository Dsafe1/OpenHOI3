using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A layer of the land keyed by time (<c>docs/mechanics/wiki.md</c>, section 5a): the changes of provinces' shades, holders
/// and sides over a span, in hour order, laid over the fills and borders under it - so that one layer serves every moment
/// of a slider, where a layer a moment would hold the whole land thousands of times. A moment takes the changes made at
/// or before its hour (<see cref="At"/>, through <see cref="CWikiMapScene.LayersOf"/>), and the colouring applies those
/// (<see cref="CWikiMapColouring"/>), a later one of a province over an earlier one. A renderer that colours through the
/// colouring needs nothing more.
/// </summary>
public sealed class CWikiMapChanges : CWikiMapLayer
{
	private readonly List<CWikiMapChange> _items;

	public CWikiMapChanges()
	{
		_items = new List<CWikiMapChange>();
		Applied = -1;
	}

	private CWikiMapChanges(List<CWikiMapChange> items, int applied)
	{
		_items = items;
		Applied = applied;
	}

	/// <summary>Every change, in hour order. A cut (<see cref="At"/>) shares them with the layer it was cut from.</summary>
	public List<CWikiMapChange> Items => _items;

	/// <summary>How many of the items a moment applies, the first so many; -1 for all, as the layer stands uncut.</summary>
	public int Applied { get; }

	/// <summary>The changes the colouring applies, in order: the first <see cref="Applied"/>, or every one.</summary>
	public IEnumerable<CWikiMapChange> InForce
	{
		get
		{
			int count = Applied < 0 ? _items.Count : Applied;
			for (int i = 0; i < count; i++)
			{
				yield return _items[i];
			}
		}
	}

	/// <summary>The layer as a moment at an hour takes it: the changes made at or before the hour, the items shared.</summary>
	public CWikiMapChanges At(long hour)
	{
		int low = 0, high = _items.Count;
		while (low < high)
		{
			int middle = (low + high) >>> 1;
			if (_items[middle].Hour <= hour)
			{
				low = middle + 1;
			}
			else
			{
				high = middle;
			}
		}
		return new CWikiMapChanges(_items, low);
	}
}
