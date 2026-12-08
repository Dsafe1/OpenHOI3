using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Map;
using OpenHOI3.Sim;

namespace OpenHOI3.Screens;

/// <summary>
/// What a Wiki map scene draws over its land (<c>docs/mechanics/wiki.md</c>, section 5a), drawn into the picture's own
/// off-screen view with the land, so that it is in the picture the window shows and in a picture of the window: paths and
/// arrows under the counters, the counters - the game's own, through <c>counter.fx</c> as the map draws them, in their
/// side's colour, fanned in a stack with the stack's words under it - and over all the labels, their capitals a height in
/// map pixels, edged dark. Every layer of those kinds in order, and nothing for a layer of a kind it does not know.
/// </summary>
public sealed partial class CWikiMapOverlay : Node2D
{
	private const string FontPath = "res://fonts/LiberationSans-Bold.ttf";

	/// <summary>A capital's height over a font's size: Liberation Sans's, near enough.</summary>
	private const float CapitalShare = 0.7f;

	/// <summary>The dark the overlays are edged in.</summary>
	private static readonly Color Ink = new(0.06f, 0.06f, 0.07f, 0.92f);

	/// <summary>The far counter and the interface its pictures are found in, or null to draw a counter plainly.</summary>
	public Func<(CCounterKind Kind, CGuiContext Gui)?> Counters { get; set; } = () => null;

	/// <summary>A sprite of the interface's by name - <c>GFX_counter_</c> and a unit type - for a counter drawn plainly.</summary>
	public Func<string, Texture2D?> Picture { get; set; } = _ => null;

	/// <summary>
	/// A counter's height in pixels of the window's scale, where it is fixed - a video's (<c>video.md</c>, section 4, <i>The
	/// choices</i>) - or null for one worked out from how close the stacks stand.
	/// </summary>
	public float? CounterHeight { get; set; }

	/// <summary>
	/// Whether the counters are drawn to stand out over the map's terrain, as a video's are: a shadow under each, a dark edge
	/// about it and its plate a little lighter than its colour.
	/// </summary>
	public bool Bold { get; set; }

	/// <summary>How much lighter a bold counter's plate is: its colour this far toward white.</summary>
	private const float BoldLighter = 0.18f;

	/// <summary>How much darker each plate behind a bold stack is than the one before it: its colour this far toward black.</summary>
	private const float PlateDarker = 0.2f;

	private readonly List<Rid> _items = new();
	private int _used;
	private Font? _font;

	/// <summary>The window's scale the overlays are drawn at, for a stack's plates' least shift.</summary>
	private float _em = 1f;

	/// <summary>Where each marker with a page stands in the picture, the one drawn last first.</summary>
	private readonly List<(Rect2 Area, CWikiAddress Link)> _links = new();

	/// <summary>The page of the marker under a point of the picture, in its pixels - the one drawn over the others - or none.</summary>
	public CWikiAddress? LinkAt(Vector2 point)
	{
		foreach ((Rect2 area, CWikiAddress link) in _links)
		{
			if (area.HasPoint(point))
			{
				return link;
			}
		}
		return null;
	}

	public override void _Ready()
	{
		Name = "Overlays";
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
	}

	public override void _ExitTree()
	{
		foreach (Rid item in _items)
		{
			RenderingServer.FreeRid(item);
		}
		_items.Clear();
	}

