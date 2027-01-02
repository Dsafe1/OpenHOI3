using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>Of a declared window's surface (<see cref="CUiSurface"/>), the window's way in and out, its veil, and a pose of the whole of it (sections 14 and 16).</summary>
public partial class CUiSurface
{
	private CUiAnimationPlay.Spec? _motion;
	private double _motionStart;
	private bool _leaving;
	private bool _entered;
	private Vector2 _motionDelta;
	private CUiVeil? _veil;

	/// <summary>Whether its <c>leave</c> is playing: the window still drawn, taking no pointer, freed once it has played.</summary>
	public bool Leaving => _leaving;

	/// <summary>Whether it declares a way out, so that whoever hides it asks it to go first.</summary>
	public bool HasLeave => _declared.Props.Get("leave") is not null;

	/// <summary>Whether the tooltips of what is in it stand aside (<c>tooltips = aside</c>, section 11.3): over the minimap's corner.</summary>
	public bool TipsAside => _declared.Props.Text("tooltips") == "aside";

	/// <summary>Whether the tooltips of its buttons stand beside the window, off its choices (<c>tooltips = beside</c>).</summary>
	public bool TipsBeside => _declared.Props.Text("tooltips") == "beside";

	/// <summary>Whether the top bar stands over the window and all it draws about itself while it is up (<c>top_bar = over</c>), which is its screen's to see to.</summary>
	public bool BarOver => _window.LaidBy is null && _declared.Props.Text("top_bar") == "over";

	/// <summary>One of the window's own animations, as its conditions have it now: an order given goes another way than one put away.</summary>
	private CUiAnimationPlay.Spec? Animation(string key) => CUiAnimationPlay.Read(Own(key), Look);

	private CUiValue? Own(string key) => (_tree is null ? _declared.Props : _tree.Root.EffectiveProps(_conditions)).Get(key) ?? _declared.Props.Get(key);

	/// <summary>How much later its <c>enter</c> begins for the rows over it in its list (<c>each_row</c>, section 14).</summary>
	private double RowDelay => !_leaving && _eachRow > 0 && !Look.Still ? _eachRow * Math.Min(_row, 12) : 0;

	private double _eachRow;
	private int _row;

	private void MakeVeil()
	{
		_veil = new CUiVeil();
		TakeVeil();
		_window.AddChild(_veil);
		_window.MoveChild(_veil, 0);
	}

	private double VeilDark(CUiProps veil) => veil.Get("dark") is { } dark ? Look.NumberOf(dark) : 0.45;

	/// <summary>
	/// The veil as the look has it, the whole of it - what it covers, its blur, what a press on it does, how dark, and towards the theme's
	/// <c>colour.veil</c>, black where it gives none: a theme with the window whole for itself may have another in each.
	/// </summary>
	private void TakeVeil()
	{
		CUiProps? said = VeilNow(_declared);
		if (_veil is null && said is not null)
		{
			MakeVeil();                                     // the theme taken now has the window with one, the last had not
			return;
		}
		if (_veil is not null)
		{
			_veil.Visible = said is not null;
		}
		if (_veil is not null && said is { } veil)
		{
			if (veil.Text("covers", "screen") is not ("screen" or "host" or "view"))
			{
				_client.NotBuilt("veil covers", "a veil covering a named window: it covers the screen");
			}
			_veil.Take(VeilCovers(veil), veil.Get("blur") is { } blur ? Look.NumberOf(blur) : 0, VeilDark(veil), _client.VeilColour);
			_veil.Pressed = veil.Get("press") is { } press ? () => Act(press, _tree.Root) : null;
			_veil.RightPressed = veil.Get("press_right") is { } right ? () => Act(right, _tree.Root) : null;
		}
	}

	/// <summary>Whether its veil covers the whole screen: such a window stands over all the interface (<see cref="CGuiWindow.PutUp"/>).</summary>
	public bool CoversScreen => VeilNow(_client.FindWindow(_type.Name, _within) ?? _declared) is { } veil && VeilCovers(veil) == "screen";

