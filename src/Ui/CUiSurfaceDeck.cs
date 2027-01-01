using System;
using System.Linq;
using Godot;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Decks;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;

namespace OpenHOI3.Ui;

/// <summary>
/// A declared window as a card of a deck, and dragged by its grip (<c>docs/mechanics/uilanguage.md</c>, sections 11.8 and
/// 16). The deck says how many cards stand over it (<see cref="StandInDeck"/>); it publishes that as facts, which its
/// declaration shows another variant by; stands behind the top card, easing to its place; and plays its deck's
/// <c>raise</c> as it becomes the top card and <c>back</c> before it is put at the back.
/// </summary>
public partial class CUiSurface
{
	/// <summary>The facts a card publishes: <c>deck_place</c>, <c>top</c> or <c>under</c>; <c>deck_count</c>; <c>deck_many</c>, whether there are others; <c>deck_closes</c>, how many go as the whole deck is closed.</summary>
	public const string PlaceFact = "deck_place", CountFact = "deck_count", ManyFact = "deck_many", ClosesFact = "deck_closes";

	private CUiDeck? _deck;
	private CUiDeckSpec? _spec;

	/// <summary>How many cards stand over it, and where between two such places it is drawn as it moves; -1 before it was counted.</summary>
	private int _depthTo = -1;
	private double _depth;
	private double _depthFrom, _depthSince;
	private bool _backing;

	/// <summary>Whether it was taken out of its deck: it stands beside it, moved by itself, until it is put in again.</summary>
	public bool Apart { get; private set; }

	/// <summary>How far from its new place it still is, and since when: a card taken out of its deck goes there from where it stood, and comes back so.</summary>
	private Vector2 _shift;
	private double _shiftSince;

	/// <summary>Where it was last drawn as a card under others, in its parent's coordinates: what its <c>raise</c> grows it from.</summary>
	private CUiRect _strip;

	private bool Under => _deck is not null && _depthTo > 0;

	/// <summary>So deep in its deck that nothing of it is drawn, nor takes the pointer.</summary>
	private bool Buried => _spec is { } spec && _depthTo >= 0 && spec.Hides(_depthTo);

	/// <summary>
	/// Whether a card of another deck that is up is drawn over this one, wherever on the screen: an event over a report or an offer. Enter
	/// and Escape are then not for this one (<c>docs/mechanics/uilanguage.md</c>, section 16).
	/// </summary>
	public bool UnderAnotherDeck => _spec is { } own && _client.Surfaces.Any(other => other != this && IsInstanceValid(other) && other._spec is { } deck
		&& deck.Name != own.Name && !other._leaving && other.IsVisibleInTree() && other.IsGreaterThan(this));

	/// <summary>What stands in the interface's order for the card: the node its screen holds the window in.</summary>
	public Node? CardHolder => IsInstanceValid(_window) ? _window.GetParent() : null;