	/// <summary>
	/// Draws a moment's overlays into a picture <paramref name="size"/> pixels large showing <paramref name="visible"/>, the
	/// part of the scene's view in its texels from its north-western corner; <paramref name="em"/> the window's scale.
	/// Drawn as the picture is next drawn.
	/// </summary>
	public void Show(CWikiMapScene scene, CWikiMapMoment moment, Rect2 visible, Vector2 size, float em)
	{
		foreach (Rid item in _items)
		{
			RenderingServer.CanvasItemClear(item);
			RenderingServer.CanvasItemSetMaterial(item, new Rid());
		}
		_used = 0;
		_links.Clear();
		_font ??= GD.Load<FontFile>(FontPath);
		CWikiMapView view = scene.View;
		float perMap = size.X / Math.Max(visible.Size.X, 1e-3f);
		Vector2 Place(CWikiMapPoint point)
		{
			// The point's map pixel's centre, its row counted from the view's northern edge.
			return PlaceBetween(point.X, point.Y);
		}
		Vector2 PlaceBetween(double px, double py)
		{
			float x = (float)(px - view.X + 0.5), y = (float)(view.Y + view.Height - 1 - py + 0.5);
			return new Vector2((x - visible.Position.X) * perMap, (y - visible.Position.Y) / visible.Size.Y * size.Y);
		}
		// A marker on its way between two places stands where it is, with its fraction of a map pixel (video.md, section 4).
		Vector2 PlaceMarker(CWikiMapMarker marker) => marker.Between is { } between ? PlaceBetween(between.X, between.Y) : Place(marker.At);
		List<CWikiMapLayer> layers = scene.LayersOf(moment).ToList();
		// A counter's height: legible in an infobox, two stacks side by side standing clear where they can.
		List<System.Numerics.Vector2> stacks = layers.OfType<CWikiMapItems<CWikiMapMarker>>().SelectMany(l => l.Items)
			.Select(PlaceMarker).Distinct().Select(p => new System.Numerics.Vector2(p.X, p.Y)).ToList();
		float counter = CounterHeight is { } fixedHeight ? fixedHeight * em : CWikiMapShapes.CounterHeight(stacks, perMap, 13f * em, 24f * em);

		// Under the counters: the paths and the arrows, each kept clear of the stacks at its ends.
		Rid under = Next();
		foreach (CWikiMapLayer layer in layers)
		{
			if (layer is CWikiMapItems<CWikiMapPath> paths)
			{
				foreach (CWikiMapPath path in paths.Items.Where(p => p.Points.Count > 1))
				{
					Vector2[] points = path.Points.Select(Place).ToArray();
					float width = Math.Max(2f, 2.5f * em);
					RenderingServer.CanvasItemAddPolyline(under, points, new[] { Ink with { A = path.Faint ? 0.35f : 0.8f } }, width + 2f, true);
					RenderingServer.CanvasItemAddPolyline(under, points, new[] { Colour(path.Shade, path.Faint ? 0.45f : 1f) }, width, true);
				}
			}
			else if (layer is CWikiMapItems<CWikiMapArrow> arrows)
			{
				foreach (CWikiMapArrow arrow in arrows.Items)
				{
					Arrow(under, Place(arrow.From), Place(arrow.To), arrow.Style, Colour(arrow.Shade, 1f), counter, em);
				}
			}
		}

		// The counters, a stack at each point, the first at the bottom; a stack's words its top one's, under its base; and a
		// bold counter standing for several units the figure of how many in its corner, over every counter.
		_em = em;
		var words = new List<(Vector2 At, string Text)>();
		var badges = new List<(Rect2 Counter, string Text)>();
		foreach (CWikiMapItems<CWikiMapMarker> markers in layers.OfType<CWikiMapItems<CWikiMapMarker>>())
		{
			foreach (var stack in markers.Items.GroupBy(m => (Place: PlaceMarker(m), m.Shade)))
			{
				List<CWikiMapMarker> all = stack.ToList();
				List<CWikiMapMarker> drawn = all.Skip(Math.Max(0, all.Count - CWikiMapShapes.MostFanned)).ToList();
				Vector2 place = stack.Key.Place;
				System.Numerics.Vector2[] middles = CWikiMapShapes.Fan(new System.Numerics.Vector2(place.X, place.Y), drawn.Count, counter);
				Rect2 bottom = default;
				for (int i = 0; i < drawn.Count; i++)
				{
					Rect2 rect = Counter(drawn[i], new Vector2(middles[i].X, middles[i].Y), counter);
					if (i == 0)
					{
						bottom = rect;
					}
					if (Bold && drawn[i].Count > 1)
					{
						badges.Add((rect, CWikiVideoCounters.Badge(drawn[i].Count)));
					}
					if (drawn[i].Link is { } link)
					{
						// A little more than it covers, so that a dot is easy to hit; a later one over an earlier.
						_links.Insert(0, (rect.Grow(Math.Max(3f, 0.15f * counter)), link));
					}
				}
				if (all[^1].Label.Length > 0)
				{
					// As the game draws a name held as its bytes: "Ustaška", not a missing glyph.
					words.Add((new Vector2(place.X, bottom.End.Y), Interface.Text.CWindows1252.ToDisplay(all[^1].Label)));
				}
			}
		}

		// Over all: the stacks' figures and words, then the labels.
		Rid over = Next();
		foreach ((Rect2 rect, string text) in badges)
		{
			Badge(over, rect, text, counter);
		}
		float small = Math.Max(10f, 0.62f * counter);
		foreach ((Vector2 at, string text) in words)
		{
			Vector2 wide = _font.GetStringSize(text, HorizontalAlignment.Left, -1, (int)small);
			var box = new Rect2(at.X - wide.X / 2 - 3, at.Y + 1, wide.X + 6, small * 1.15f);
			RenderingServer.CanvasItemAddRect(over, box, new Color(0.05f, 0.05f, 0.06f, 0.78f));
			_font.DrawString(over, new Vector2(box.Position.X + 3, box.Position.Y + small * 0.92f), text, HorizontalAlignment.Left, -1,
				(int)small, Colors.White);
		}
		foreach (CWikiMapItems<CWikiMapLabel> labels in layers.OfType<CWikiMapItems<CWikiMapLabel>>())
		{
			foreach (CWikiMapLabel label in labels.Items.Where(l => l.Text.Length > 0))
			{
				Label(over, Place(label.At), label, perMap, em);
			}
		}
	}

