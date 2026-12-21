using System;
using System.Collections.Generic;

namespace OpenHOI3.Lua.Native;

/// <summary>
/// Ours: the Lua states the program has open, for a memory report (<c>docs/mechanics/logs.md</c>, section 7) - the
/// game's, those the AI runs side by side, the screens'. A state is listed from its making to its closing and held
/// here weakly, so one that is dropped unclosed is not kept alive by the list. No part of any game.
/// </summary>
public static class CLuaStates
{
	private static readonly List<WeakReference<CLuaState>> Open = new();

	internal static void Add(CLuaState state)
	{
		lock (Open)
		{
			Open.RemoveAll(held => !held.TryGetTarget(out _));
			Open.Add(new WeakReference<CLuaState>(state));
		}
	}

	internal static void Remove(CLuaState state)
	{
		lock (Open)
		{
			Open.RemoveAll(held => !held.TryGetTarget(out CLuaState? other) || ReferenceEquals(other, state));
		}
	}

	/// <summary>
	/// Each open state's memory in bytes and the objects of the game's its scripts hold, in the order the states were made.
	/// </summary>
	public static IReadOnlyList<(long Bytes, int Held)> Figures()
	{
		var states = new List<CLuaState>();
		lock (Open)
		{
			foreach (WeakReference<CLuaState> held in Open)
			{
				if (held.TryGetTarget(out CLuaState? state))
				{
					states.Add(state);
				}
			}
		}
		var figures = new List<(long, int)>(states.Count);
		foreach (CLuaState state in states)
		{
			figures.Add((state.MemoryBytes, state.HeldObjects));
		}
		return figures;
	}
}
