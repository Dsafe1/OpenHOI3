using System.Collections.Generic;
using System.Linq;
using Godot;

namespace OpenHOI3.Ui;

/// <summary>
/// A deck of windows on the client (<c>docs/mechanics/uilanguage.md</c>, section 11.8): every declared window up that names
/// it, whatever its type and wherever in the interface it stands. **Its order is the order they are drawn in** - the tree's,
/// which the engine alone gives it as it raises windows - the last drawn its top card, and a card is raised or put back by
/// moving what holds it in the tree. The top card stands in its own place, moved as far as the deck was dragged, and the
/// others behind it. It keeps no window: a card joins as it comes into the tree and leaves as it goes.
/// </summary>
public sealed class CUiDeck
{
	private readonly List<CUiSurface> _cards = new();
	private bool _changed;
	private ulong _emptied = ulong.MaxValue;

	/// <summary>How far the deck was dragged from where its cards declare they stand; forgotten once its last card has gone.</summary>
	public (double X, double Y) Dragged { get; set; }

	/// <summary>The card on top; null where none is up.</summary>
	public CUiSurface? Top { get; private set; }

	public int Count { get; private set; }

	public void Join(CUiSurface card)
	{
		// Taken from one place of the interface and put in another in one frame, its only card leaves and comes back.
		if (_cards.Count == 0 && _emptied != Engine.GetProcessFrames())
		{
			Dragged = default;
		}
		if (!_cards.Contains(card))
		{
			_cards.Add(card);
		}
		Changed();
	}

	public void Leave(CUiSurface card)
	{
		if (!_cards.Remove(card))
		{
			return;
		}
		if (_cards.Count == 0)
		{
			_emptied = Engine.GetProcessFrames();
			Top = null;
			Count = 0;
			return;
		}
		Changed();
	}

	/// <summary>A card came, went, was shown, hidden or moved in the tree: they are counted again in the animator's turn.</summary>
	public void Changed()
	{
		_changed = true;
		foreach (CUiSurface card in _cards)
		{
			card.Wanted();
		}
	}

	/// <summary>The top card stands elsewhere, or is of another size: those behind it follow.</summary>
	public void TopMoved()
	{
		foreach (CUiSurface card in _cards)
		{
			if (card != Top)
			{
				card.FollowDeck();
			}
		}
	}

	/// <summary>The cards that are up and in it, the one drawn first first; with <paramref name="apart"/> those taken out of it too.</summary>
	private List<CUiSurface> Up(bool apart = false)
	{
		List<CUiSurface> up = _cards.Where(card => GodotObject.IsInstanceValid(card) && card.IsVisibleInTree() && (apart || !card.Apart)).ToList();
		up.Sort((a, b) => a == b ? 0 : a.IsGreaterThan(b) ? 1 : -1);
		return up;
	}

	/// <summary>Each card told how many stand over it and how many there are, where that has changed.</summary>
	public void Settle()
	{
		if (!_changed)
		{
			return;
		}
		_changed = false;
		List<CUiSurface> up = Up();
		Top = up.Count > 0 ? up[^1] : null;
		Count = up.Count;
		int closes = up.Count(card => card.CardHolder is IUiDeckHolder { MayClose: true });
		for (int i = up.Count - 1; i >= 0; i--)
		{
			up[i].StandInDeck(up.Count - 1 - i, up.Count, closes);
		}
		foreach (CUiSurface card in _cards.Where(card => card.Apart).ToList())
		{
			card.StandApart(up.Count);
		}
	}

	/// <summary>What holds the cards that move with one, in the order they are drawn: the deck's, or its own where it stands beside it.</summary>
	public IReadOnlyList<Control> HoldersWith(CUiSurface card) =>
		(card.Apart ? new List<CUiSurface> { card } : Up()).Select(each => each.CardHolder).OfType<Control>().ToList();

	/// <summary>What holds the cards that are in it, the top one first: those beside it are not among them.</summary>
	public IReadOnlyList<IUiDeckHolder> Holders() => Up().Select(card => card.CardHolder).OfType<IUiDeckHolder>().Reverse().ToList();

	/// <summary>How many of its cards stand beside it.</summary>
	public int Apart => _cards.Count(card => card.Apart);

	public void ToFront(CUiSurface card) => Move(card, front: true);

	/// <summary>Taken hold of: drawn over every other card, those beside the deck too.</summary>
	public void Over(CUiSurface card)
	{
		if (Up(apart: true) is { Count: > 1 } all && all[^1] != card && (card.Apart || card == Top))
		{
			Move(card, front: true, among: all);
		}
	}

	public void ToBack(CUiSurface card) => Move(card, front: false);

	/// <summary>What holds the card - its screen's node - moved before every other card's in the tree, or after them all, in whichever place they stand.</summary>
	private void Move(CUiSurface card, bool front, List<CUiSurface>? among = null)
	{
		List<CUiSurface> others = (among ?? Up()).Where(other => other != card).ToList();
		if (others.Count == 0 || card.CardHolder is not { } own)
		{
			return;
		}
		if ((front ? others[^1] : others[0]).CardHolder is not { } beside || beside.GetParent() is not { } place)
		{
			return;
		}
		if (own.GetParent() != place)
		{
			own.Reparent(place, keepGlobalTransform: false);
		}
		int at = beside.GetIndex(), from = own.GetIndex();
		// Taken out from before it, everything after moves up one.
		place.MoveChild(own, front ? (from < at ? at : at + 1) : (from < at ? at - 1 : at));
		Changed();
	}
}