	/// <summary>A canvas item under this node, drawn after the ones before it: taken from those made, or made.</summary>
	private Rid Next()
	{
		if (_used == _items.Count)
		{
			Rid made = RenderingServer.CanvasItemCreate();
			RenderingServer.CanvasItemSetParent(made, GetCanvasItem());
			RenderingServer.CanvasItemSetDefaultTextureFilter(made, RenderingServer.CanvasItemTextureFilter.LinearWithMipmaps);
			_items.Add(made);
		}
		Rid item = _items[_used];
		RenderingServer.CanvasItemSetDrawIndex(item, _used);
		_used++;
		return item;
	}

	private static Color Colour(CWikiMapShade shade, float alpha)
	{
		(byte r, byte g, byte b) = CWikiMapPainter.Colour(shade);
		return new Color(r / 255f, g / 255f, b / 255f, alpha);
	}

	/// <summary>
	/// An arrow from a place to another, a shaft widening to a head, in its shade, a shadow under it and edged dark: an
	/// attack from the edge of the stack it leaves to the edge of the one it strikes; an advance broader; a retreat narrow,
	/// its shaft broken.
	/// </summary>
	private static void Arrow(Rid item, Vector2 from, Vector2 to, EWikiMapArrowStyle style, Color colour, float counter, float em)
	{
		List<Vector2[]> shapes = CWikiMapShapes.Arrow(new System.Numerics.Vector2(from.X, from.Y), new System.Numerics.Vector2(to.X, to.Y), style, counter)
			.Select(shape => shape.Select(p => new Vector2(p.X, p.Y)).ToArray()).ToList();
		var shadow = new Color(0f, 0f, 0f, 0.35f);
		var shift = new Vector2(1.2f, 1.6f) * Math.Max(1f, em);
		foreach (Vector2[] shape in shapes)
		{
			RenderingServer.CanvasItemAddPolygon(item, shape.Select(p => p + shift).ToArray(), new[] { shadow });
		}
		foreach (Vector2[] shape in shapes)
		{
			RenderingServer.CanvasItemAddPolygon(item, shape, new[] { colour });
			Vector2[] closed = shape.Append(shape[0]).ToArray();
			RenderingServer.CanvasItemAddPolyline(item, closed, new[] { Ink }, Math.Max(1.2f, 1.1f * em), true);
		}
	}

