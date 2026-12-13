using System;
using System.Collections;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Wars;

/// <summary>
/// One side of a war: its countries in their order, the first leading it. A list in all but this: every change goes
/// through here and tells the game the war is in (<see cref="CGameState.WarSidesChanged"/>), so that the table of who is
/// at war with whom worked out from the sides (<see cref="CWarPairs"/>) is worked out again - nothing of a list that
/// could change it behind the game's back is offered.
/// </summary>
public sealed class CWarSide : IReadOnlyList<CCountryTag>
{
	private readonly List<CCountryTag> _tags = new();

	private readonly CWar _war;

	internal CWarSide(CWar war)
	{
		_war = war;
	}

	public int Count => _tags.Count;

	public CCountryTag this[int index] => _tags[index];

	public void Add(CCountryTag tag)
	{
		_tags.Add(tag);
		Changed();
	}

	public void AddRange(IEnumerable<CCountryTag> tags)
	{
		int was = _tags.Count;
		_tags.AddRange(tags);
		if (_tags.Count != was)
		{
			Changed();
		}
	}

	public void Insert(int index, CCountryTag tag)
	{
		_tags.Insert(index, tag);
		Changed();
	}

	public bool Remove(CCountryTag tag)
	{
		if (!_tags.Remove(tag))
		{
			return false;
		}
		Changed();
		return true;
	}

	public void Clear()
	{
		if (_tags.Count == 0)
		{
			return;
		}
		_tags.Clear();
		Changed();
	}

	public bool Contains(CCountryTag tag) => _tags.Contains(tag);

	public int IndexOf(CCountryTag tag) => _tags.IndexOf(tag);

	public CCountryTag[] ToArray() => _tags.ToArray();

	public List<CCountryTag> ToList() => new(_tags);

	public List<T> ConvertAll<T>(Converter<CCountryTag, T> converter) => _tags.ConvertAll(converter);

	/// <summary>A walk with no enumerator made on the heap, as a list's own.</summary>
	public List<CCountryTag>.Enumerator GetEnumerator() => _tags.GetEnumerator();

	IEnumerator<CCountryTag> IEnumerable<CCountryTag>.GetEnumerator() => _tags.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => _tags.GetEnumerator();

	public override string ToString() => string.Join(' ', _tags);

	private void Changed()
	{
		_war.Game?.WarSidesChanged();
	}
}
