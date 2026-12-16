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
		Square = new(1f, 1f, 1f, 0.9f), Wrong = new(1f, 0.25f, 0.2f), Edge = new(0f, 0f, 0f, 0.85f);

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

	private IReadOnlyList<(int X, int Y)> _brush = Array.Empty<(int, int)>();
	private IReadOnlyList<(int X, int Y, Color Colour)> _proposed = Array.Empty<(int, int, Color)>();
	private (EMapPoint Kind, int Nth, Vector2 At)? _dragged;

	/// <summary>The pixels the brush would paint where the mouse is, outlined.</summary>
	public void ShowBrush(IReadOnlyList<(int X, int Y)> pixels)
	{
		if (!pixels.SequenceEqual(_brush))
		{
			_brush = pixels;
			QueueRedraw();
		}
	}

	/// <summary>The pixels Mend proposes, each in the colour of what it would be.</summary>
	public void ShowProposed(IReadOnlyList<(int X, int Y, Color Colour)> pixels)
	{
		_proposed = pixels;
		QueueRedraw();
	}

	private Vector2[] _borders = Array.Empty<Vector2>(), _chosen = Array.Empty<Vector2>();
	private IReadOnlyCollection<int> _part = Array.Empty<int>();
	private (Vector2 From, Vector2 To)? _cut;

	/// <summary>The borders of provinces whose shape was changed, as they are now: the map draws them as they were read. And those of the one worked on.</summary>
	public void ShowBorders(IEnumerable<int> changed, int chosen)
	{
		_borders = changed.Where(_facts.OnMap).SelectMany(Outline).ToArray();
		_chosen = _facts.OnMap(chosen) ? Outline(chosen).ToArray() : Array.Empty<Vector2>();
		QueueRedraw();
	}

	/// <summary>Each side of a province's pixels another lies beyond, its two ends.</summary>
	private IEnumerable<Vector2> Outline(int id)
	{
		foreach (int at in _facts.Pixels(id))
		{
			int x = at % _facts.Map.Width, y = at / _facts.Map.Width;
			float left = x, top = _facts.Map.Height - 1 - y;
			if (_facts.ProvinceAt(x - 1, y) != id)
			{
				yield return new Vector2(left, top);
				yield return new Vector2(left, top + 1);
			}
			if (_facts.ProvinceAt(x + 1, y) != id)
			{
				yield return new Vector2(left + 1, top);
				yield return new Vector2(left + 1, top + 1);
			}
			if (_facts.ProvinceAt(x, y + 1) != id)
			{
				yield return new Vector2(left, top);
				yield return new Vector2(left + 1, top);
			}
			if (_facts.ProvinceAt(x, y - 1) != id)
			{
				yield return new Vector2(left, top + 1);
				yield return new Vector2(left + 1, top + 1);
			}
		}
	}

	/// <summary>The part of a province that is to be one of its own, and the line it is being cut along.</summary>
	public void ShowPart(IReadOnlyCollection<int> part, (Vector2 From, Vector2 To)? cut)
	{
		if (!ReferenceEquals(part, _part) || cut != _cut)
		{
			(_part, _cut) = (part, cut);
			QueueRedraw();
		}
	}

	private void Shapes(float pixel)
	{
		foreach (int at in _part)
		{
			DrawRect(new Rect2(at % _facts.Map.Width, _facts.Map.Height - 1 - at / _facts.Map.Width, 1, 1), Part);
		}
		if (_borders.Length > 0)
		{
			DrawMultiline(_borders, Edge, 4 * pixel);
			DrawMultiline(_borders, Changed, 2 * pixel);
		}
		if (_chosen.Length > 0)
		{
			DrawMultiline(_chosen, Edge, 5 * pixel);
			DrawMultiline(_chosen, Text, 2.5f * pixel);
		}
		if (_cut is { } line)
		{
			DrawLine(line.From, line.To, Edge, 5 * pixel);
			DrawLine(line.From, line.To, Wrong, 2.5f * pixel);
		}
	}

	private IReadOnlyList<(int At, Color Colour)> _river = Array.Empty<(int, Color)>();
	private IReadOnlyList<(Vector2[] Line, Color Colour, Vector2? Met)> _walks = Array.Empty<(Vector2[], Color, Vector2?)>();
	private IReadOnlyList<(Vector2[] Line, Color Colour, Rect2 Box)> _crossings = Array.Empty<(Vector2[], Color, Rect2)>();

	/// <summary>Of the map what was seen, and about it, as the borders were last drawn: beyond it they are drawn again.</summary>
	private Rect2 _drawnFor;

	/// <summary>The zoom from which a border that is a plain river crossing is drawn: further off it is the river's own line.</summary>
	private const float CrossingsFrom = 2.5f;

	/// <summary>The pixels of a river being drawn, or of the stretch chosen.</summary>
	public void ShowRiver(IReadOnlyList<(int At, Color Colour)> pixels)
	{
		if (!pixels.SequenceEqual(_river))
		{
			_river = pixels;
			QueueRedraw();
		}
	}

	/// <summary>The lines the crossings of a province are judged by, each with the river pixel it meets.</summary>
	public void ShowWalks(IReadOnlyList<(Vector2[] Line, Color Colour, Vector2? Met)> walks)
	{
		if (walks.Count != _walks.Count || walks.Where((walk, nth) => walk.Colour != _walks[nth].Colour || walk.Met != _walks[nth].Met || !walk.Line.SequenceEqual(_walks[nth].Line)).Any())
		{
			_walks = walks;
			QueueRedraw();
		}
	}

	/// <summary>The borders by what they are to who crosses them.</summary>
	public void ShowCrossings(IReadOnlyList<(Vector2[] Line, Color Colour, Rect2 Box)> borders)
	{
		if (borders.Count > 0 || _crossings.Count > 0)
		{
			_crossings = borders;
			QueueRedraw();
		}
	}

	private Rect2 Seen() => GetViewportTransform().AffineInverse() * GetViewportRect();

	private void Rivers(float pixel)
	{
		if (_crossings.Count > 0)
		{
			Rect2 seen = Seen();
			_drawnFor = seen.GrowIndividual(seen.Size.X / 2, seen.Size.Y / 2, seen.Size.X / 2, seen.Size.Y / 2);
			foreach (IGrouping<Color, (Vector2[] Line, Color Colour, Rect2 Box)> kind in _crossings.Where(one => _drawnFor.Intersects(one.Box, includeBorders: true)).GroupBy(one => one.Colour))
			{
				if (_drawnAt < CrossingsFrom && kind.Key == PlainCrossing)
				{
					continue;
				}
				Vector2[] lines = kind.SelectMany(one => one.Line).ToArray();
				DrawMultiline(lines, Edge, 4.5f * pixel);
				DrawMultiline(lines, kind.Key, 2.5f * pixel);
			}
		}
		foreach ((int at, Color colour) in _river)
		{
			DrawRect(new Rect2(at % _facts.Map.Width, _facts.Map.Height - 1 - at / _facts.Map.Width, 1, 1), colour);
		}
		foreach ((Vector2[] line, Color colour, Vector2? met) in _walks)
		{
			DrawPolyline(line, Edge, 8f * pixel);
			DrawPolyline(line, colour, 4.5f * pixel);
		}
		foreach (Vector2 met in _walks.Where(walk => walk.Met is not null).Select(walk => walk.Met!.Value).Distinct())
		{
			DrawArc(met, MarkPixels * 3 * pixel, 0, Mathf.Tau, 24, Edge, LinePixels * 4.5f * pixel);
			DrawArc(met, MarkPixels * 3 * pixel, 0, Mathf.Tau, 24, Wrong, LinePixels * 2.5f * pixel);
		}
	}

	private static readonly Color PlainCrossing = Godotly(OpenHOI3.Interface.MapInspect.CInspectorViews.BorderColour(ERiverBorder.River)!.Value);

	private static Color Godotly(OpenHOI3.Sim.CColor colour) => new(colour.R, colour.G, colour.B);

	private static readonly Color Changed = new(1f, 0.9f, 0.15f), Part = new(1f, 0.1f, 0.8f, 0.5f);

	/// <summary>A point in the mouse's hand: marked there, and not where it stands.</summary>
	/// <param name="at">On the map as drawn.</param>
	public void ShowDragged((EMapPoint Kind, int Nth, Vector2 At)? point)
	{
		if (point != _dragged)
		{
			_dragged = point;
			QueueRedraw();
		}
	}

	private void Pixels(float pixel)
	{
		Rect2 seen = GetViewportTransform().AffineInverse() * GetViewportRect();
		foreach ((int x, int y, Color colour) in _proposed)
		{
			var at = new Rect2(x, _facts.Map.Height - 1 - y, 1, 1);
			if (seen.Intersects(at))
			{
				DrawRect(at, colour);
				DrawRect(at, Text, filled: false, pixel);
			}
		}
		var under = _brush.ToHashSet();
		foreach ((int x, int y) in _brush)
		{
			float left = x, top = _facts.Map.Height - 1 - y;
			void Side((int, int) beside, Vector2 from, Vector2 to)
			{
				if (!under.Contains(beside))
				{
					DrawLine(from, to, Edge, 3 * pixel);
					DrawLine(from, to, Text, pixel);
				}
			}
			Side((x - 1, y), new Vector2(left, top), new Vector2(left, top + 1));
			Side((x + 1, y), new Vector2(left + 1, top), new Vector2(left + 1, top + 1));
			Side((x, y + 1), new Vector2(left, top), new Vector2(left + 1, top));
			Side((x, y - 1), new Vector2(left, top + 1), new Vector2(left + 1, top + 1));
		}
	}

	/// <summary>Where a point is marked: in the mouse's hand, or where it stands.</summary>
	private Vector2 Place(EMapPoint kind, int nth, double x, double y) => _dragged is { } held && held.Kind == kind && held.Nth == nth ? held.At : At(x, y);

	public override void _Process(double delta)
	{
		// Kept one size on the screen: drawn again as the zoom changes, and not otherwise.
		if (GetViewportTransform().Scale.X != _drawnAt || _crossings.Count > 0 && !_drawnFor.Encloses(Seen()))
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
		Pixels(pixel);
		Shapes(pixel);
		Rivers(pixel);
		if (_facts.OnMap(_province))
		{
			if (_facts.IsLand(_province))
			{
				CMapPosition text = _facts.Text(_province);
				const int half = CTerrainReader.Window / 2;
				// From ten west and ten south of the point, twenty each way: the pixels' outer edges.
				var corner = new Vector2(text.X - half, map.Height - (text.Y + half));
				DrawRect(new Rect2(corner, new Vector2(CTerrainReader.Window, CTerrainReader.Window)), Square, filled: false, LinePixels * pixel);
				for (int nth = 0; nth < _facts.Buildings(_province).Count; nth++)
				{
					CBuildingPosition building = _facts.Buildings(_province)[nth];
					bool far = CMapChecks.Away(_facts.Shape(_province), building.X, building.Y) > CMapChecks.BuildingReach;
					Mark(Place(EMapPoint.Building, nth, building.X, building.Y), far ? Wrong : building.Building == "naval_base" ? Port : Building, building.Building, pixel);
					if (far)
					{
						DrawLine(At(_facts.Shape(_province).CentreX, _facts.Shape(_province).CentreY), At(building.X, building.Y), Wrong, LinePixels * pixel);
					}
				}
			}
			CMapPosition name = _facts.Text(_province), unit = _facts.Unit(_province);
			Mark(Place(EMapPoint.Name, 0, name.X, name.Y), Text, "name", pixel);
			Mark(Place(EMapPoint.Units, 0, unit.X, unit.Y), _facts.Rivers.UnitsOnRiver(_province) ? Wrong : Unit, _facts.Rivers.UnitsOnRiver(_province) ? "units, on a river" : "units", pixel);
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
		DrawCircle(at, (MarkPixels + 1.5f) * pixel, Edge);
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
			DrawStringOutline(_font, Vector2.Zero, name, HorizontalAlignment.Left, -1, FontSize, 8, Edge);
			DrawString(_font, Vector2.Zero, name, HorizontalAlignment.Left, -1, FontSize, colour);
		}
		DrawSetTransform(Vector2.Zero);
	}
}