	/// <summary>The veil a declaration of the window gives it; none for a window laid out by the one it stands in.</summary>
	private CUiProps? VeilNow(CUiWindow declared) => VeilSaid(declared) is { } veil && !_leavesVeil && veil.Text("covers") != UnderBar ? veil : null;

	private bool _leavesVeil;

	/// <summary>
	/// Its own veil given up, by a screen that has one under the top bar and puts the window over that: the question of closing a pile of
	/// offers. Before it is put up (<see cref="CGuiWindow.PutUp"/>), which asks whether its veil covers the screen.
	/// </summary>
	public void LeaveVeil()
	{
		_leavesVeil = true;
		TakeVeil();
	}

	private CUiProps? VeilSaid(CUiWindow declared) => _window.LaidBy is null ? declared.Props.Get("veil")?.Block : null;

	/// <summary>What a veil says that covers all but the top bar: one for all the windows a screen keeps so, which is that screen's to put up.</summary>
	private const string UnderBar = "under_bar";

	/// <summary>The veil under the top bar the window asks its screen for, as the look has it; none for any other.</summary>
	public (double Blur, double Dark, Color Into)? VeilUnderBar => VeilSaid(_declared) is { } veil && veil.Text("covers") == UnderBar
		? (veil.Get("blur") is { } blur ? Look.NumberOf(blur) : 0, VeilDark(veil), _client.VeilColour) : null;

	/// <summary>What a veil covers: the screen, but where it says the window's host or its view.</summary>
	private static string VeilCovers(CUiProps veil) => veil.Text("covers") is var covers and ("host" or "view") ? covers : "screen";

	/// <summary>The veil made the window's first child, under the surface and every element: called once the surface is in.</summary>
	public void PutVeilUnder()
	{
		if (_veil is not null)
		{
			_window.MoveChild(_veil, 0);
		}
	}

	/// <summary>The window shown - its <c>enter</c> plays, unless it was shown quietly - or hidden, its motion let go.</summary>
	private void WindowShownOrHidden()
	{
		_deck?.Changed();
		if (!_window.Visible)
		{
			NarrowAtOnce();                                 // it opens as it is declared the next time
			_stood = false;
			_shift = Vector2.Zero;
		}
		else
		{
			PlaceVeil();
		}
		TellPlace();
		// Once whatever shows it has done: a window that comes up with its page comes while the page goes through its children, and is not moved among them then.
		Callable.From(PutOnTop).CallDeferred();
		if (!IsInsideTree() || _leaving)
		{
			return;
		}
		if (_window.Visible && !_window.MotionHeld)
		{
			Come();
		}
		else if (!_window.Visible && _motion is not null)
		{
			_motion = null;
			ApplyMotion(CUiAnimFrame.Rest);
		}
	}

	/// <summary>
	/// A window that says <c>layer = top</c> comes over all else in what holds it as it is shown - drawn over it and first
	/// for the pointer -, wherever the files have it among them: the multiplayer menu over the main menu's panel.
	/// </summary>
	private void PutOnTop()
	{
		if (IsInstanceValid(_window) && _window.Visible && _declared.Props.Text("layer") == "top" && _window.GetParent() is { } holder && holder.IsNodeReady()
			&& _window.GetIndex() < holder.GetChildCount() - 1)
		{
			holder.MoveChild(_window, -1);
		}
	}

	/// <summary>Its <c>enter</c> begun from its first pose, this frame.</summary>
	private void Come()
	{
		if (Animation("enter") is not { } enter)
		{
			return;
		}
		_motion = enter;
		_eachRow = Own("enter")?.Block?.Get("each_row") is { } each ? Look.NumberOf(each) : 0;
		_motionStart = CUiAnimator.Now;
		Sound(enter);
		ApplyMotion(CUiAnimationPlay.Sample(enter, 0, Placed, Look));
		_client.Animator(this).Want(this);
	}

	/// <summary>
	/// What the pointer is over asked again without its moving: Godot asks only as the mouse moves, so what a veil comes up
	/// over would stay lit and keep its tooltip up over the window until then, and what it leaves stay unlit.
	/// </summary>
	private void AskPointerAgain()
	{
		if (IsInsideTree())
		{
			GetViewport().UpdateMouseCursorState();
		}
	}

