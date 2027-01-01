using System;
using System.Collections;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Modifiers;

/// <summary>
/// One value for each kind of modifier, nearly all of them zero - so only the ones
/// that are not are held.
///
/// A law is a modifier, and so is a minister's type, a building's worth and a country's
/// or a province's running total. Totals are never adjusted as things happen: they are
/// cleared and summed again from whatever currently applies. See
/// <c>docs/mechanics/modifiers.md</c>.
///
/// The kinds are held by their keys (<see cref="CModifierKey"/>), in the order they were first given, each with the
/// spelling it was first given: a few are found by looking along them, more by an index of the keys. What asks every
/// hour asks by key; asking by name is the same answer, the name matched without case. Which kinds and in what order is
/// shared between modifiers that have the same (<see cref="CSharedKinds"/>); what each is worth never is.
/// </summary>
public sealed class CModifier
{
	/// <summary>
	/// The list of kinds it shares with every modifier given the same kinds in the same order, whose arrays
	/// <see cref="_ids"/>, <see cref="_keys"/> and <see cref="_places"/> then are: **read and never written**. Null where
	/// it holds none, and where its kinds are its own (<see cref="_apart"/>). The values are always its own.
	/// </summary>
	private CSharedKinds? _shared;

	/// <summary>Whether it has come to hold more kinds than are shared, or kinds no list is made for: from then on its arrays are its own.</summary>
	private bool _apart;

	private int[] _ids = Array.Empty<int>();
	private string[] _keys = Array.Empty<string>();
	private CFixedPoint[] _values = Array.Empty<CFixedPoint>();
	private int _count;

	/// <summary>Each key's place plus one, nought where it is not held: made once more than a few kinds of its own are held.</summary>
	private int[]? _slots;

	/// <summary>The same for the kinds it shares.</summary>
	private byte[]? _places;

	private CValues? _view;

	public CModifier(string name = "")
	{
		Name = name;
	}

	/// <summary>What it is called in the files, when it came from one.</summary>
	public string Name { get; }

	/// <summary>
	/// A count that moves on with every change to the values, so that what keeps figures worked out of them
	/// (<see cref="Units.CSubUnitStats"/>) can tell they are still the same.
	/// </summary>
	public int Version { get; private set; }

	/// <summary>The kinds this holds a value for, and the values, in the order the kinds were first given.</summary>
	public IReadOnlyDictionary<string, CFixedPoint> Values => _view ??= new CValues(this);

	/// <summary>The value for a kind of modifier, which is zero for any kind not held.</summary>
	public CFixedPoint this[string kind] =>
		CModifierKey.TryFind(kind, out CModifierKey key) ? this[key] : CFixedPoint.Zero;

	/// <summary>The value for a kind of modifier by its key, which is zero for any kind not held.</summary>
	public CFixedPoint this[CModifierKey key]
	{
		get
		{
			int slot = Find(key.Id);
			return slot < 0 ? CFixedPoint.Zero : _values[slot];
		}
	}

	public void Set(string kind, CFixedPoint value)
	{
		Set(CModifierKey.Of(kind), kind, value);
	}

	public void Set(CModifierKey key, CFixedPoint value)
	{
		Set(key, null, value);
	}

	public void Add(string kind, CFixedPoint value)
	{
		CModifierKey key = CModifierKey.Of(kind);
		Set(key, kind, this[key] + value);
	}

	public void Add(CModifierKey key, CFixedPoint value)
	{
		Set(key, null, this[key] + value);
	}

	/// <summary>
	/// What <see cref="Add(string, CFixedPoint)"/> does, with the name's key already found: a kind not held yet takes the
	/// spelling given.
	/// </summary>
	internal void AddSpelt(CModifierKey key, string spelling, CFixedPoint value)
	{
		Set(key, spelling, this[key] + value);
	}

	/// <summary>What <see cref="Set(string, CFixedPoint)"/> does, with the name's key already found.</summary>
	internal void SetSpelt(CModifierKey key, string spelling, CFixedPoint value)
	{
		Set(key, spelling, value);
	}

	/// <summary>How many kinds it holds: what <see cref="KeyAt"/>, <see cref="SpellingAt"/> and <see cref="ValueAt"/> go up to.</summary>
	internal int Count => _count;

	/// <summary>The key of the kind held in a place, in the order the kinds were first given.</summary>
	internal CModifierKey KeyAt(int place) => new(_ids[place]);

	/// <summary>The spelling the kind in a place was first given.</summary>
	internal string SpellingAt(int place) => _keys[place];

	/// <summary>The value held in a place.</summary>
	internal CFixedPoint ValueAt(int place) => _values[place];

	/// <summary>Adds every value of another modifier to this one, in its order.</summary>
	public void Add(CModifier other)
	{
		// A copy, which is what most are: the same kinds, and values of its own.
		if (_count == 0 && !_apart && other._shared is { } kinds)
		{
			if (_values.Length < other._count)
			{
				_values = new CFixedPoint[other._count];
			}
			Array.Copy(other._values, _values, other._count);
			_count = other._count;
			Share(kinds);
			Version++;
			return;
		}
		// Room for all of them at once, where it would otherwise grow a doubling at a time.
		if (_apart && _count + other._count > _ids.Length)
		{
			int size = Math.Max(_count + other._count, _ids.Length * 2);
			Array.Resize(ref _ids, size);
			Array.Resize(ref _keys, size);
			Array.Resize(ref _values, size);
		}
		for (int i = 0; i < other._count; i++)
		{
			var key = new CModifierKey(other._ids[i]);
			Set(key, other._keys[i], this[key] + other._values[i]);
		}
	}

