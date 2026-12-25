using System.Collections.Generic;
using System.Text.Json;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;

namespace OpenHOI3.Ui;

/// <summary>
/// One marker on the map (<c>docs/mechanics/uilanguage.md</c>, section 11.7): a declared <c>marker</c>'s content, laid out
/// and drawn by a surface as a window's is, with the <c>data</c> of the one thing it marks. **What stands on the map is
/// this node, not a control**: a control's place is snapped to whole units of its parent's - the map's, each many of the
/// screen's pixels close in, which had the markers step as the map moved - where a node's is as exact as the camera's.
/// It is scaled against the camera, so a unit in it is one of the interface's.
/// </summary>
public partial class CUiMarkerSeat : Node2D
{
	private string _data = "";
	private Vector2 _laid = new(-1f, -1f);
	private Vector2 _offset;

	/// <summary>The marker as it is laid out and drawn: a window of no file.</summary>
	public CGuiWindow Window { get; private init; } = null!;

	/// <summary>Where what it marks is, on the middle copy of the map.</summary>
	public Vector2 Place { get; set; }

	/// <summary>Whether it has been there to be seen: it comes once, and brought back into the view with the map it is there.</summary>
	public bool Seen { get; set; }

	/// <summary>How far from its place a click is a click on what it marks, in units.</summary>
	public float Reach { get; private set; }

	/// <summary>How far from its place it may draw, in units: past the view by as much, it is not there.</summary>
	public float Span => _laid.Length() / 2f + _offset.Length() + Past;

	/// <summary>Room for what hangs outside a marker's own box: its shadow, its light, the way of an attack.</summary>
	private const float Past = 80f;

	private const string DefaultReach = "24";

	/// <summary>A marker of a name, or null where no mod declares it, or its declaration failed.</summary>
	public static CUiMarkerSeat? Make(CGuiContext context, string name)
	{
		if (context.UiLanguage?.Set.FindMarker(name) is not { } declared)
		{
			return null;
		}
		var window = new CGuiWindow();
		window.Initialise(new CGuiWindowType { Name = name }, context);
		var seat = new CUiMarkerSeat { Name = name, Window = window, Visible = false };
		seat.TakeKeys(declared.Props, context.UiLanguage);
		seat.AddChild(window);
		return seat;
	}

	private void TakeKeys(CUiProps props, CUiClient client)
	{
		Reach = (float)(props.Get("reach") is { } reach ? client.Look.NumberOf(reach)
			: double.Parse(DefaultReach, System.Globalization.CultureInfo.InvariantCulture));
		if (props.Get("lift") is { } lift && props.Get("lifts") is { Items.Count: 2 } lifts)
		{
			(_lift, _liftFrom, _liftTo) = ((float)client.Look.NumberOf(lift), (float)client.Look.NumberOf(lifts.Items[0]), (float)client.Look.NumberOf(lifts.Items[1]));
		}
		if (props.Get("offset") is { Items.Count: 2 } offset)
		{
			_offset = new Vector2((float)client.Look.NumberOf(offset.Items[0]), (float)client.Look.NumberOf(offset.Items[1]));
		}
	}

	/// <summary>Its own box, in units, once it has been laid out.</summary>
	public Vector2 Size => _laid.X > 0f ? _laid : Vector2.Zero;

	/// <summary>Drawn so clear, whole at 1.</summary>
	public void FadeTo(float clear)
	{
		if (clear != _clear)
		{
			_clear = clear;
			Modulate = new Color(1f, 1f, 1f, clear);
		}
	}

	private float _clear = 1f;

	private float _lift, _liftFrom, _liftTo;

	/// <summary>How far over its place it stands with the camera at a height, in units: none close by, where it would lie on a counter.</summary>
	public float LiftAt(float height) => _lift == 0f ? 0f : _lift * (1f - Interface.Map.CAlliedBattles.ClearAt(height, _liftFrom, _liftTo));

	/// <summary>What it says of the thing marked; the same as it had, nothing is laid out again.</summary>
	public void Take(IReadOnlyDictionary<string, object> data)
	{
		string json = JsonSerializer.Serialize(data);
		if (json != _data)
		{
			_data = json;
			Window.OwnSurface?.TakeData(json);
		}
	}

	/// <summary>Put at a point of the map, or so many units over it, and shown, a unit of it so many of the map's pixels.</summary>
	public void Stand(Vector2 at, float unit, float lift = 0f)
	{
		at.Y -= lift * unit;
		if (Window.OwnSurface is { } surface && surface.LaidSize != _laid)
		{
			_laid = surface.LaidSize;
			Window.MoveTo(_offset - _laid / 2f);
		}
		Position = at;
		Scale = new Vector2(unit, unit);
		if (!Visible)
		{
			Window.MotionHeld = Seen;
			Seen = true;
			Visible = true;
		}
	}

	/// <summary>What it marked is over: its way out played where it has one and it is seen, then freed.</summary>
	public void Leave()
	{
		float length = IsVisibleInTree() ? Window.OwnSurface?.Go() ?? 0f : 0f;
		if (length <= 0f)
		{
			QueueFree();
			return;
		}
		CGuiWindow.FreeAfter(this, length);
	}
}