	/// <summary>
	/// Its <c>leave</c> begun where it stands: the window is held on the screen for its length, drawn going and taking no
	/// pointer, for whoever hides it to free it after (<see cref="CGuiWindow.GoDeclared"/>). Answers that length in
	/// seconds; nought where it declares none. As its whole deck closes (<paramref name="withDeck"/>) a card under others goes
	/// by its deck's <c>clear</c> instead: they go together, each from where it stands, and only the top one as if pressed.
	/// </summary>
	public float Go(bool withDeck = false)
	{
		if (_leaving)
		{
			return CInterfaceMotion.Wall(Math.Max(0, CUiAnimationPlay.Length(_motion!) - (CUiAnimator.Now - _motionStart)));
		}
		if ((withDeck && Under ? Buried ? null : DeckAnimation("clear") : Animation("leave")) is not { } leave)
		{
			return 0f;
		}
		double length = CUiAnimationPlay.Length(leave);
		if (double.IsInfinity(length) || length <= 0)
		{
			if (Look.Still)
			{
				Sound(leave);                               // gone at once, and heard to go
			}
			return 0f;
		}
		_leaving = true;
		_motion = leave;
		_motionStart = CUiAnimator.Now;
		_backing = false;
		Sound(leave);
		LeaveDeck();
		Quiet(_window);
		if (_veil is not null)
		{
			Callable.From(AskPointerAgain).CallDeferred();
		}
		_client.Animator(this).Want(this);
		return CInterfaceMotion.Wall(length);
	}

	private readonly List<(Control Control, MouseFilterEnum Filter)> _quieted = new();

	/// <summary>A window hidden once its <c>leave</c> has played, or shown again before: at rest, taking the pointer as it did.</summary>
	public void StayAgain()
	{
		if (!_leaving)
		{
			return;
		}
		_leaving = false;
		_motion = null;
		_depthTo = -1;
		JoinDeck();
		foreach ((Control control, MouseFilterEnum filter) in _quieted)
		{
			if (IsInstanceValid(control))
			{
				control.MouseFilter = filter;
			}
		}
		_quieted.Clear();
		ApplyMotion(CUiAnimFrame.Rest);
	}

	/// <summary>The window and all in it let the pointer through: it is on its way out.</summary>
	private void Quiet(Control control)
	{
		_quieted.Add((control, control.MouseFilter));
		control.MouseFilter = MouseFilterEnum.Ignore;
		foreach (Node child in control.GetChildren())
		{
			if (child is Control inner)
			{
				Quiet(inner);
			}
		}
	}

	/// <summary>The motion played to the moment: answers whether it still moves.</summary>
	private bool Advance(double now)
	{
		if (_motion is not { } motion)
		{
			return false;
		}
		CUiAnimFrame frame = CUiAnimationPlay.Sample(motion, now - _motionStart - RowDelay, Placed, Look, _leaving);
		ApplyMotion(frame);
		if (!frame.Ended)
		{
			return true;
		}
		if (!_leaving)
		{
			_motion = null;
			ApplyMotion(CUiAnimFrame.Rest);
			if (_backing)
			{
				PutAtBack();
			}
		}
		return false;
	}

	/// <summary>
	/// What a motion does at a moment, done to the window itself, live: moved, faded, scaled and turned about its middle with
	/// everything in it - its elements too - and its veil kept over what it covers.
	/// </summary>
	private void ApplyMotion(CUiAnimFrame frame)
	{
		if (frame.PulseKey.Length > 0)
		{
			_client.NotBuilt("window motion", "a window's pulse: its other motions are played");
		}
		if (frame.Sweep != _sweep)
		{
			_sweep = frame.Sweep;
			SweepRules();
		}
		_frame = frame;
		Pose();
	}

	private CUiAnimFrame _frame = CUiAnimFrame.Rest;
	private CUiMotionOver? _over;
	private Rect2? _uncovered;

	/// <summary>How much narrower a window is as it is shut into its line, and the least of its height it is squeezed to: never nought, which no pointer or picture survives.</summary>
	private const double ShutNarrower = 0.05, LeastSqueeze = 0.012;

