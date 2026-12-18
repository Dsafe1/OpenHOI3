using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Interface.Frontend;
using OpenHOI3.Interface.Map;
using OpenHOI3.Map;

namespace OpenHOI3.FrontEnd;

/// <summary>
/// The lobby's arrival as a mod declares it (<c>docs/mechanics/frontendlook.md</c>, section 7), played from Single
/// Player: the main menu faded off the map, the map's camera brought up from low and leant back to the lobby's view,
/// and the lobby's elements brought in by groups. Nothing is pressed until it is over: a pane over the screen takes the
/// mouse.
/// </summary>
public partial class CLobbyEntrance : Control
{
	private CLobbyArrival _arrival = null!;
	private Control _menu = null!;
	private CMapView? _map;
	private readonly List<List<(Control Element, Vector2 Place)>> _groups = new();
	private (Vector2 Centre, float Zoom) _target;
	private float _targetHeight;
	private ulong _startedAt;

	/// <summary>Its frames and the longest of them, printed as it ends: a frame held there stops the camera.</summary>
	private int _frames;
	private double _longest;
	private double _longestAt;
	private int _over50;

	/// <summary>Whether it is still playing.</summary>
	public bool Playing { get; private set; }

	public override void _Ready()
	{
		Name = "LobbyEntrance";
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		Visible = false;
	}

	/// <summary>
	/// Begun with the lobby already open on its view: the menu still shown over it, faded from here; each group's
	/// elements found by name among <paramref name="holders"/> - the lobby's windows - and reported where none has one.
	/// </summary>
	public void Begin(CLobbyLook look, Control menu, CMapView? map, IReadOnlyList<Node> holders)
	{
		_arrival = new CLobbyArrival(look);
		_menu = menu;
		_map = map;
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
		if (_map is not null)
		{
			_target = _map.View;
			_targetHeight = CMapCamera.HeightAt(_target.Zoom, _map.GetViewportRect().Size.Y);
		}
		_startedAt = Time.GetTicksUsec();
		Playing = true;
		Visible = true;
		SetProcess(true);
		Step(0);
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
		double seconds = (Time.GetTicksUsec() - _startedAt) / 1_000_000d;
		_frames++;
		if (delta > _longest)
		{
			_longest = delta;
			_longestAt = seconds;
		}
		if (delta > 0.05)
		{
			_over50++;
		}
		Step(seconds);
	}

	private void Step(double seconds)
	{
		float menu = _arrival.Menu(seconds);
		_menu.Modulate = new Color(1, 1, 1, menu);
		if (menu <= 0f && _menu.Visible)
		{
			_menu.Visible = false;
			_menu.Modulate = Colors.White;
		}
		if (_map is not null && GodotObject.IsInstanceValid(_map))
		{
			(float tilt, float height, System.Numerics.Vector2 offset) = _arrival.Camera(seconds, _targetHeight);
			_map.View = (_target.Centre + new Vector2(offset.X, offset.Y), CMapCamera.ZoomAt(height, _map.GetViewportRect().Size.Y));
			_map.Tilt = tilt;
			(float blur, float dark) = _arrival.Focus(seconds);
			_map.Focus = (blur, dark);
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
		if (_arrival.Over(seconds))
		{
			Finish();
		}
	}

	/// <summary>Everything put where it ends at once: the menu gone, the camera at the lobby's view, the elements in place.</summary>
	public void Finish()
	{
		if (!Playing)
		{
			return;
		}
		Playing = false;
		GD.Print($"Lobby's arrival: {_frames} frames, the longest {_longest * 1000:0} ms at {_longestAt:0.00} s, {_over50} over 50 ms.");
		_frames = 0;
		_longest = 0;
		_over50 = 0;
		Visible = false;
		SetProcess(false);
		_menu.Visible = false;
		_menu.Modulate = Colors.White;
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
	}
}