	/// <summary>
	/// A counter with its middle at a place, so high: the game's own through <c>counter.fx</c> - the plate in its shade, the
	/// unit type's picture and its size mark - or, with no counter to draw it as, a plate in its shade with the type's
	/// sprite on it; a plain mark a dot. Answers the rectangle it covers.
	/// </summary>
	private Rect2 Counter(CWikiMapMarker marker, Vector2 middle, float height)
	{
		Rid item = Next();
		(byte r, byte g, byte b) = CWikiMapPainter.Colour(marker.Shade);
		var colour = new Color(r / 255f, g / 255f, b / 255f);
		if (Bold)
		{
			colour = colour.Lerp(Colors.White, BoldLighter);
		}
		if (marker.Type.Length > 0 && Counters() is { } counters)
		{
			float width = height * counters.Kind.Aspect;
			var rect = new Rect2(middle - new Vector2(width, height) / 2, new Vector2(width, height));
			if (Bold)
			{
				// A soft shadow down and right under the whole stack, its plates behind - each shifted further down and right
				// and darker - and a dark edge about each, so that it reads over the terrain at a video's size.
				int plates = CWikiVideoCounters.Plates(marker.Count);
				float shift = Math.Max(CWikiVideoCounters.LeastPlateShift * _em, CWikiVideoCounters.PlateShare * height);
				var stack = new Rect2(rect.Position, rect.Size + Vector2.One * shift * plates);
				var shadow = new Rect2(stack.Position + new Vector2(0.07f, 0.1f) * height, stack.Size);
				RenderingServer.CanvasItemAddRect(item, shadow.Grow(0.06f * height), new Color(0f, 0f, 0f, 0.22f));
				RenderingServer.CanvasItemAddRect(item, shadow, new Color(0f, 0f, 0f, 0.3f));
				float edge = Math.Max(1.5f, 0.07f * height), plateEdge = Math.Max(1f, 0.05f * height);
				for (int k = plates; k >= 1; k--)
				{
					var behind = new Rect2(rect.Position + Vector2.One * shift * k, rect.Size);
					RenderingServer.CanvasItemAddRect(item, behind.Grow(plateEdge), Ink with { A = 0.95f });
					RenderingServer.CanvasItemAddRect(item, behind, colour.Darkened(PlateDarker * k));
				}
				RenderingServer.CanvasItemAddRect(item, rect.Grow(edge), Ink with { A = 0.9f });
			}
			else
			{
				// A thin dark edge under it, as a stack's counters part on the map by their own edges.
				RenderingServer.CanvasItemAddRect(item, rect.Grow(1f), Ink with { A = 0.55f });
			}
			Rid plate = Next();
			ShaderMaterial material = counters.Kind.Material(counters.Gui, new CColor(colour.R, colour.G, colour.B, 1f), marker.Type, marker.Size);
			RenderingServer.CanvasItemSetMaterial(plate, material.GetRid());
			counters.Kind.Plate.DrawRect(plate, rect, false);
			return rect;
		}
		if (marker.Type.Length > 0 && Picture(CCounterText.ListSprite + marker.Type) is { } sprite)
		{
			float width = height * sprite.GetWidth() / Math.Max(1, sprite.GetHeight());
			var rect = new Rect2(middle - new Vector2(width, height) / 2, new Vector2(width, height));
			// A bold stack's plates behind, as the game's counter's are (above).
			int plates = Bold ? CWikiVideoCounters.Plates(marker.Count) : 0;
			float shift = Math.Max(CWikiVideoCounters.LeastPlateShift * _em, CWikiVideoCounters.PlateShare * height);
			for (int k = plates; k >= 1; k--)
			{
				var plate = new Rect2(rect.Position + Vector2.One * shift * k, rect.Size);
				RenderingServer.CanvasItemAddRect(item, plate.Grow(1f), Ink);
				RenderingServer.CanvasItemAddRect(item, plate, colour.Darkened(PlateDarker * k));
			}
			RenderingServer.CanvasItemAddRect(item, rect.Grow(1f), Ink);
			RenderingServer.CanvasItemAddRect(item, rect, colour);
			sprite.DrawRect(item, rect, false);
			return rect;
		}
		float radius = height * 0.25f;
		RenderingServer.CanvasItemAddCircle(item, middle, radius + 1.2f, Ink);
		RenderingServer.CanvasItemAddCircle(item, middle, radius, colour);
		return new Rect2(middle - Vector2.One * radius, Vector2.One * radius * 2);
	}

