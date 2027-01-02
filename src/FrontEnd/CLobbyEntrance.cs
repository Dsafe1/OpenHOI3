using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Interface.Frontend;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Map;
using OpenHOI3.Ui;

namespace OpenHOI3.FrontEnd;

/// <summary>
/// The lobby's arrival as a mod declares it (<c>docs/mechanics/frontendlook.md</c>, section 7), played from Single
/// Player: the main menu faded off the map, the map's camera brought up from low and leant back to the lobby's view,
/// and the lobby's elements brought in by groups. Nothing is pressed until it is over: a pane over the screen takes the
/// mouse. **And its way back**, from Back: the menu faded onto the map again as the camera leans and goes down, the main
/// menu's from the first frame. Both run on two clocks that are turned round where they stand - the menu's fade, and
/// everything else - so either may be broken off by the other.
/// </summary>
public partial class CLobbyEntrance : Control
{
	/// <summary>How much faster the map goes back than it came: the menu is over it long before it is where it began.</summary>
	private const double BackRate = 1.6;

	/// <summary>Where the view goes to another place on the way in, how long it takes to be only that: the same seconds as the menu's fade.</summary>
	private double _moveOver;

	private CLobbyArrival _arrival = null!;
	private CMainMenu _menu = null!;
	private CMapView? _map;
	private readonly List<List<(Control Element, Vector2 Place)>> _groups = new();
	private (Vector2 Centre, float Zoom) _target;
	private (Vector2 Centre, float Zoom, double Since)? _before;

	/// <summary>How far the menu is off the map, and how far the rest has come.</summary>
	private CUiToAndFro _fade = new(0), _come = new(0);

	/// <summary>Told as the menu stands over everything again: the lobby may be put away.</summary>
	private Action? _back;

	/// <summary>Told on that way how much of the menu is there again, 0 to 1.</summary>
	private Action<float>? _covered;

	/// <summary>Whether it is still playing, the one way or the other.</summary>
	public bool Playing { get; private set; }

	/// <summary>Whether it is on its way back to the menu.</summary>
	public bool GoesBack => Playing && _back is not null;

	public override void _Ready()
	{
		Name = "LobbyEntrance";
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		Visible = false;
		SetProcess(false);
	}

	/// <summary>
	/// Begun with the lobby already open on its view: the menu still shown over it, faded from here - or turned round where the way
	/// back had got to; each group's elements found by name among <paramref name="holders"/> - the lobby's windows - and reported
	/// where none has one.
	/// </summary>
	public void Begin(CLobbyLook look, CMainMenu menu, CMapView? map, IReadOnlyList<Node> holders)
	{
		double now = CUiAnimator.Now;
		bool turned = GoesBack;
		(Vector2, float) stood = _target;
		_back = null;
		_menu = menu;
		if (!turned)
		{
			_arrival = new CLobbyArrival(look);
			_fade = new CUiToAndFro(_arrival.Fade);
			_come = new CUiToAndFro(_arrival.Length);
			_moveOver = _arrival.Fade;
			FindGroups(look, holders);
		}
		_map = map;
		_before = null;
		if (_map is not null)
		{
			_target = _map.View;
			// The lobby opens on its own view: where the way back had been from another, it is gone over to and not jumped to.
			_before = turned && stood != _target ? (stood.Item1, stood.Item2, now) : null;
		}
		_fade.Turn(true, now);
		_come.Turn(true, now);
		Play();
	}

	/// <summary>
	/// The way back, the menu's window shown again: the lobby still there, going, till <paramref name="over"/> is told of the menu
	/// being over all of it. The pointer is the menu's from now.
	/// </summary>
	/// <param name="covered">Told in each frame how much of the menu is there again, 0 to 1.</param>
	public void Back(CLobbyLook look, CMainMenu menu, CMapView? map, Action<float> covered, Action over)
	{
		double now = CUiAnimator.Now;
		if (!Playing)
		{
			_arrival = new CLobbyArrival(look);
			_fade = new CUiToAndFro(_arrival.Fade, isOut: true);
			_come = new CUiToAndFro(_arrival.Length, isOut: true);
			_menu = menu;
			_map = map;
			_target = map?.View ?? default;
			_before = null;
		}
		(_covered, _back) = (covered, over);
		_fade.Turn(false, now);
		_come.Turn(false, now, BackRate);
		Play();
	}