	/// <summary>Asked for in the animator's turn.</summary>
	public void Wanted()
	{
		if (IsInsideTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	public void FollowDeck()
	{
		_follow = true;
		Wanted();
	}

	/// <summary>Up and in the tree: one of its deck's cards from here on.</summary>
	private void JoinDeck()
	{
		_spec = _leaving || Unseen ? null : CUiDeckSpec.Of(_declared.Props, Look);
		if (_spec is null)
		{
			return;
		}
		_deck = _client.DeckOf(_spec.Name);
		_deck.Join(this);
	}

	/// <summary>Gone, or going: those under it close up at once.</summary>
	private void LeaveDeck()
	{
		_deck?.Leave(this);
	}

	/// <summary>Its deck's count: so many cards over it, so many in all, and so many that go as the whole deck is closed.</summary>
	public void StandInDeck(int over, int count, int closes)
	{
		if (_leaving)
		{
			return;
		}
		int was = _depthTo;
		if (was != over)
		{
			_depthTo = over;
			if (was < 0)
			{
				_depth = over;                              // new to the deck: it comes in where it stands
			}
			else if (over == 0)
			{
				_strip = new CUiRect(Placed.X + _motionDelta.X, Placed.Y + _motionDelta.Y, Placed.W, Placed.H);
				_depth = 0;
				Begin(DeckAnimation("raise"));
			}
			_depthFrom = _depth;
			_depthSince = CUiAnimator.Now;
		}
		_window.Publish(PlaceFact, over == 0 ? "top" : "under");
		_window.Publish(CountFact, count.ToString(System.Globalization.CultureInfo.InvariantCulture));
		_window.Publish(ManyFact, count > 1 ? "yes" : "no");
		_window.Publish(ClosesFact, closes.ToString(System.Globalization.CultureInfo.InvariantCulture));
		_follow = true;
		Wanted();
	}

	/// <summary>
	/// Pressed on its ground: the cards of a dialog - a message's popup - come in front of every window, as the original's dialog does
	/// once it is pressed on its background (<c>docs/mechanics/interface.md</c>, section 3): the deck as one, or one beside it alone.
	/// As the button comes up and not as it goes down, since leaving the tree would let go of what is dragged.
	/// </summary>
	private void RaiseCards()
	{
		if (_deck is { } deck && !_leaving && _window.GuiType is Content.Gui.CGuiWindowType { IsDialog: true, Background.Length: > 0 }
			&& _client.Context.RaiseHolders is { } raise)
		{
			raise(deck.HoldersWith(this));
			deck.Changed();
		}
	}

	/// <summary>Beside its deck, which holds so many: a card alone, that may be put in again where there are any.</summary>
	public void StandApart(int count)
	{
		_window.Publish(PlaceFact, "out");
		_window.Publish(CountFact, count.ToString(System.Globalization.CultureInfo.InvariantCulture));
		_window.Publish(ManyFact, count > 0 ? "yes" : "no");
	}

	/// <summary>The action <c>deck = out</c>, and <c>in</c>: the top card taken to stand beside its deck, or put on it again.</summary>
	private void TakeOut(bool apart)
	{
		if (_deck is not { } deck || _spec is not { } spec || _leaving || _backing || Apart == apart || (apart && (deck.Count < 2 || _depthTo != 0)))
		{
			return;
		}
		CUiRect was = Placed;
		if (apart)
		{
			(double x, double y) = spec.Beside(Placed, Placed.W, Screen(), deck.Apart);
			CUiRect undragged = Undragged();
			_dragged = (x - undragged.X, y - undragged.Y);
			Apart = true;
			deck.Over(this);
		}
		else
		{
			Apart = false;
			_depthTo = -1;
			deck.ToFront(this);
		}
		deck.Changed();
		deck.Settle();
		CUiRect now = PlaceOf(Screen());
		_shift = new Vector2((float)(was.X - now.X), (float)(was.Y - now.Y));
		_shiftSince = CUiAnimator.Now;
		FollowDeck();
	}

	/// <summary>The action <c>deck = close</c>: the player is asked whether all its cards that may go shall, by the game that holds them.</summary>
	private void AskToCloseDeck()
	{
		if (_deck is { Count: > 1 } deck && _spec is { } spec && !_leaving && !_backing && !Apart)
		{
			_client.Context.CloseDeck?.Invoke(spec.Name, deck.Holders());
		}
	}

	private CUiRect Undragged() =>
		CUiWindowPlace.Unkept(_declared.Props.Get("place")?.Block, Look, _anchors, Host, (Placed.W, Placed.H));

	private CUiMotionSpec Moves =>
		(_declared.Props.Get("deck")?.Block?.Get("move") ?? _declared.Props.Get("move")) is { } written ? Look.MotionOf(written)
			: Look.Still ? CUiMotionSpec.Instant : CUiMotionSpec.Instant with { Approach = 9 };

	private CUiAnimationPlay.Spec? DeckAnimation(string key) =>
		CUiAnimationPlay.Read(_declared.Props.Get("deck")?.Block?.Get(key), Look);

	/// <summary>A motion of its deck's begun, in the place of whatever else it was playing.</summary>
	private void Begin(CUiAnimationPlay.Spec? motion)
	{
		if (motion is null)
		{
			return;
		}
		_motion = motion;
		_motionStart = CUiAnimator.Now;
		Sound(motion);
		Wanted();
	}

	/// <summary>The action <c>deck</c>: raised to the top, or put at the back once its deck's <c>back</c> has played.</summary>
	private void MoveInDeck(bool front)
	{
		if (_deck is not { Count: > 1 } deck || _leaving || _backing)
		{
			return;
		}
		if (front)
		{
			deck.ToFront(this);
			return;
		}
		if (_depthTo != 0)
		{
			return;
		}
		if (DeckAnimation("back") is not { } back)
		{
			deck.ToBack(this);
			return;
		}
		_backing = true;
		Begin(back);
	}

	/// <summary>Its <c>back</c> has played: behind the others, and from there it rises to its place among them.</summary>
	private void PutAtBack()
	{
		_backing = false;
		_deck?.ToBack(this);
	}

	/// <summary>On its way to its place in the deck: answers whether it still moves.</summary>
	private bool EaseInDeck(double now)
	{
		if (_shift != Vector2.Zero)
		{
			if (CUiMotion.Done(Moves, now - _shiftSince))
			{
				_shift = Vector2.Zero;
			}
			Pose();
		}
		if (_spec is null || _depthTo < 0 || _depth == _depthTo)
		{
			return _shift != Vector2.Zero;
		}
		CUiMotionSpec move = Moves;
		double share = CUiMotion.Share(move, now - _depthSince);
		_depth = share >= 1 ? _depthTo : CUiMotion.Between(_depthFrom, _depthTo, share);
		Pose();
		return _depth != _depthTo || _shift != Vector2.Zero;
	}

	/// <summary>
	/// A window that says how it moves (<c>move</c>, section 14), put somewhere else while it is up - the unit's panel as the
	/// order of battle opens beside it: it goes there from where it is drawn. One coming in, or first placed, is there at once.
	/// </summary>
	private void SetOff(CUiRect from, CUiRect to)
	{
		if (_declared.Props.Get("move") is null || !_stood || _motion is not null || !_window.IsVisibleInTree()
			|| (from.X == to.X && from.Y == to.Y))
		{
			return;
		}
		_shift = DeckDelta() + new Vector2((float)(from.X - to.X), (float)(from.Y - to.Y));
		_shiftSince = CUiAnimator.Now;
		Wanted();
	}

	/// <summary>Whether it has been placed since it was last shown.</summary>
	private bool _stood;

	/// <summary>How far from its place in the deck it is drawn, on its way there.</summary>
	private Vector2 DeckDelta()
	{
		Vector2 shift = _shift == Vector2.Zero ? _shift : _shift * (float)(1 - CUiMotion.Share(Moves, CUiAnimator.Now - _shiftSince));
		if (_spec is not { } spec || _deck is null || _depthTo <= 0 || _depth == _depthTo)
		{
			return shift;
		}
		CUiRect at = spec.At(Placed, _depth), to = spec.At(Placed, _depthTo);
		return new Vector2((float)(at.X - to.X), (float)(at.Y - to.Y)) + shift;
	}

	// ---- dragged by its grip -------------------------------------------------------------------------------------------

	private (double X, double Y) _dragged;
	private bool _gripped;
	private Vector2 _gripAt;

	/// <summary>How far it was dragged from its place: its deck's, which moves as one, or its own.</summary>
	private (double X, double Y) Dragged
	{
		get => Apart ? _dragged : _deck?.Dragged ?? _dragged;
		set
		{
			if (_deck is not null && !Apart)
			{
				_deck.Dragged = value;
			}
			_dragged = value;
		}
	}

	/// <summary>Whether a press at a point of it takes hold of its <c>grip</c>: on the named part or anything in it that takes no press of its own.</summary>
	private bool GripsAt(Vector2 point)
	{
		string grip = _declared.Props.Text("grip");
		if (grip.Length == 0 || _hits?.Within(-1, point.X, point.Y) is not { } area || _tree.Nodes[area.Node].Kind.Name is "key" or "field")
		{
			return false;
		}
		for (Interface.Ui.Tree.CUiTreeNode? node = _tree.Nodes[area.Node]; node is not null; node = node.Parent)
		{
			if (node.Answers(grip))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Moved by a step of the mouse and held on the screen as the original holds a window (<see cref="Interface.Input.CWindowDrag"/>).</summary>
	private void DragBy(Vector2 step)
	{
		CUiRect screen = Screen();
		(float x, float y) = Interface.Input.CWindowDrag.Step((float)Placed.X, (float)Placed.Y, step.X, step.Y, (float)Placed.W, (float)Placed.H,
			(float)screen.W, (float)screen.H);
		_shift = Vector2.Zero;                              // in hand: no longer on its way
		_stood = false;                                     // and it does not ease after the hand
		CUiRect undragged = Undragged();
		Dragged = (x - undragged.X, y - undragged.Y);
		string remembered = _declared.Props.Text("remember");
		if (remembered.Length > 0)
		{
			_client.Remembered[remembered] = (x, y);
		}
		CUiRect now = PlaceOf(screen);
		Dragged = (now.X - undragged.X, now.Y - undragged.Y);   // no further than it is kept
		if (remembered.Length > 0)
		{
			_client.Remembered[remembered] = (now.X, now.Y);
		}
		PlaceWindow(now);
	}
}
