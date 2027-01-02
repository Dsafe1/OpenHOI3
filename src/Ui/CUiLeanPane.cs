using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Groups;

namespace OpenHOI3.Ui;

/// <summary>
/// What a <c>lean</c> group stands in on the client (<c>docs/mechanics/uilanguage.md</c>, section 15.3): a viewport of its own that
/// holds the group flat - what the surface draws of it, on <see cref="Face"/>, and the engine's elements, in <see cref="Content"/>, a
/// list, a flag, a line typed into, whole windows with surfaces of their own - in the window's own coordinates and the screen's
/// pixels. The group's item of the surface shows it through the mapping (<see cref="ShownBy"/>), so what the file puts after the group
/// lies over it; and **this control, which draws nothing, takes the pointer where the group is seen and hands it on brought back to
/// the flat plane**: everything in the group is pressed where it is drawn, however the group leans in that frame.
/// <para>The lean follows the map's camera and the group's own animation without anything being laid out, painted or hit-tested
/// again: the mapping alone is set.</para>
/// </summary>
public partial class CUiLeanPane : Control
{
	/// <summary>The room kept round the flat rectangle, in units: a key lifted off the plane, a shadow.</summary>
	private const double Room = 48;

	private readonly SubViewport _view;
	private readonly CUiSurface _surface;
	private readonly ShaderMaterial _material = new() { Shader = CUiEngineShaders.Lean };
	private CUiLean _lean = new(new CUiRect(0, 0, 1, 1), 0, "bottom", 1);
	private readonly Dictionary<int, CUiLeanPlate> _plates = new();
	private readonly List<int> _gone = new();

	/// <summary>Whether a plate stands otherwise than the plane's shader was last told (<see cref="TellPlates"/>).</summary>
	private bool _platesMoved;
	private CUiRect _flat;
	private double _scale = 1;
	private Rid _shown;
	private Vector2 _moved;

