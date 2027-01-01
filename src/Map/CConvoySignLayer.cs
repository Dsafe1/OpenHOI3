using System;
using System.Collections.Generic;
using Godot;

namespace OpenHOI3.Map;

/// <summary>
/// What stands on the sea in the supply and the naval map mode for a country's own convoys: a sign on each sea it marked -
/// a yellow triangle to avoid, a red disc with a white bar never to enter, since the naval mode colours the sea red,
/// yellow and green for reasons of its own - and, seen from so far that the arrows' band is a thread, the ways of its own
/// convoys once more as a line that keeps its width. Told what to draw, it reads nothing of the game. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed partial class CConvoySignLayer : Node2D
{
	/// <summary>
	/// Under this many pixels to one of the map the ways are drawn. The arrows' band is four of the map wide and its picture
	/// fills about half of that, so that it is then a thread of under four pixels.
	/// </summary>
	private const float Far = 1.9f;

	private static readonly Color Edge = new(0.05f, 0.05f, 0.05f, 0.9f);
	private static readonly Color Way = new(0.93f, 0.93f, 0.93f);

	private readonly CSeaSigns _signs = new();
	private IReadOnlyList<Vector2[]> _ways = Array.Empty<Vector2[]>();
	private float _mapWidth;
	private float _scale;

	public void Setup(float mapWidth)
	{
		Name = "ConvoySignLayer";
		_mapWidth = mapWidth;
		// Over the ways, which the layer draws itself.
		AddChild(_signs);
	}

	public void ShowStanding((Vector2 At, bool Never)[] signs, IReadOnlyList<Vector2[]> ways)
	{
		_signs.ShowSigns(signs, _mapWidth);
		_ways = ways;
		QueueRedraw();
	}

	private float Scaled => GetGlobalTransformWithCanvas().Scale.X;

	public override void _Process(double delta)
	{
		// The signs keep their size by themselves; the ways are redrawn for theirs.
		if (_ways.Count > 0 && !Mathf.IsEqualApprox(Scaled, _scale))
		{
			QueueRedraw();
		}
	}

	public override void _Draw()
	{
		_scale = Scaled;
		if (_scale is <= 0f or >= Far)
		{
			return;
		}
		for (int copy = -1; copy <= 1; copy++)
		{
			DrawSetTransform(new Vector2(copy * _mapWidth, 0f));
			foreach (Vector2[] way in _ways)
			{
				DrawWay(way);
			}
		}
	}

	private void DrawWay(Vector2[] way)
	{
		if (way.Length < 2)
		{
			return;
		}
		DrawPolyline(way, Edge, 6.5f / _scale, antialiased: true);
		DrawPolyline(way, Way, 3.5f / _scale, antialiased: true);
		// The head: where it goes to, a little longer than wide, turned as the way comes in.
		Vector2 tip = way[^1];
		Vector2 along = Vector2.Zero;
		for (int back = way.Length - 2; back >= 0 && along.Length() * _scale < 8f; back--)
		{
			along = tip - way[back];
		}
		along = along.Normalized() / _scale;
		Vector2 across = along.Orthogonal();
		DrawColoredPolygon(new[] { tip + along * 3f, tip - along * 11f + across * 7.5f, tip - along * 11f - across * 7.5f }, Edge);
		DrawColoredPolygon(new[] { tip + along * 1f, tip - along * 9.5f + across * 5.5f, tip - along * 9.5f - across * 5.5f }, Way);
	}
}
