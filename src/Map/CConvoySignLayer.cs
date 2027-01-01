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
	/// <summary>A sign's half width in pixels of the screen, from the far view to the near.</summary>
	private const float SmallSign = 5f;
	private const float LargeSign = 11f;

	/// <summary>
	/// Under this many pixels to one of the map the ways are drawn. The arrows' band is four of the map wide and its picture
	/// fills about half of that, so that it is then a thread of under four pixels.
	/// </summary>
	private const float Far = 1.9f;

	private static readonly Color Edge = new(0.05f, 0.05f, 0.05f, 0.9f);
	private static readonly Color Avoid = new(1f, 0.88f, 0.1f);
	private static readonly Color Never = new(0.85f, 0.05f, 0.08f);
	private static readonly Color Way = new(0.93f, 0.93f, 0.93f);

	private (Vector2 At, bool Never)[] _signs = Array.Empty<(Vector2, bool)>();
	private IReadOnlyList<Vector2[]> _ways = Array.Empty<Vector2[]>();
	private float _mapWidth;
	private float _scale;

	public void Setup(float mapWidth)
	{
		Name = "ConvoySignLayer";
		_mapWidth = mapWidth;
	}

	public void ShowStanding((Vector2 At, bool Never)[] signs, IReadOnlyList<Vector2[]> ways)
	{
		_signs = signs;
		_ways = ways;
		QueueRedraw();
	}

	private float Scaled => GetGlobalTransformWithCanvas().Scale.X;

	public override void _Process(double delta)
	{
		if (!Mathf.IsEqualApprox(Scaled, _scale))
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
		float sign = Mathf.Clamp(6f * _scale, SmallSign, LargeSign) / _scale;
		for (int copy = -1; copy <= 1; copy++)
		{
			DrawSetTransform(new Vector2(copy * _mapWidth, 0f));
			if (_scale < Far)
			{
				foreach (Vector2[] way in _ways)
				{
					DrawWay(way);
				}
			}
			foreach ((Vector2 at, bool never) in _signs)
			{
				if (never)
				{
					DrawNever(at, sign);
				}
				else
				{
					DrawAvoid(at, sign);
				}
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

	private void DrawNever(Vector2 at, float size)
	{
		DrawCircle(at, size * 1.15f, Edge, antialiased: true);
		DrawCircle(at, size, Never, antialiased: true);
		DrawRect(new Rect2(at - new Vector2(size * 0.62f, size * 0.2f), new Vector2(size * 1.24f, size * 0.4f)), Colors.White);
	}

	private void DrawAvoid(Vector2 at, float size)
	{
		DrawColoredPolygon(Triangle(at, size * 1.3f), Edge);
		DrawColoredPolygon(Triangle(at, size * 0.95f), Avoid);
		DrawRect(new Rect2(at - new Vector2(size * 0.11f, size * 0.42f), new Vector2(size * 0.22f, size * 0.5f)), Edge);
		DrawRect(new Rect2(at + new Vector2(-size * 0.11f, size * 0.2f), new Vector2(size * 0.22f, size * 0.2f)), Edge);
	}

	private static Vector2[] Triangle(Vector2 at, float size) => new[]
	{
		at + new Vector2(0f, -size), at + new Vector2(size, size * 0.72f), at + new Vector2(-size, size * 0.72f),
	};
}
