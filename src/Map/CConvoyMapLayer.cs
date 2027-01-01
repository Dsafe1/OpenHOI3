using System.Collections.Generic;
using Godot;

namespace OpenHOI3.Map;

/// <summary>
/// What the convoy tool draws over the map: a disc on each harbour that may be clicked, the line of a way, and the box
/// drawn over seas. It is told what to draw in the map's coordinates and reads nothing of the game, so it is drawn while
/// hours run as well. All of it keeps its size on the screen at every zoom, drawn a map's width to either side too. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed partial class CConvoyMapLayer : Node2D
{
	/// <summary>How near the pointer has to be to a disc to mean it, in pixels of the screen.</summary>
	private const float Reach = 14f;

	private static readonly Color Edge = new(0.05f, 0.05f, 0.05f, 0.9f);

	private readonly List<(int Harbour, Vector2 At, Color Colour)> _harbours = new();
	private readonly CConvoyHarbourDiscs _discs = new();
	private Vector2[] _way = System.Array.Empty<Vector2>();
	private Color _wayColour = Colors.White;
	private Rect2? _box;
	private Vector2[] _inBox = System.Array.Empty<Vector2>();
	private Color _boxColour;
	private float _mapWidth;
	private float _scale;

	public void Setup(float mapWidth)
	{
		Name = "ConvoyMapLayer";
		_mapWidth = mapWidth;
		// Over the way and the box, which the layer draws itself.
		AddChild(_discs);
	}

	/// <summary>How many pixels of the screen one of the map is now.</summary>
	private float Scaled => GetGlobalTransformWithCanvas().Scale.X;

	public void ShowHarbours(IEnumerable<(int Harbour, Vector2 At, Color Colour)> harbours, int start)
	{
		_harbours.Clear();
		_harbours.AddRange(harbours);
		_discs.ShowHarbours(_harbours, start, _mapWidth);
	}

	/// <summary>The way to be seen, or none, and the harbour pointed at, or 0.</summary>
	public void ShowWay(Vector2[] way, Color colour, int pointed)
	{
		_discs.Point(pointed);
		if (_way.Length == 0 && way.Length == 0)
		{
			return;
		}
		_way = way;
		_wayColour = colour;
		QueueRedraw();
	}

	/// <summary>The box being drawn over seas, or none, with a dot on each sea it holds.</summary>
	public void ShowBox(Rect2? box, Vector2[] held, Color colour)
	{
		_box = box;
		_inBox = held;
		_boxColour = colour;
		QueueRedraw();
	}

	/// <summary>The harbour whose disc a point of the map is on or beside, the nearest of several, or 0.</summary>
	public int HarbourAt(Vector2 point)
	{
		float least = Reach / Scaled;
		int nearest = 0;
		foreach ((int harbour, Vector2 at, _) in _harbours)
		{
			for (int copy = -1; copy <= 1; copy++)
			{
				float far = point.DistanceTo(at + new Vector2(copy * _mapWidth, 0f));
				if (far < least)
				{
					least = far;
					nearest = harbour;
				}
			}
		}
		return nearest;
	}

	/// <summary>A way or a box drawn again as the map is zoomed, its lines keeping their width; the discs keep their size by themselves.</summary>
	public override void _Process(double delta)
	{
		if ((_way.Length > 0 || _box is not null) && !Mathf.IsEqualApprox(Scaled, _scale))
		{
			QueueRedraw();
		}
	}

	public override void _Draw()
	{
		_scale = Scaled;
		if (_scale <= 0f)
		{
			return;
		}
		for (int copy = -1; copy <= 1; copy++)
		{
			DrawSetTransform(new Vector2(copy * _mapWidth, 0f));
			DrawWay();
			DrawBox();
		}
	}

	private void DrawBox()
	{
		if (_box is not { } box)
		{
			return;
		}
		DrawRect(box, _boxColour with { A = 0.15f });
		DrawRect(box, Edge, filled: false, 4f / _scale);
		DrawRect(box, _boxColour, filled: false, 2f / _scale);
		foreach (Vector2 sea in _inBox)
		{
			DrawCircle(sea, 4f / _scale, Edge);
			DrawCircle(sea, 2.5f / _scale, _boxColour);
		}
	}

	private void DrawWay()
	{
		if (_way.Length < 2)
		{
			return;
		}
		DrawPolyline(_way, Edge, 8f / _scale, antialiased: true);
		DrawPolyline(_way, _wayColour, 4f / _scale, antialiased: true);
	}
}
