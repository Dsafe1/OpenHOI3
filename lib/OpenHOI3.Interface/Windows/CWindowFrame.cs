using System.Numerics;

namespace OpenHOI3.Interface.Windows;

/// <summary>
/// The three ways a window of the drawing library's stands - as the player left it, its title bar alone, over the whole
/// screen - and the place it goes back to (<c>docs/mechanics/modwindows.md</c>, section 7, <i>The title bar</i>). Ours: the library
/// has a collapse of its own and nothing else, and that one cannot be kept beside a bar whose double click fills the
/// screen. Told frame by frame what the library gave the window, as <c>CWikiWindowKeeper</c> is; in the library's pixels.
///
/// A frame asks <see cref="Before"/> for what to give the window before it is begun, and tells <see cref="Drawn"/>
/// where the library then put it. A press of a button changes the state for the frame after.
/// </summary>
public sealed class CWindowFrame
{
	/// <summary>The window's place as last drawn while it stood as the player left it: what it goes back to.</summary>
	private Vector2 _at, _size;

	/// <summary>Whether that place is known: the window has been drawn once as the player left it.</summary>
	private bool _known;

	/// <summary>Where the title bar stood as last drawn alone, and whether it has been: it may be dragged.</summary>
	private Vector2 _barAt;
	private bool _barDrawn;

	/// <summary>What a window minimised was before, and goes back to.</summary>
	private EWindowFrameState _before = EWindowFrameState.Normal;

	/// <summary>Whether the frame to come is the first of its state, and is given its place.</summary>
	private bool _toPlace;

	/// <summary>The state the frame last begun was drawn in.</summary>
	private EWindowFrameState _inForce = EWindowFrameState.Normal;

	/// <summary>How the window stands, or will from its next frame.</summary>
	public EWindowFrameState State { get; private set; } = EWindowFrameState.Normal;

	/// <summary>
	/// A frame about to begin, on a screen of that size, the title bar that high: the state it is drawn in, and the place
	/// and the size to give the window - null where the library's own stand. A window not yet drawn once as the player
	/// left it is drawn so first, whatever was asked: there is no place to go back to before.
	/// </summary>
	public (EWindowFrameState State, Vector2? At, Vector2? Size) Before(Vector2 screen, float barHeight)
	{
		_inForce = _known ? State : EWindowFrameState.Normal;
		bool place = _toPlace && _known;
		if (_known)
		{
			_toPlace = false;
		}
		switch (_inForce)
		{
			case EWindowFrameState.Full:
				// Every frame: the screen may change its size under it.
				return (_inForce, Vector2.Zero, screen);
			case EWindowFrameState.Minimised:
				// As wide as the window was; its height every frame, the bar's following the text's size.
				return (_inForce, place ? _at : null, new Vector2(_size.X, barHeight));
			default:
				return place ? (_inForce, _at, _size) : (_inForce, null, null);
		}
	}

	/// <summary>The frame begun: where the library put the window, and how large.</summary>
	public void Drawn(Vector2 at, Vector2 size)
	{
		switch (_inForce)
		{
			case EWindowFrameState.Normal:
				_at = at;
				_size = size;
				_known = true;
				break;
			case EWindowFrameState.Minimised:
				_barAt = at;
				_barDrawn = true;
				break;
		}
	}

	/// <summary>The minimise button: the title bar alone; pressed on a window minimised, what it was before.</summary>
	public void Minimise()
	{
		if (State == EWindowFrameState.Minimised)
		{
			Go(_before);
			return;
		}
		_before = State;
		_barDrawn = false;
		State = EWindowFrameState.Minimised;
		_toPlace = true;
	}

	/// <summary>The button beside it: over the whole screen; pressed on a window that is, as the player left it.</summary>
	public void ToggleFull() => Go(State == EWindowFrameState.Full ? EWindowFrameState.Normal : EWindowFrameState.Full);

	/// <summary>A double click on the title bar: a window minimised back to what it was; any other, the whole screen or back from it.</summary>
	public void BarDoubleClicked()
	{
		if (State == EWindowFrameState.Minimised)
		{
			Go(_before);
		}
		else
		{
			ToggleFull();
		}
	}

	/// <summary>The window put in a state, as a button would put it there; nothing where it stands so already.</summary>
	public void Set(EWindowFrameState state)
	{
		if (state == State)
		{
			return;
		}
		if (state == EWindowFrameState.Minimised)
		{
			Minimise();
		}
		else
		{
			Go(state);
		}
	}

	/// <summary>
	/// The window as the player left it and its place the caller's to give, at its next frame: a layout put back. The
	/// place it stood at is forgotten with it.
	/// </summary>
	public void Reset()
	{
		State = EWindowFrameState.Normal;
		_toPlace = false;
		_moved = false;
	}

	/// <summary>
	/// The place the window goes back to, given by the caller - one kept with the player's settings - while it does not
	/// stand there to be seen.
	/// </summary>
	public void Remember(Vector2 at, Vector2 size)
	{
		_at = at;
		_size = size;
		_known = true;
		_barDrawn = false;
	}

	/// <summary>
	/// Whether the window, since last asked, was opened from its bar at another place than it had stood at: the bar was
	/// dragged, which moved the window as a drag of the window does - for a caller that keeps the window's place.
	/// </summary>
	public bool TakeMoved()
	{
		bool moved = _moved;
		_moved = false;
		return moved;
	}

	/// <summary>Whether a bar dragged has moved the window, not yet asked for.</summary>
	private bool _moved;

	private void Go(EWindowFrameState to)
	{
		// A bar dragged while it stood alone: the window opens where the bar stands.
		if (State == EWindowFrameState.Minimised && _barDrawn)
		{
			_moved |= _barAt != _at;
			_at = _barAt;
		}
		State = to;
		_toPlace = true;
	}
}
