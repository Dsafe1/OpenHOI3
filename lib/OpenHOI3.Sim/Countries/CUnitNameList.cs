using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace OpenHOI3.Sim.Countries;

/// <summary>
/// The names a country's file gives new units of a type, in the file's order: the bytes of them all one after another and
/// where each ends, a name made as it is asked for. BlackICE's files have 945,000 names, each of which was an object of its
/// own for the few hundred a game takes (<c>docs/performance.md</c>, section 52).
///
/// It is never changed once it is made, so countries and types that are given the same names may have the same list
/// (<see cref="CUnitNameLists"/>).
/// </summary>
public sealed class CUnitNameList : IReadOnlyList<string>, IEquatable<CUnitNameList>
{
	private readonly byte[] _text;
	private readonly int[] _ends;

	public CUnitNameList(IReadOnlyCollection<string> names)
	{
		_ends = new int[names.Count];
		int length = 0;
		foreach (string name in names)
		{
			length += Encoding.UTF8.GetByteCount(name);
		}
		_text = new byte[length];
		int place = 0, end = 0;
		foreach (string name in names)
		{
			end += Encoding.UTF8.GetBytes(name, _text.AsSpan(end));
			_ends[place++] = end;
		}
	}

	public int Count => _ends.Length;

	public string this[int index]
	{
		get
		{
			int start = index == 0 ? 0 : _ends[index - 1];
			return Encoding.UTF8.GetString(_text, start, _ends[index] - start);
		}
	}

	public IEnumerator<string> GetEnumerator()
	{
		for (int index = 0; index < Count; index++)
		{
			yield return this[index];
		}
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	/// <summary>Whether the other has the same names in the same order.</summary>
	public bool Equals(CUnitNameList? other) =>
		other is not null && _ends.AsSpan().SequenceEqual(other._ends) && _text.AsSpan().SequenceEqual(other._text);

	public override bool Equals(object? other) => Equals(other as CUnitNameList);

	public override int GetHashCode()
	{
		var hash = new HashCode();
		hash.Add(_ends.Length);
		hash.AddBytes(_text);
		return hash.ToHashCode();
	}
}
