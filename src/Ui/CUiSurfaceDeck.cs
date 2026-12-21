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
	/// <summary>The facts a card publishes: <c>deck_place</c>, <c>top</c> or <c>under</c>; <c>deck_count</c>; <c>deck_many</c>, whether there are others.</summary>
	public const string PlaceFact = "deck_place", CountFact = "deck_count", ManyFact = "deck_many";

	private CUiDeck? _deck;
	private CUiDeckSpec? _spec;

	/// <summary>How many cards stand over it, and where between two such places it is drawn as it moves; -1 before it was counted.</summary>
	private int _depthTo = -1;
	private double _depth;
	private double _depthFrom, _depthSince;
	private bool _backing;

	/// <summary>Where it was last drawn as a card under others, in its parent's coordinates: what its <c>raise</c> grows it from.</summary>
	private CUiRect _strip;

	private bool Under => _deck is not null && _depthTo > 0;

	/// <summary>So deep in its deck that nothing of it is drawn, nor takes the pointer.</summary>
	private bool Buried => _spec is { } spec && _depthTo >= 0 && spec.Hides(_depthTo);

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
		_spec = _leaving ? null : CUiDeckSpec.Of(_declared.Props, Look);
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

	/// <summary>Its deck's count: so many cards over it, so many in all.</summary>
	public void StandInDeck(int over, int count)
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
		_follow = true;
		Wanted();
	}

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
		if (_spec is null || _depthTo < 0 || _depth == _depthTo)
		{
			return false;
		}
		CUiMotionSpec move = _declared.Props.Get("deck")?.Block?.Get("move") is { } written ? Look.MotionOf(written) : CUiMotionSpec.Instant with { Approach = 9 };
		double share = CUiMotion.Share(move, now - _depthSince);
		_depth = share >= 1 ? _depthTo : CUiMotion.Between(_depthFrom, _depthTo, share);
		Pose();
		return _depth != _depthTo;
	}

	/// <summary>How far from its place in the deck it is drawn, on its way there.</summary>
	private Vector2 DeckDelta()
	{
		if (_spec is not { } spec || _deck is null || _depthTo <= 0 || _depth == _depthTo)
		{
			return Vector2.Zero;
		}
		CUiRect at = spec.At(Placed, _depth), to = spec.At(Placed, _depthTo);
		return new Vector2((float)(at.X - to.X), (float)(at.Y - to.Y));
	}

	// ---- dragged by its grip -------------------------------------------------------------------------------------------

	private (double X, double Y) _dragged;
	private bool _gripped;
	private Vector2 _gripAt;

	/// <summary>How far it was dragged from its place: its deck's, which moves as one, or its own.</summary>
	private (double X, double Y) Dragged
	{
		get => _deck?.Dragged ?? _dragged;
		set
		{
			if (_deck is not null)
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
		if (grip.Length == 0 || _hits?.At(point.X, point.Y) is not { } area || _tree.Nodes[area.Node].Kind.Name is "key" or "field")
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
		CUiRect undragged = CUiWindowPlace.Unkept(_declared.Props.Get("place")?.Block, Look, _anchors, Host, (Placed.W, Placed.H));
		Dragged = (x - undragged.X, y - undragged.Y);
		CUiRect now = PlaceOf(screen);
		Dragged = (now.X - undragged.X, now.Y - undragged.Y);   // no further than it is kept
		PlaceWindow(now);
	}
}