	private void Play()
	{
		Playing = true;
		// The pane that takes the mouse: on the way in alone.
		Visible = _back is null;
		SetProcess(true);
		Step(CUiAnimator.Now);
		if (!Gui.CInterfaceMotion.Animations)
		{
			Finish();                                       // there at once, or back
		}
	}

	private void FindGroups(CLobbyLook look, IReadOnlyList<Node> holders)
	{
		_groups.Clear();
		foreach (CEntranceLook group in look.Groups)
		{
			var elements = new List<(Control, Vector2)>();
			foreach (string name in group.Elements)
			{
				if (Find(holders, name) is { } element)
				{
					elements.Add((element, element.Position));
					element.Modulate = new Color(element.Modulate, 0f);
				}
				else
				{
					Content.CDiagnostics.Problem(CFrontEndLookReader.FileName, 0, $"the lobby has no element '{name}'");
				}
			}
			_groups.Add(elements);
		}
	}

	private static Control? Find(IReadOnlyList<Node> holders, string name)
	{
		foreach (Node holder in holders)
		{
			if (holder.Name == name && holder is Control self)
			{
				return self;
			}
			if (holder.FindChild(name, true, false) is Control found)
			{
				return found;
			}
		}
		return null;
	}

	public override void _Process(double delta)
	{
		if (!Playing)
		{
			SetProcess(false);
			return;
		}
		Step(CUiAnimator.Now);
	}

	/// <summary>The view everything is measured from: the lobby's, or on its way there from the one the way back was turned round in.</summary>
	private (Vector2 Centre, float Height) Aim(double now, float high)
	{
		float height = CMapCamera.HeightAt(_target.Zoom, high);
		if (_before is not { } before)
		{
			return (_target.Centre, height);
		}
		float share = Interface.Loading.CSlideshow.Smooth((float)((now - before.Since) / Math.Max(_moveOver, 0.01)));
		if (share >= 1f)
		{
			_before = null;
		}
		return (before.Centre.Lerp(_target.Centre, share), Mathf.Lerp(CMapCamera.HeightAt(before.Zoom, high), height, share));
	}

	private void Step(double now)
	{
		double seconds = _come.At(now);
		float menu = _arrival.Menu(_fade.At(now));
		_menu.Fade(menu);
		if (_back is not null)
		{
			_covered?.Invoke(menu);
		}
		if (_map is not null && GodotObject.IsInstanceValid(_map))
		{
			float high = _map.GetViewportRect().Size.Y;
			(Vector2 centre, float lobby) = Aim(now, high);
			(float tilt, float height, System.Numerics.Vector2 offset) = _arrival.Camera(seconds, lobby);
			_map.View = (centre + new Vector2(offset.X, offset.Y), CMapCamera.ZoomAt(height, high));
			_map.Tilt = tilt;
			_map.Focus = _arrival.Focus(seconds);
		}
		for (int g = 0; g < _groups.Count; g++)
		{
			for (int k = 0; k < _groups[g].Count; k++)
			{
				(Control element, Vector2 place) = _groups[g][k];
				(System.Numerics.Vector2 offset, float alpha, _) = _arrival.Element(g, k, seconds);
				element.Position = place + new Vector2(offset.X, offset.Y);
				element.Modulate = new Color(element.Modulate, alpha);
			}
		}
		if (_back is not null ? !_fade.Moving(now) : !_come.Moving(now) && !_fade.Moving(now) && _before is null)
		{
			Finish();
		}
	}

	/// <summary>
	/// Everything put where it ends at once: the menu gone, the camera at the lobby's view, the elements in place - or, on the way
	/// back, the menu there and the lobby put away.
	/// </summary>
	public void Finish()
	{
		if (!Playing)
		{
			return;
		}
		Action? back = _back;
		_back = null;
		_before = null;
		Playing = false;
		Visible = false;
		SetProcess(false);
		if (back is null)
		{
			_menu.Gone();
		}
		else
		{
			_menu.Fade(1f);
		}
		if (_map is not null && GodotObject.IsInstanceValid(_map))
		{
			_map.Tilt = 0f;
			_map.Focus = (0f, 0f);
			_map.View = _target;
		}
		foreach (List<(Control Element, Vector2 Place)> group in _groups)
		{
			foreach ((Control element, Vector2 place) in group)
			{
				element.Position = place;
				element.Modulate = new Color(element.Modulate, 1f);
			}
		}
		back?.Invoke();
	}
}
