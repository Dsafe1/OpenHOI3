using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.MapInspector;

/// <summary>
/// What the map inspector marks on the map for the province chosen (<c>docs/mapinspector.md</c>, section 4): the points
/// positions.txt gives it, each with its name, the square its terrain is counted in, its pieces, and the place of the
/// finding chosen. A child of the map, so its coordinates are map pixels; its marks keep their size on the screen.
/// </summary>
public partial class CMapInspectorLayer : Node2D
{
	private const string FontPath = "res://fonts/LiberationSans-Bold.ttf";
	private const int FontSize = 32;
	private const float TextPixels = 13f, MarkPixels = 4f, LinePixels = 1.6f;

	/// <summary>The zoom from which the names are written: further off they lie on top of each other.</summary>
	private const float NamesFrom = 10f;

	private static readonly Color Unit = new(1f, 0.85f, 0.2f), Text = new(1f, 1f, 1f), Building = new(0.5f, 0.9f, 1f), Port = new(0.35f, 0.65f, 1f),
		Square = new(1f, 1f, 1f, 0.9f), Wrong = new(1f, 0.25f, 0.2f), Outline = new(0f, 0f, 0f, 0.85f);

	private CMapFacts _facts = null!;
	private Font? _font;
	private int _province;
	private (int X, int Y)? _spot;
	private float _drawnAt;

	public void Setup(CMapFacts facts)
	{
		_facts = facts;
		_font = GD.Load<FontFile>(FontPath);
		Name = "MapInspectorLayer";
		ZIndex = 50;
	}

	/// <param name="province">The province whose points are marked, 0 for none.</param>
	/// <param name="spot">The pixel a finding is at, y counting north, or null.</param>
	public void Show(int province, (int X, int Y)? spot)
	{
		_province = province;
		_spot = spot;
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		// Kept one size on the screen: drawn again as the zoom changes, and not otherwise.
		if (GetViewportTransform().Scale.X != _drawnAt)
		{
			QueueRedraw();
		}
	}

	/// <summary>A place of positions.txt, y counting north, on the 2D map, whose rows count down.</summary>
	private Vector2 At(double x, double y) => new((float)x + 0.5f, _facts.Map.Height - 0.5f - (float)y);

	public override void _Draw()
	{
		_names.Clear();
		_drawnAt = GetViewportTransform().Scale.X;
		float pixel = 1f / Math.Max(0.01f, _drawnAt);
		CMap map = _facts.Map;
		if (_facts.OnMap(_province))
		{
			if (_facts.IsLand(_province))
			{
				CMapPosition text = map.TextPositions[_province];
				const int half = CTerrainReader.Window / 2;
				// From ten west and ten south of the point, twenty each way: the pixels' outer edges.
				var corner = new Vector2(text.X - half, map.Height - (text.Y + half));
				DrawRect(new Rect2(corner, new Vector2(CTerrainReader.Window, CTerrainReader.Window)), Square, filled: false, LinePixels * pixel);
				foreach (CBuildingPosition building in map.BuildingPositions[_province])
				{
					bool far = CMapChecks.Away(map.Shapes[_province], building.X, building.Y) > CMapChecks.BuildingReach;
					Mark(At(building.X, building.Y), far ? Wrong : building.Building == "naval_base" ? Port : Building, building.Building, pixel);
					if (far)
					{
						DrawLine(At(map.Shapes[_province].CentreX, map.Shapes[_province].CentreY), At(building.X, building.Y), Wrong, LinePixels * pixel);
					}
				}
			}
			CMapPosition name = map.TextPositions[_province], unit = map.Positions[_province];
			Mark(At(name.X, name.Y), Text, "name", pixel);
			Mark(At(unit.X, unit.Y), Unit, "units", pixel);
			foreach (CMapPiece piece in _facts.Pieces(_province).Skip(1).Where(piece => piece.Pixels < CMapChecks.Stray))
			{
				DrawArc(At(piece.X, piece.Y), MarkPixels * 3 * pixel, 0, Mathf.Tau, 24, Wrong, LinePixels * pixel);
			}
		}
		Names(pixel);
		if (_spot is { } spot)
		{
			DrawArc(At(spot.X, spot.Y), MarkPixels * 5 * pixel, 0, Mathf.Tau, 32, Wrong, LinePixels * 2 * pixel);
		}
	}

	private void Mark(Vector2 at, Color colour, string name, float pixel)
	{
		DrawCircle(at, (MarkPixels + 1.5f) * pixel, Outline);
		DrawCircle(at, MarkPixels * pixel, colour);
		_names.Add((at, colour, name));
	}

	private readonly List<(Vector2 At, Color Colour, string Name)> _names = new();

	/// <summary>The points' names beside them, from the top down, one that would lie on another's moved below it.</summary>
	private void Names(float pixel)
	{
		if (_font is null || _drawnAt < NamesFrom)
		{
			return;
		}
		float scale = TextPixels * pixel / FontSize, line = (TextPixels + 1) * pixel;
		var written = new List<Rect2>();
		foreach ((Vector2 at, Color colour, string name) in _names.OrderBy(one => one.At.Y).ThenBy(one => one.At.X))
		{
			float wide = _font.GetStringSize(name, HorizontalAlignment.Left, -1, FontSize).X * scale;
			var place = new Rect2(at + new Vector2(7f, 4.5f - TextPixels) * pixel, new Vector2(wide, line));
			while (written.FirstOrDefault(other => other.Intersects(place)) is { Size.X: > 0 } other)
			{
				place.Position = new Vector2(place.Position.X, other.End.Y + 0.01f * pixel);
			}
			written.Add(place);
			DrawSetTransform(place.Position + new Vector2(0, TextPixels * pixel), 0f, new Vector2(scale, scale));
			DrawStringOutline(_font, Vector2.Zero, name, HorizontalAlignment.Left, -1, FontSize, 8, Outline);
			DrawString(_font, Vector2.Zero, name, HorizontalAlignment.Left, -1, FontSize, colour);
		}
		DrawSetTransform(Vector2.Zero);
	}
}
