using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace OpenHOI3.Sim.Modifiers;

/// <summary>
/// Which kinds a modifier holds, in what order and how each is spelt, without a value: one list for every modifier that
/// was given the same kinds in the same order, where each of BlackICE's eleven thousand brigades had one of its own
/// (<c>docs/performance.md</c>, section 57).
///
/// It is **never written to once it is made**: a modifier given one kind more goes on to the list that has it too
/// (<see cref="With"/>), and the others stay where they are. Like <see cref="CModifierKey"/>'s table it is names alone,
/// the same whatever game is played, so it is no game state; it only grows, up to <see cref="MostLists"/>, and may be
/// asked from any thread.
/// </summary>
public sealed class CSharedKinds
{
	/// <summary>Up to this many kinds are found by looking along them; past it an index by key is made.</summary>
	internal const int LookedAlong = 8;

	/// <summary>The most kinds a shared list has: a country's or a province's total has more, and there are few of those.</summary>
	public const int MostKinds = 64;

	/// <summary>How many lists may go on from one that is not empty, and how many there may be in all.</summary>
	public const int MostNext = 24, MostLists = 40_000;

	/// <summary>The list with no kind in it, which every modifier begins with.</summary>
	public static readonly CSharedKinds None = Empty();

	/// <summary>A list with no kind in it and none yet that goes on from it.</summary>
	public static CSharedKinds Empty() => new(null, Array.Empty<int>(), Array.Empty<string>());

	/// <summary>The empty list this one goes back to, which counts them all.</summary>
	private readonly CSharedKinds _first;

	private int _lists;

	/// <summary>How many lists have been made from the same empty one.</summary>
	public int Lists => Volatile.Read(ref _first._lists);

	/// <summary>The kinds' keys, in the order they were first given.</summary>
	internal int[] Ids { get; }

	/// <summary>Each kind's spelling, the one it was first given.</summary>
	internal string[] Spellings { get; }

	/// <summary>Each key's place plus one, nought where it is not held - a byte, since few kinds are shared; null for a list short enough to look along.</summary>
	internal byte[]? Places { get; }

	/// <summary>The lists that go on from this one, looked along; replaced whole as one is added, so that they are read without a lock.</summary>
	private CSharedKinds[] _next = Array.Empty<CSharedKinds>();

	/// <summary>The same for the empty list, which any kind may follow.</summary>
	private readonly ConcurrentDictionary<(int Id, string Spelling), CSharedKinds>? _begun;

	private readonly object _adding = new();

	private CSharedKinds(CSharedKinds? first, int[] ids, string[] spellings)
	{
		_first = first ?? this;
		_begun = first is null ? new ConcurrentDictionary<(int Id, string Spelling), CSharedKinds>() : null;
		Ids = ids;
		Spellings = spellings;
		if (ids.Length > LookedAlong)
		{
			int most = 0;
			foreach (int id in ids)
			{
				most = Math.Max(most, id);
			}
			Places = new byte[most + 1];
			for (int place = 0; place < ids.Length; place++)
			{
				Places[ids[place]] = (byte)(place + 1);
			}
		}
	}

	/// <summary>The list with one kind more at its end, or null where no more are shared: the modifier then keeps its own.</summary>
	public CSharedKinds? With(int id, string spelling)
	{
		if (Find(id, spelling) is { } found)
		{
			return found;
		}
		if (Ids.Length >= MostKinds || Lists >= MostLists)
		{
			return null;
		}
		lock (_adding)
		{
			if (Find(id, spelling) is { } meanwhile)
			{
				return meanwhile;
			}
			if (_begun is null && _next.Length >= MostNext)
			{
				return null;
			}
			var made = new CSharedKinds(_first, [.. Ids, id], [.. Spellings, spelling]);
			if (_begun is not null)
			{
				_begun[(id, spelling)] = made;
			}
			else
			{
				Volatile.Write(ref _next, [.. _next, made]);
			}
			Interlocked.Increment(ref _first._lists);
			return made;
		}
	}

	private CSharedKinds? Find(int id, string spelling)
	{
		if (_begun is not null)
		{
			return _begun.GetValueOrDefault((id, spelling));
		}
		foreach (CSharedKinds next in Volatile.Read(ref _next))
		{
			if (next.Ids[^1] == id && next.Spellings[^1] == spelling)
			{
				return next;
			}
		}
		return null;
	}
}