	/// <summary>How wide the point is that its line is drawn together to, a share of the window.</summary>
	private const double LeastDrawn = 0.008;

	/// <summary>How far past its plate a window grown from its strip is uncovered by the end: its shadow's reach.</summary>
	private const double ShadowReach = 60;

	/// <summary>The window drawn as its motion has it at the moment and its deck stands it.</summary>
	private void Pose()
	{
		CUiAnimFrame frame = _frame;
		var delta = new Vector2((float)frame.Dx, (float)frame.Dy) + DeckDelta();
		Rect2? uncovered = null;
		if (frame.Reveal < 1)
		{
			double share = Math.Max(0, frame.Reveal);
			CUiRect at = frame.RevealFrom switch
			{
				"strip" when _strip.H > 0 => new CUiRect(_strip.X - Placed.X, _strip.Y - Placed.Y, _strip.W, Math.Min(Placed.H, _spec?.Step ?? 0)),
				"bottom" => new CUiRect(0, Placed.H, Placed.W, 0),
				"left" => new CUiRect(0, 0, 0, Placed.H),
				"right" => new CUiRect(Placed.W, 0, 0, Placed.H),
				_ => new CUiRect(0, 0, Placed.W, 0),
			};
			var whole = new CUiRect(0, 0, Placed.W, Placed.H);
			CUiRect now = CUiRect.FromEdges(CUiMotion.Between(at.Left, whole.Left, share), CUiMotion.Between(at.Top, whole.Top, share),
				CUiMotion.Between(at.Right, whole.Right, share), CUiMotion.Between(at.Bottom, whole.Bottom, share));
			if (frame.RevealFrom == "strip")
			{
				// Its head goes with it from where the strip stood.
				delta += new Vector2((float)now.X, (float)now.Y);
				now = new CUiRect(0, 0, now.W, now.H);
			}
			now = now.Inflate(ShadowReach * share);
			uncovered = new Rect2((float)now.X, (float)now.Y, (float)now.W, (float)now.H);
		}
		Uncover(uncovered);
		_window.Position += delta - _motionDelta;
		_motionDelta = delta;
		float light = (float)((_spec?.Light(_depth) ?? 1) * (1 - frame.Shade));
		_window.Modulate = new Color(light, light, light, Buried ? 0f : (float)Math.Clamp(frame.Opacity, 0, 1));
		double squeezed = Math.Max(1 - frame.Shut, LeastSqueeze);
		if (frame.Scale != 1 || frame.Turn != 0 || frame.Shut > 0 || _window.Scale != Vector2.One || _window.RotationDegrees != 0)
		{
			_window.PivotOffset = new Vector2(_window.Size.X / 2f, (float)Level(frame.About));
			_window.Scale = new Vector2((float)(frame.Scale * (1 - ShutNarrower * frame.Shut) * (1 - (1 - LeastDrawn) * frame.ShutPoint)), (float)(frame.Scale * squeezed));
			_window.RotationDegrees = (float)frame.Turn;
		}
		if (CUiMotionOver.Has(frame))
		{
			if (_over is null)
			{
				_over = new CUiMotionOver();
				_window.AddChild(_over);
			}
			_window.MoveChild(_over, -1);
			_over.Show(frame, Plate(), (float)Level(frame.About), (float)squeezed);
		}
		else if (_over is { Visible: true })
		{
			_over.Visible = false;
		}
		PlaceVeil();
	}

	/// <summary>The outline of the window's plate: the first container drawn in a style, or all of the window.</summary>
	private IReadOnlyList<System.Numerics.Vector2> Plate()
	{
		foreach (CUiBox box in CUiDrawOrder.Walk(_root, _tree))
		{
			if (box.Node >= 0 && _layout.Styles.GetValueOrDefault(box.Node) is { Layers.Count: > 0 } style)
			{
				return style.Shape.Outline(box.Rect);
			}
		}
		return CUiShape.Rectangle.Outline(new CUiRect(0, 0, Placed.W, Placed.H));
	}

