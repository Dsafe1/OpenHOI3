using System;
using System.Collections;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Wars;

/// <summary>
/// A game's wars (<see cref="CGameState.Wars"/>): a list in all but this - a war put in it is the game's, so that a change
/// to one of its sides tells the game (<see cref="CWarSide"/>), and every war put in or taken out tells it too
/// (<see cref="CGameState.WarSidesChanged"/>). Nothing of a list that could change it behind the game's back is offered.
/// </summary>
public sealed class CWarList : IReadOnlyList<CWar>
{
	private readonly List<CWar> _wars = new();

	private readonly CGameState _game;

	internal CWarList(CGameState game, IEnumerable<CWar>? wars)
	{
		_game = game;
		if (wars is not null)
		{
			AddRange(wars);
		}
	}

	public int Count => _wars.Count;

	public CWar this[int index] => _wars[index];

	public void Add(CWar war)
	{
		war.Game = _game;
		_wars.Add(war);
		_game.WarSidesChanged();
	}

	public void AddRange(IEnumerable<CWar> wars)
	{
		foreach (CWar war in wars)
		{
			war.Game = _game;
			_wars.Add(war);
		}
		_game.WarSidesChanged();
	}

	public bool Remove(CWar war)
	{
		if (!_wars.Remove(war))
		{
			return false;
		}
		_game.WarSidesChanged();
		return true;
	}

	public void Clear()
	{
		_wars.Clear();
		_game.WarSidesChanged();
	}

	public bool Contains(CWar war) => _wars.Contains(war);

	public int IndexOf(CWar war) => _wars.IndexOf(war);

	public CWar? Find(Predicate<CWar> match) => _wars.Find(match);

	public CWar[] ToArray() => _wars.ToArray();

	/// <summary>A walk with no enumerator made on the heap, as a list's own.</summary>
	public List<CWar>.Enumerator GetEnumerator() => _wars.GetEnumerator();

	IEnumerator<CWar> IEnumerable<CWar>.GetEnumerator() => _wars.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => _wars.GetEnumerator();
}