	public void Clear()
	{
		if (!_apart)
		{
			// The list is others' too: let go of, not emptied.
			Share(CSharedKinds.None);
			Array.Clear(_values, 0, _count);
			_count = 0;
			Version++;
			return;
		}
		if (_slots is not null)
		{
			for (int i = 0; i < _count; i++)
			{
				_slots[_ids[i]] = 0;
			}
		}
		Array.Clear(_ids, 0, _count);
		Array.Clear(_keys, 0, _count);
		Array.Clear(_values, 0, _count);
		_count = 0;
		Version++;
	}

	public override string ToString()
	{
		return Name.Length == 0 ? $"{_count} values" : Name;
	}

	/// <summary>A kind's place, or -1 where it is not held.</summary>
	private int Find(int id)
	{
		if (_places is { } places)
		{
			return id < places.Length ? places[id] - 1 : -1;
		}
		if (_slots is not null)
		{
			return id < _slots.Length ? _slots[id] - 1 : -1;
		}
		for (int i = 0; i < _count; i++)
		{
			if (_ids[i] == id)
			{
				return i;
			}
		}
		return -1;
	}

	/// <summary>A kind's value set: where it is held, in its place and spelling; else at the end, spelt as given.</summary>
	private void Set(CModifierKey key, string? spelling, CFixedPoint value)
	{
		Version++;
		int slot = Find(key.Id);
		if (slot >= 0)
		{
			_values[slot] = value;
			return;
		}
		spelling ??= key.ToString();
		if (!_apart)
		{
			if ((_shared ?? CSharedKinds.None).With(key.Id, spelling) is { } kinds)
			{
				if (_values.Length == _count)
				{
					Array.Resize(ref _values, Math.Max(4, _count * 2));
				}
				Share(kinds);
				_values[_count++] = value;
				return;
			}
			TakeApart();
		}
		if (_count == _ids.Length)
		{
			int size = Math.Max(8, _count * 2);
			Array.Resize(ref _ids, size);
			Array.Resize(ref _keys, size);
			Array.Resize(ref _values, size);
		}
		_ids[_count] = key.Id;
		_keys[_count] = spelling;
		_values[_count] = value;
		_count++;
		if (_slots is not null || _count > CSharedKinds.LookedAlong)
		{
			Index(key.Id);
		}
	}

	private void Share(CSharedKinds kinds)
	{
		_shared = kinds;
		_ids = kinds.Ids;
		_keys = kinds.Spellings;
		_places = kinds.Places;
	}

	/// <summary>Its kinds copied out of the list it shares, to be written to from now on.</summary>
	private void TakeApart()
	{
		int size = Math.Max(8, _count * 2);
		Array.Resize(ref _ids, size);
		Array.Resize(ref _keys, size);
		Array.Resize(ref _values, size);
		_places = null;
		_shared = null;
		_apart = true;
	}

	/// <summary>The index made, or grown to take a new key, and the last kind added put in it.</summary>
	private void Index(int newest)
	{
		if (_slots is null)
		{
			int most = 0;
			for (int i = 0; i < _count; i++)
			{
				most = Math.Max(most, _ids[i]);
			}
			_slots = new int[Math.Max(most + 1, 64)];
			for (int i = 0; i < _count; i++)
			{
				_slots[_ids[i]] = i + 1;
			}
			return;
		}
		if (newest >= _slots.Length)
		{
			Array.Resize(ref _slots, Math.Max(newest + 1, _slots.Length * 2));
		}
		_slots[newest] = _count;
	}

	/// <summary>The values as a dictionary by name, the name matched without case, in the order the kinds were first given.</summary>
	private sealed class CValues : IReadOnlyDictionary<string, CFixedPoint>
	{
		private readonly CModifier _modifier;

		public CValues(CModifier modifier)
		{
			_modifier = modifier;
		}

		public int Count => _modifier._count;

		public CFixedPoint this[string key] =>
			TryGetValue(key, out CFixedPoint value) ? value : throw new KeyNotFoundException($"no value for '{key}'");

		public IEnumerable<string> Keys
		{
			get
			{
				for (int i = 0; i < _modifier._count; i++)
				{
					yield return _modifier._keys[i];
				}
			}
		}

		IEnumerable<CFixedPoint> IReadOnlyDictionary<string, CFixedPoint>.Values
		{
			get
			{
				for (int i = 0; i < _modifier._count; i++)
				{
					yield return _modifier._values[i];
				}
			}
		}

		public bool ContainsKey(string key) => TryGetValue(key, out _);

		public bool TryGetValue(string key, out CFixedPoint value)
		{
			int slot = CModifierKey.TryFind(key, out CModifierKey found) ? _modifier.Find(found.Id) : -1;
			value = slot < 0 ? CFixedPoint.Zero : _modifier._values[slot];
			return slot >= 0;
		}

		public IEnumerator<KeyValuePair<string, CFixedPoint>> GetEnumerator()
		{
			for (int i = 0; i < _modifier._count; i++)
			{
				yield return new KeyValuePair<string, CFixedPoint>(_modifier._keys[i], _modifier._values[i]);
			}
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}
}