	/// <param name="surface">The surface the group is of, which draws and lights the parts of the mod's in it.</param>
	public CUiLeanPane(CUiSurface surface)
	{
		_surface = surface;
		Name = "UiLeanPane";
		MouseFilter = MouseFilterEnum.Stop;
		_view = new SubViewport
		{
			Name = "Flat", TransparentBg = true, Disable3D = true, HandleInputLocally = false,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
		};
		AddChild(_view);
		_view.TreeEntered += Frame;
		Face = new CUiLeanFace(surface);
		_view.AddChild(Face);
		Content = new Control { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
		_view.AddChild(Content);
	}

	/// <summary>Under what stands in the group: the surface's own painting of it, and the pointer over the parts that are the mod's.</summary>
	public CUiLeanFace Face { get; }

	/// <summary>What the group's elements stand in, at the window's own corner.</summary>
	public Control Content { get; }

	/// <summary>How many of the screen's pixels a unit in it is.</summary>
	public double Scale_ => _scale;

	/// <summary>The pane whose flat plane something stands in; null for what stands on the canvas itself.</summary>
	public static CUiLeanPane? Of(Node node) => node.GetViewport() is SubViewport view ? view.GetParent() as CUiLeanPane : null;

	/// <summary>The viewport of the canvas something stands on, through every plane it stands in.</summary>
	public static Viewport Canvas(Node node)
	{
		Viewport viewport = node.GetViewport();
		while (viewport is SubViewport && viewport.GetParent() is CUiLeanPane pane)
		{
			viewport = pane.GetViewport();
		}
		return viewport;
	}

	/// <summary>A point of the canvas in a control's own coordinates, through every plane it stands in.</summary>
	public static Vector2 Local(Control control, Vector2 canvas)
	{
		if (Of(control) is not { } pane)
		{
			return control.GetGlobalTransformWithCanvas().AffineInverse() * canvas;
		}
		return control.GetGlobalTransform().AffineInverse() * (pane.Flat(Local(pane, canvas)) ?? new Vector2(-1e5f, -1e5f));
	}

	/// <summary>Where a point in a control's own coordinates is seen on the canvas, through every plane it stands in.</summary>
	public static Vector2 Seen(Control control, Vector2 local)
	{
		Vector2 at = control.GetGlobalTransform() * local;
		if (Of(control) is not { } pane)
		{
			return at;
		}
		(double x, double y) = pane._lean.Forward(at.X, at.Y);
		return Seen(pane, new Vector2((float)x, (float)y));
	}

	/// <summary>The control under the pointer, looked for on the planes it lies on.</summary>
	public static Control? Under(Viewport viewport)
	{
		Control? hovered = viewport.GuiGetHoveredControl();
		while (hovered is CUiLeanPane pane)
		{
			if (pane._view.GuiGetHoveredControl() is not { } inside)
			{
				return hovered;
			}
			hovered = inside;
		}
		return hovered;
	}

	/// <summary>The point of the flat plane seen at a point of this, on a plate that stands up before what the plane has there; null where nothing of it is.</summary>
	private Vector2? Flat(Vector2 point)
	{
		CUiLeanPlate? on = null;
		(double X, double Y) there = default;
		foreach (CUiLeanPlate plate in _plates.Values)
		{
			if (plate.Raise.Back(point.X, point.Y) is { } at && (on is null || plate.Raise.Share >= on.Raise.Share))
			{
				(on, there) = (plate, at);
			}
		}
		return on is null ? OnPlane(point) : new Vector2((float)there.X, (float)there.Y);
	}

	private Vector2? OnPlane(Vector2 point) => _lean.Back(point.X, point.Y) is { } at ? new Vector2((float)at.X, (float)at.Y) : null;

	/// <summary>The same, for what asks of a point on this.</summary>
	public Vector2? FlatAt(Vector2 point) => Flat(point);

	/// <summary>The surface's item that shows the group: made again as the surface is painted from the start.</summary>
	public void ShownBy(Rid item)
	{
		_shown = item;
		RenderingServer.CanvasItemSetMaterial(item, _material.GetRid());
		foreach (CUiLeanPlate plate in _plates.Values)
		{
			plate.StandOn(item);
		}
		Show_();
	}

	public void HiddenBy(Rid item)
	{
		if (_shown == item)
		{
			_shown = default;
			foreach (CUiLeanPlate plate in _plates.Values)
			{
				plate.StandOn(default);
			}
		}
	}

	/// <summary>The window's size, which all of it is measured in; the flat rectangle, which its viewport is as large as, in the screen's pixels.</summary>
	public void Cover(Vector2 window, CUiLean lean, double scale)
	{
		Size = Face.Size = Content.Size = window;
		CUiRect flat = lean.Rect.Inflate(Room);
		// On whole pixels of the screen, so that what is laid out on them is drawn on them.
		double left = Math.Floor(flat.X * scale), top = Math.Floor(flat.Y * scale);
		int width = Math.Max(2, (int)Math.Ceiling(flat.Right * scale - left)), height = Math.Max(2, (int)Math.Ceiling(flat.Bottom * scale - top));
		_flat = new CUiRect(left / scale, top / scale, width / scale, height / scale);
		_scale = scale;
		if (_view.Size != new Vector2I(width, height))
		{
			_view.Size = new Vector2I(width, height);
		}
		Frame();
		_view.OversamplingOverride = (float)scale;
		_lean = lean;
		_material.SetShaderParameter(FlatRect, new Vector4((float)_flat.X, (float)_flat.Y, (float)_flat.W, (float)_flat.H));
		(double hingeX, double hingeY) = lean.Hinge;
		(double inX, double inY) = lean.In;
		_material.SetShaderParameter(HingeAt, new Vector2((float)hingeX, (float)hingeY));
		_material.SetShaderParameter(Inward, new Vector2((float)inX, (float)inY));
		_material.SetShaderParameter(DistanceTo, (float)lean.Distance);
		_material.SetShaderParameter(DimOf, (float)lean.Dim);
		_material.SetShaderParameter(DeepOf, (float)Math.Max(1, lean.Deep));
		Turn(lean);
	}

	/// <summary>What of the plane the viewport holds, in the screen's pixels: told once it has a canvas to show.</summary>
	private void Frame()
	{
		if (_view.IsInsideTree())
		{
			_view.CanvasTransform = new Transform2D(new Vector2((float)_scale, 0f), new Vector2(0f, (float)_scale),
				new Vector2((float)(-_flat.X * _scale), (float)(-_flat.Y * _scale)));
		}
	}

	/// <summary>Leant as it is now, and moved so far by the group's own animation and the camera; seen through, it is not there for the pointer.</summary>
	/// <param name="carried">How far animations have moved it: the item that shows it is moved with them already.</param>
	/// <param name="origin">Where what it stands in has its corner, in the window.</param>
	/// <param name="swayed">How far the camera has moved it besides.</param>
	/// <param name="takes">Whether it takes the pointer: not on its way out.</param>
	public void Pose(CUiLean lean, Vector2 carried, Vector2 origin, Vector2 swayed, double opacity, bool takes)
	{
		Vector2 at = carried + swayed - origin;
		if (Position != at)
		{
			Position = at;
		}
		MouseFilterEnum filter = takes && opacity > 0.9 ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
		if (MouseFilter != filter)
		{
			MouseFilter = filter;
		}
		if (lean.Angle != _lean.Angle || swayed != _moved)
		{
			_moved = swayed;
			Turn(lean);
		}
	}

	/// <summary>A plate of the group's stood up so far off its plane, in this frame; those not named in it lie down (<see cref="Raised"/>).</summary>
	public void Raise(int node, CUiRaise raise, Interface.Ui.Shapes.CUiShape shape, Color edge, Color lip)
	{
		if (!_plates.TryGetValue(node, out CUiLeanPlate? plate))
		{
			_plates[node] = plate = new CUiLeanPlate();
			plate.StandOn(_shown);
		}
		plate.Named = true;
		_platesMoved |= plate.Set(raise with { Lean = _lean }, shape, edge, lip, _flat, _scale, _moved, _view.GetTexture());
	}

	/// <summary>The most plates the plane's shader is told of: those past it are only drawn over the plane.</summary>
	private const int MostPlates = 8;

	private readonly Vector4[] _plateRects = new Vector4[MostPlates], _plateCuts = new Vector4[MostPlates], _plateLeans = new Vector4[MostPlates];
	private readonly Vector2[] _plateFeet = new Vector2[MostPlates];
	private readonly float[] _plateFronts = new float[MostPlates];

	/// <summary>
	/// The plane's shader told of the plates that stand up off it: it leaves out what they cover while the group is seen through, or
	/// each would be seen twice - where it stands, and flat where it lay.
	/// </summary>
	private void TellPlates()
	{
		int many = 0;
		foreach (CUiLeanPlate plate in _plates.Values)
		{
			if (many == MostPlates)
			{
				break;
			}
			CUiRaise raise = plate.Raise;
			double angle = Math.Clamp(raise.Own.Angle, 0, CUiLean.Most) * Math.PI / 180;
			_plateRects[many] = new Vector4((float)raise.Plate.X, (float)raise.Plate.Y, (float)raise.Plate.W, (float)raise.Plate.H);
			_plateLeans[many] = new Vector4((float)Math.Sin(angle), (float)Math.Cos(angle), (float)raise.Scale, (float)(raise.By * raise.Share));
			_plateFeet[many] = new Vector2((float)raise.Foot.X, (float)raise.Foot.Y);
			(_plateCuts[many], _plateFronts[many]) = plate.Face;
			many++;
		}
		_material.SetShaderParameter(PlateMany, many);
		if (many == 0)
		{
			return;
		}
		_material.SetShaderParameter(PlateRects, _plateRects);
		_material.SetShaderParameter(PlateCuts, _plateCuts);
		_material.SetShaderParameter(PlateLeans, _plateLeans);
		_material.SetShaderParameter(PlateFeet, _plateFeet);
		_material.SetShaderParameter(PlateFronts, _plateFronts);
		_material.SetShaderParameter(PixelOf, (float)(1 / Math.Max(_scale, 0.01)));
	}

	private static readonly StringName PlateMany = "plates", PlateRects = "plate_rect", PlateCuts = "plate_cuts", PlateLeans = "plate_lean",
		PlateFeet = "plate_foot", PlateFronts = "plate_front", PixelOf = "pixel";

	/// <summary>The plates no longer up let go.</summary>
	public void Raised()
	{
		_gone.Clear();
		foreach ((int node, CUiLeanPlate plate) in _plates)
		{
			if (!plate.Named)
			{
				_gone.Add(node);
			}
			plate.Named = false;
		}
		foreach (int node in _gone)
		{
			_plates[node].Free();
			_plates.Remove(node);
			_platesMoved = true;
		}
		if (_platesMoved)
		{
			_platesMoved = false;
			TellPlates();
		}
	}

	public override void _ExitTree()
	{
		foreach (CUiLeanPlate plate in _plates.Values)
		{
			plate.Free();
		}
		_plates.Clear();
	}

	private void Turn(CUiLean lean)
	{
		_lean = lean;
		double angle = Math.Clamp(lean.Angle, 0, CUiLean.Most) * Math.PI / 180;
		_material.SetShaderParameter(Sine, (float)Math.Sin(angle));
		_material.SetShaderParameter(Cosine, (float)Math.Cos(angle));
		Show_();
	}

	/// <summary>The item drawn over all the leant plane covers.</summary>
	private void Show_()
	{
		if (!_shown.IsValid || _flat.W <= 0)
		{
			return;
		}
		CUiRect seen = _lean.Bounds(_flat);
		RenderingServer.CanvasItemClear(_shown);
		RenderingServer.CanvasItemAddSetTransform(_shown, new Transform2D(0f, _moved));
		RenderingServer.CanvasItemAddTextureRect(_shown, new Rect2((float)seen.X, (float)seen.Y, (float)seen.W, (float)seen.H), _view.GetTexture().GetRid());
	}

	private static readonly StringName HingeAt = "hinge", Inward = "inward", Sine = "sine", Cosine = "cosine", DistanceTo = "distance_to",
		FlatRect = "flat_rect", DimOf = "dim", DeepOf = "deep";

	// ---- what it hands on -------------------------------------------------------------------------------------------

	public override bool _HasPoint(Vector2 point) => Flat(point) is { } at && _surface.HasAt(Face.Group, at);

	public override void _GuiInput(InputEvent @event)
	{
		if (@event is InputEventMouse mouse && Flat(mouse.Position) is { } at)
		{
			// A window put in the group has a surface of its own, which tells this one nothing of the pointer.
			_surface.AskPlates();
			if (@event is InputEventMouseButton { Pressed: true })
			{
				_surface.Touched();
			}
			var onto = (InputEventMouse)mouse.Duplicate();
			onto.Position = onto.GlobalPosition = _view.CanvasTransform * at;
			_view.PushInput(onto, true);
			AcceptEvent();
		}
	}

	/// <summary>
	/// What goes to no point of the plane but to something in it: the keyboard, while a line on the plane is typed into; and a press
	/// anywhere else on the screen, by which such a line knows that it has the keyboard no longer.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (!IsVisibleInTree() || !Typed())
		{
			return;
		}
		if (@event is InputEventKey)
		{
			_view.PushInput(@event, true);
			if (_view.IsInputHandled())
			{
				GetViewport().SetInputAsHandled();
			}
		}
		else if (@event is InputEventMouseButton { Pressed: true } press && !_HasPoint(GetGlobalTransformWithCanvas().AffineInverse() * press.Position))
		{
			var away = (InputEventMouseButton)press.Duplicate();
			away.Position = away.GlobalPosition = new Vector2(-1e4f, -1e4f);
			_view.PushInput(away, true);
			_view.GuiReleaseFocus();
		}
	}

	/// <summary>Whether something on the plane has the keyboard: a box of the engine's, or a control of the renderer's own.</summary>
	private bool Typed() => _view.GuiGetFocusOwner() is not null
		|| (_surface.Client.Context.KeyboardFocus is { HasKeyboard: true } typing && _view.IsAncestorOf(typing));

	public override void _Notification(int what)
	{
		if (what == NotificationMouseExit && _view.IsInsideTree())
		{
			// Gone from the group: nothing on the plane stays lit.
			var away = new InputEventMouseMotion { Position = new Vector2(-1e4f, -1e4f), GlobalPosition = new Vector2(-1e4f, -1e4f) };
			_view.PushInput(away, true);
			_surface.AskPlates();
		}
		else if (what is (int)NotificationVisibilityChanged or (int)NotificationEnterTree)
		{
			// Drawn while it is seen, and at no other time.
			_view.RenderTargetUpdateMode = IsVisibleInTree() ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
		}
	}
}