	/// <summary>
	/// A stack's figure - how many units its counter stands for - in a dark pill edged light on the counter's top right
	/// corner, white bold figures, so that it reads over any counter, plate and shading.
	/// </summary>
	private void Badge(Rid item, Rect2 counter, string text, float height)
	{
		if (_font is null || text.Length == 0)
		{
			return;
		}
		int size = (int)Math.Round(Math.Max(CWikiVideoCounters.LeastBadgeText * _em, CWikiVideoCounters.BadgeShare * height));
		float wide = _font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
		float tall = size * 1.02f, across = Math.Max(tall, wide + size * 0.5f);
		// Its middle a little in from the counter's corner: over the plate's corner, clear of the size mark at the top.
		var centre = new Vector2(counter.End.X - 0.1f * across, counter.Position.Y + 0.05f * tall);
		var box = new Rect2(centre - new Vector2(across, tall) / 2, new Vector2(across, tall));
		// Opaque, so that the pill's pieces do not show where they overlap.
		Pill(item, box.Grow(Math.Max(1f, 0.08f * tall)), new Color(0.92f, 0.92f, 0.88f));
		Pill(item, box, new Color(0.08f, 0.08f, 0.09f));
		float baseline = box.Position.Y + (tall + size * CapitalShare) / 2;
		_font.DrawString(item, new Vector2(box.Position.X + (across - wide) / 2, baseline), text, HorizontalAlignment.Left, -1, size, Colors.White);
	}

	/// <summary>A rectangle with round ends, in one colour.</summary>
	private static void Pill(Rid item, Rect2 box, Color colour)
	{
		float r = box.Size.Y / 2;
		RenderingServer.CanvasItemAddRect(item, new Rect2(box.Position.X + r, box.Position.Y, Math.Max(0, box.Size.X - 2 * r), box.Size.Y), colour);
		RenderingServer.CanvasItemAddCircle(item, new Vector2(box.Position.X + r, box.Position.Y + r), r, colour);
		RenderingServer.CanvasItemAddCircle(item, new Vector2(box.End.X - r, box.Position.Y + r), r, colour);
	}

	/// <summary>
	/// Words centred on their place, a capital <see cref="CWikiMapLabel.Height"/> map pixels high - a line of the window's
	/// text's size at 0 - turned by their angle, white edged broad in dark so that they read on any land.
	/// </summary>
	private void Label(Rid item, Vector2 centre, CWikiMapLabel label, float perMap, float em)
	{
		if (_font is null)
		{
			return;
		}
		int size = (int)Math.Round(label.Height > 0 ? label.Height * perMap / CapitalShare : 15f * em);
		if (size < 6)
		{
			return;
		}
		// A name held as its bytes drawn as the game draws it.
		string text = Interface.Text.CWindows1252.ToDisplay(label.Text);
		Vector2 wide = _font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
		// The line's baseline a capital's half under the middle, so that the capitals stand centred on the place.
		var start = new Vector2(-wide.X / 2, size * CapitalShare / 2);
		RenderingServer.CanvasItemAddSetTransform(item, new Transform2D(-Mathf.DegToRad(label.Angle), centre));
		int edge = Math.Max(2, (int)Math.Round(size * 0.16f));
		_font.DrawStringOutline(item, start + new Vector2(1, 2), text, HorizontalAlignment.Left, -1, size, edge + 2, new Color(0, 0, 0, 0.35f));
		_font.DrawStringOutline(item, start, text, HorizontalAlignment.Left, -1, size, edge, Ink);
		_font.DrawString(item, start, text, HorizontalAlignment.Left, -1, size, Colors.White);
		RenderingServer.CanvasItemAddSetTransform(item, Transform2D.Identity);
	}
}