	/// <summary>The level a motion is about, down the window: a named node's middle, that of the element in a state, or its own.</summary>
	private double Level(string about)
	{
		if (about.Length > 0)
		{
			foreach (CUiTreeNode node in _tree.Nodes)
			{
				if ((node.Answers(about) || (node.IsElement && _life.TryGetValue(node.Id, out CUiNodeLife? life) && life.States.Contains(about)))
					&& _layout.Boxes.TryGetValue(node.Id, out CUiBox? box))
				{
					return box.Rect.CentreY;
				}
			}
		}
		return Placed.H / 2;
	}

	/// <summary>
	/// The window and all in it cut to what is uncovered, its shadow with it; null for all of it. Set on the renderer's item,
	/// since a control cuts at its own rectangle alone - and again as the control is drawn, which sets it back.
	/// </summary>
	private void Uncover(Rect2? shown)
	{
		if (shown is null && _uncovered is null)
		{
			return;
		}
		if (_uncovered is null)
		{
			_window.Draw += CutAgain;
		}
		_uncovered = shown;
		if (shown is null)
		{
			_window.Draw -= CutAgain;
			RenderingServer.CanvasItemSetClip(_window.GetCanvasItem(), false);
			RenderingServer.CanvasItemSetCustomRect(_window.GetCanvasItem(), true, new Rect2(Vector2.Zero, _window.Size));
			return;
		}
		CutAgain();
	}

	private void CutAgain()
	{
		if (_uncovered is { } shown)
		{
			RenderingServer.CanvasItemSetClip(_window.GetCanvasItem(), true);
			RenderingServer.CanvasItemSetCustomRect(_window.GetCanvasItem(), true, shown);
		}
	}

	private double _sweep = 1;

	/// <summary>Every rule with <c>sweep = yes</c> painted as far out as the motion has it, a text's room and all else as they stand.</summary>
	private void SweepRules()
	{
		if (_list is null)
		{
			return;
		}
		foreach (CUiTreeNode node in _tree.Nodes)
		{
			if (node.Props.Get("sweep")?.IsTrue == true)
			{
				_drawer.Repaint(_list, node.Id);
			}
		}
		Paint();
	}

	/// <summary>What holds the outermost window this one stands in: the country screen itself, its page and the map beside it.</summary>
	private Control? ViewOver()
	{
		Control? view = _window.GetParentControl();
		for (Control? at = view; at is not null; at = at.GetParentControl())
		{
			if (at is CGuiWindow)
			{
				view = at.GetParentControl();
			}
		}
		return view;
	}

	/// <summary>The veil over what it covers - the screen, the window's host or the view that holds it all - in the window's own coordinates.</summary>
	private void PlaceVeil()
	{
		if (_veil is null || !IsInsideTree())                 // the window is in the tree, and shown there, before this is
		{
			return;
		}
		Control? host = _veil.Covers == "view" ? ViewOver() : _window.GetParentControl();
		FollowVeilHost(host);
		Rect2 covered = GetViewport().GetVisibleRect();
		if (_veil.Covers != "screen" && host is not null)
		{
			covered = host.GetGlobalRect();
		}
		Transform2D back = _window.GetGlobalTransformWithCanvas().AffineInverse();
		Vector2 from = back * covered.Position, to = back * covered.End;
		_veil.Position = new Vector2(Math.Min(from.X, to.X), Math.Min(from.Y, to.Y));
		_veil.Size = (to - from).Abs();
		_veil.SetPixelScale(PixelScale());
	}

	private Control? _veilHost;

	/// <summary>
	/// The veil laid again whenever what holds the window moves or changes its size: a page is laid out to a resized canvas after
	/// the window over it is, in the same frame, and the veil had been laid over it as it was before.
	/// </summary>
	private void FollowVeilHost(Control? host)
	{
		if (host == _veilHost)
		{
			return;
		}
		if (_veilHost is not null && IsInstanceValid(_veilHost))
		{
			_veilHost.ItemRectChanged -= VeilHostMoved;
		}
		_veilHost = host;
		if (host is not null)
		{
			host.ItemRectChanged += VeilHostMoved;
		}
	}

	private void VeilHostMoved()
	{
		if (_window.Visible)                                // a hidden one is laid as it is shown
		{
			PlaceVeil();
		}
	}
}
