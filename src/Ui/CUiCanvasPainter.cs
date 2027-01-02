using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Sim;

namespace OpenHOI3.Ui;

/// <summary>
/// Draws a surface's display list with Godot's canvas items (<c>docs/mechanics/uilanguage.md</c>, section 19.1): the
/// list's plan (<see cref="CUiCanvasPlan"/>) made into canvas items of the renderer's own under the surface's - **items,
/// not nodes** - each a run of plain commands, a material's layer, a shadow, a mask or a run of another way of blending,
/// and a group item for each clip, transform and group. Painted again, the plan is compared with the last: where its
/// shape is the same only the items whose commands changed are cleared and drawn again, and a group whose transform or
/// clip moved is set again; otherwise everything is made again. Nothing here reads the game, and nothing is done in a
/// frame the list did not change.
/// <para>**Text** is drawn in the typeface its token names at the size laid out, broken into the lines layout counted by
/// the same breaking the measure used, aligned in its box, cut with an ellipsis where layout cut it, its colour escapes
/// kept in the original's colours, taken out, or each letter given the theme's <c>colour.code_X</c>. **A polygon**'s
/// edges that are not straight across or down - a cut corner - are smoothed by a line of a screen pixel along them.</para>
/// </summary>
public sealed class CUiCanvasPainter
{
	private const char Ellipsis = '…';

	private readonly CUiClient _client;
	private readonly Rid _parent;
	private readonly Dictionary<CUiCanvasItem, Rid> _rids = new(ReferenceEqualityComparer.Instance);
	private CUiCanvasItem? _plan;

	/// <summary>The planes of the <c>lean</c> groups, by the items that show them.</summary>
	private readonly Dictionary<Rid, CUiLeanPane> _panes = new();

	/// <summary>The <c>sway</c> groups' nodes, by their items: moved by themselves as the camera is felt (<see cref="Sway"/>).</summary>
	private readonly Dictionary<Rid, int> _swaying = new();

	/// <summary>The plane a <c>lean</c> group's node stands on.</summary>
	public Func<int, CUiLeanPane?> PaneOf { get; set; } = _ => null;

	/// <summary>What a panel that <c>widens</c> is drawn on: a control of the surface's over the elements of what the panel covers (section 10.4).</summary>
	public Func<int, Control?> PlateOf { get; set; } = _ => null;

	/// <summary>How far a <c>sway</c> group's node is moved now.</summary>
	public Func<int, Vector2> SwayOf { get; set; } = _ => Vector2.Zero;

	/// <summary>Every <c>sway</c> group where the camera has it now: one call to the renderer each.</summary>
	public void Sway()
	{
		foreach ((Rid rid, int node) in _swaying)
		{
			RenderingServer.CanvasItemSetTransform(rid, new Transform2D(0f, SwayOf(node)));
		}
		foreach (Rid rid in _withScene)
		{
			RenderingServer.CanvasItemSetTransform(rid, ScenePose());
		}
	}

	/// <summary>The <c>with_scene</c> groups' items, moved as the front end's scene creeps (<see cref="Sway"/>), and how that stands now.</summary>
	private readonly HashSet<Rid> _withScene = new();

	public Func<Transform2D> ScenePose { get; set; } = () => Transform2D.Identity;

	/// <summary>The effects of the atmosphere, by their items: each drawn again every frame (<see cref="Swell"/>).</summary>
	private readonly Dictionary<Rid, Effects.CUiLightsPlayer> _effects = new();

	/// <summary>What shows an <c>effect</c> part, kept by its node; null for a kind that is not built.</summary>
	public Func<CUiDrawEffect, Effects.CUiLightsPlayer?> EffectOf { get; set; } = _ => null;

	/// <summary>The groups that swell and ebb, by their items: their alpha alone is set as they do (<see cref="Swell"/>).</summary>
	private readonly Dictionary<Rid, Interface.Ui.Motion.CUiPulse> _pulses = new();

	/// <summary>How many lights that swell and effects there are: nought, and nothing is asked of a surface at rest.</summary>
	public int Alive => _pulses.Count + _effects.Count;

	/// <summary>Every pulse where it has got to, one call to the renderer each, and every effect drawn on: nothing else drawn again and nothing made.</summary>
	public void Swell(double now)
	{
		foreach ((Rid rid, Interface.Ui.Motion.CUiPulse pulse) in _pulses)
		{
			RenderingServer.CanvasItemSetModulate(rid, new Color(1f, 1f, 1f, (float)pulse.At(now)));
		}
		foreach (Effects.CUiLightsPlayer effect in _effects.Values)
		{
			effect.Play(now);
		}
	}

	/// <summary>
	/// The groups of a marker's parts that stand elsewhere in its far view, each with the items of a plate that is narrowed
	/// (<see cref="CUiFarView"/>).
	/// </summary>
	private readonly Dictionary<Rid, List<Rid>> _far = new();
	private readonly HashSet<Rid> _squeezed = new();
	private readonly List<(Rid Group, CUiFarView View, Rid[] Narrowed)> _farPoses = new();
	private double _open = 1;

	private static readonly StringName SqueezeParameter = "ui_squeeze";
	private static readonly StringName BoxParameter = "ui_box";
	private static readonly StringName CutsParameter = "ui_cuts";
	private static readonly StringName OwnCutsParameter = "ui_own_cuts";
	private static readonly StringName OwnParameter = "ui_own";
	private static readonly StringName ColourParameter = "ui_colour";
	private static readonly StringName BlurParameter = "ui_blur";
	private static readonly StringName Tint2Parameter = "ui_tint2";
	private static readonly StringName TintParameter = "ui_tint";

	/// <summary>How open a marker of two views is, one the near view: set, each of its parts is put where it stands so - calls to the renderer alone, nothing drawn again and nothing made.</summary>
	public double Open
	{
		get => _open;
		set
		{
			if (_open == value)
			{
				return;
			}
			_open = value;
			foreach ((Rid group, CUiFarView view, Rid[] narrowed) in _farPoses)
			{
				PoseFar(group, view, narrowed);
			}
		}
	}

	private void PoseFar(Rid group, CUiFarView view, Rid[] narrowed)
	{
		CUiFarPose pose = view.At(_open);
		bool shown = pose.Alpha > 0;
		RenderingServer.CanvasItemSetVisible(group, shown);
		if (!shown)
		{
			return;
		}
		float scale = (float)pose.Scale;
		var middle = new Vector2((float)view.Middle.X, (float)view.Middle.Y);
		RenderingServer.CanvasItemSetTransform(group, new Transform2D(0f, new Vector2(scale, scale), 0f,
			middle * (1f - scale) + new Vector2((float)pose.Dx, (float)pose.Dy)));
		RenderingServer.CanvasItemSetModulate(group, new Color(1f, 1f, 1f, (float)pose.Alpha));
		var squeeze = new Vector4(middle.X, middle.Y, (float)pose.NarrowX, (float)pose.NarrowY);
		foreach (Rid item in narrowed)
		{
			RenderingServer.CanvasItemSetInstanceShaderParameter(item, SqueezeParameter, squeeze);
		}
	}

	/// <summary>The far groups' poses gathered again: a plan made, or a group's far view another.</summary>
	private void GatherFar(CUiCanvasItem item)
	{
		if (item.Effect?.Far is { } view)
		{
			Rid group = _rids[item];
			Rid[] narrowed = view.Narrows && _far.TryGetValue(group, out List<Rid>? items) ? items.ToArray() : Array.Empty<Rid>();
			_farPoses.Add((group, view, narrowed));
			PoseFar(group, view, narrowed);
		}
		foreach (CUiCanvasItem child in item.Children)
		{
			GatherFar(child);
		}
	}

	public CUiCanvasPainter(CUiClient client, Rid parent)
	{
		_client = client;
		_parent = parent;
	}

	/// <summary>A node's state, nought to one as eased, for a material's shader (15.4).</summary>
	public Func<int, string, double> State { get; set; } = (_, _) => 0;

	/// <summary>A node's value's change, one falling to nought, negative for a fall (15.4).</summary>
	public Func<int, double> Changed { get; set; } = _ => 0;

	/// <summary>The picture a screen gave a node's element, for a layer that draws it (<see cref="CUiOwnPicture"/>).</summary>
	public Func<int, Texture2D?> OwnPicture { get; set; } = _ => null;

	/// <summary>The flag of the country a named element shows, for a picture that draws it (<c>flag_of</c>).</summary>
	public Func<(string Element, string Window), Texture2D?> FlagOf { get; set; } = _ => null;

	/// <summary>Whether a node's words are drawn enlarged, in a view: from distance fields, which stay sharp (section 8.1).</summary>
	public Func<int, bool> Enlarged { get; set; } = _ => false;

	/// <summary>How many units one pixel of the screen is.</summary>
	public double Pixel { get; set; } = 1;

	/// <summary>How many canvas items the surface is drawn by now.</summary>
	public int Items => _rids.Count;

	/// <summary>How many of them draw through a material.</summary>
	public int MaterialItems => _rids.Keys.Count(item => item.Kind == EUiCanvasItem.Material);

	/// <summary>How many items were cleared and drawn again by the last paint: what a change cost.</summary>
	public int LastDrawn { get; private set; }

	/// <summary>Where each command of the plan is drawn, kept from the first time a node of it alone was painted again; null until then.</summary>
	private Dictionary<CUiDrawCommand, CUiCanvasItem>? _where;

	/// <summary>
	/// A display list drawn: whole, where it was built again or nothing is drawn yet; else only the items that hold what the nodes that changed draw
	/// (<see cref="CUiCanvasPlan.Patch"/>), nothing else of the window looked at - a stock's figure rolls over in most frames of a game at its top speed.
	/// </summary>
	public void Paint(CUiDrawList list)
	{
		if (_plan is not null && !list.Whole && _where is not null && CUiCanvasPlan.Patch(list, _where) is { } patched)
		{
			foreach (CUiCanvasItem item in patched)
			{
				Apply(item, _rids[item]);
			}
			LastDrawn = patched.Count;
			if (_far.Count > 0 && patched.Any(item => item.Effect?.Far is not null))
			{
				_farPoses.Clear();
				GatherFar(_plan);
			}
			return;
		}
		Dictionary<CUiDrawCommand, CUiCanvasItem>? where = list.Whole ? null : new(ReferenceEqualityComparer.Instance);
		Paint(CUiCanvasPlan.Build(list.Commands, where));
		_where = where;
	}

	public void Paint(CUiCanvasItem plan)
	{
		_where = null;
		if (_plan is not null && CUiCanvasPlan.Changed(_plan, plan) is { } changed)
		{
			var moved = new Dictionary<CUiCanvasItem, Rid>(ReferenceEqualityComparer.Instance);
			Transfer(_plan, plan, moved);
			_rids.Clear();
			foreach ((CUiCanvasItem item, Rid rid) in moved)
			{
				_rids[item] = rid;
			}
			foreach ((CUiCanvasItem _, CUiCanvasItem fresh) in changed)
			{
				Apply(fresh, _rids[fresh]);
			}
			LastDrawn = changed.Count;
			if (_far.Count > 0 && changed.Any(pair => pair.New.Effect?.Far is not null))
			{
				_farPoses.Clear();
				GatherFar(plan);
			}
		}
		else
		{
			Free();
			Make(plan, _parent, 0, null);
			if (_far.Count > 0)
			{
				GatherFar(plan);
			}
			LastDrawn = _rids.Count;
		}
		_plan = plan;
	}

	/// <summary>Every item let go: the surface leaving the tree, or made again.</summary>
	public void Free()
	{
		foreach ((Rid rid, CUiLeanPane pane) in _panes)
		{
			if (GodotObject.IsInstanceValid(pane))
			{
				pane.HiddenBy(rid);
			}
		}
		_panes.Clear();
		_swaying.Clear();
		_withScene.Clear();
		_effects.Clear();
		_far.Clear();
		_squeezed.Clear();
		_farPoses.Clear();
		foreach (Rid rid in _rids.Values)
		{
			RenderingServer.FreeRid(rid);
		}
		_pulses.Clear();
		_rids.Clear();
		_plan = null;
		_where = null;
	}

	private void Transfer(CUiCanvasItem old, CUiCanvasItem fresh, Dictionary<CUiCanvasItem, Rid> into)
	{
		into[fresh] = _rids[old];
		for (int i = 0; i < old.Children.Count; i++)
		{
			Transfer(old.Children[i], fresh.Children[i], into);
		}
	}

	/// <param name="narrowed">The items of the plate it is of that is narrowed in its marker's far view, or null.</param>
	private void Make(CUiCanvasItem item, Rid parent, int index, List<Rid>? narrowed)
	{
		Rid rid = RenderingServer.CanvasItemCreate();
		RenderingServer.CanvasItemSetParent(rid, parent);
		RenderingServer.CanvasItemSetDrawIndex(rid, index);
		_rids[item] = rid;
		if (item.Effect?.Far is { } far)
		{
			narrowed = far.Narrows ? new List<Rid>() : null;
			_far[rid] = narrowed ?? new List<Rid>();
		}
		else if (narrowed is not null && item.Kind is EUiCanvasItem.Plain or EUiCanvasItem.Shadow)
		{
			narrowed.Add(rid);
			_squeezed.Add(rid);
		}
		Rid holds = rid;
		if (item.Effect is { Lean: not null } leant && PaneOf(leant.Node) is { } pane)
		{
			// The group's own drawn flat on its plane; this item shows that through the mapping.
			_panes[rid] = pane;
			holds = pane.Face.GetCanvasItem();
			pane.ShownBy(rid);
		}
		else if (item.Effect is { Effect: "wide" } wide && PlateOf(wide.Node) is { } plate)
		{
			holds = plate.GetCanvasItem();
		}
		Apply(item, rid);
		for (int i = 0; i < item.Children.Count; i++)
		{
			Make(item.Children[i], holds, i, narrowed);
		}
	}

	private void Apply(CUiCanvasItem item, Rid rid)
	{
		if (item.Effect?.Far is not null)
		{
			return;                                         // where it stands is its marker's view's (GatherFar)
		}
		if (item.Kind == EUiCanvasItem.Group)
		{
			RenderingServer.CanvasItemSetClip(rid, item.Clip.HasValue);
			RenderingServer.CanvasItemSetCustomRect(rid, item.Clip.HasValue, item.Clip is { } clip ? Rect(clip) : new Rect2());
			if (item.ClipShape is not null)
			{
				_client.NotBuilt("clip = shape", "a container clipped at its shape is cut at its bounding rectangle");
			}
			RenderingServer.CanvasItemSetTransform(rid, item.Transform is { } transform ? Transform(transform) : Transform2D.Identity);
			if (item.Effect?.Pulse is { } pulse)
			{
				if (pulse.Moves())
				{
					_pulses[rid] = pulse;
				}
				else
				{
					_pulses.Remove(rid);                    // it stands lit: nothing to do each frame
				}
				RenderingServer.CanvasItemSetModulate(rid, new Color(1f, 1f, 1f, (float)pulse.At(CUiAnimator.Now)));
				return;
			}
			_pulses.Remove(rid);
			RenderingServer.CanvasItemSetModulate(rid, new Color(1f, 1f, 1f, (float)(item.Effect?.Opacity ?? 1)));
			if (item.Effect is { Effect: "sway" } sways)
			{
				_swaying[rid] = sways.Node;
				RenderingServer.CanvasItemSetTransform(rid, new Transform2D(0f, SwayOf(sways.Node)));
			}
			else if (item.Effect is { Effect: "with_scene" })
			{
				_withScene.Add(rid);
				RenderingServer.CanvasItemSetTransform(rid, ScenePose());
			}
			else if (item.Effect is { Lean: null, Effect: var effect } && effect.Length > 0 && effect is not ("view" or "wide"))
			{
				_client.NotBuilt("group " + effect, $"a group's {effect} is not drawn: its children are drawn as they are, at its opacity");
			}
			return;
		}
		RenderingServer.CanvasItemClear(rid);
		RenderingServer.CanvasItemSetMaterial(rid, item.Kind switch
		{
			EUiCanvasItem.Shadow => CUiEngineShaders.Shadow.GetRid(),
			EUiCanvasItem.Mask => CUiEngineShaders.Mask.GetRid(),
			EUiCanvasItem.Blend => Blend(item.Blend),
			EUiCanvasItem.Plain when _squeezed.Contains(rid) => CUiEngineShaders.Squeeze.GetRid(),
			_ => new Rid(),
		});
		foreach (CUiDrawCommand command in item.Commands)
		{
			Draw(rid, command);
		}
	}

	private Rid Blend(string blend)
	{
		if (CUiEngineShaders.Blend(blend) is { } material)
		{
			return material.GetRid();
		}
		_client.NotBuilt("blend " + blend, $"a layer's blend = {blend} is not built: it is laid on by mixing");
		return new Rid();
	}

	private void Draw(Rid rid, CUiDrawCommand command)
	{
		switch (command)
		{
			case CUiDrawPolygon polygon:
				Polygon(rid, polygon.Points, polygon.Colour, polygon.GradientFrom, polygon.GradientTo);
				break;
			case CUiDrawLine line:
				Line(rid, line);
				break;
			case CUiDrawText text:
				Text(rid, text);
				break;
			case CUiDrawPicture picture:
				Picture(rid, picture);
				break;
			case CUiDrawShadow shadow:
				Shadow(rid, shadow);
				break;
			case CUiDrawEffect effect:
				if (EffectOf(effect) is { } player)
				{
					_effects[rid] = player;
					player.Set(rid, effect, _client.Look, effect.Keys.Text("behind") is { Length: > 0 } before ? _client.Pictures.Find(_client.Look.Picture(before)).Texture : null);
				}
				else
				{
					_client.NotBuilt("effect " + effect.Kind, $"the effect {effect.Kind}: nothing is drawn for it");
				}
				break;
			case CUiDrawMaterial material:
				Material(rid, material);
				break;
		}
	}

	private void Material(Rid rid, CUiDrawMaterial material)
	{
		Texture2D? own = null;
		if (CUiOwnPicture.NodeOf(material.Sprite) is { } given && (own = OwnPicture(given)) is null)
		{
			return;                                         // its screen has given it none
		}
		if (!_client.Materials.Draw(rid, material, state => State(material.Node, state), Pixel, Changed(material.Node), own))
		{
			RenderingServer.CanvasItemSetMaterial(rid, new Rid());
			Polygon(rid, material.Shape.Outline(material.Rect), _client.Materials.Fallback(material.Material).TimesAlpha(material.Alpha),
				null, null);
		}
	}

	// ---- shapes ----------------------------------------------------------------------------------------------------

	private void Polygon(Rid rid, IReadOnlyList<System.Numerics.Vector2> outline, CUiRgba colour,
		(System.Numerics.Vector2 Point, CUiRgba Colour)? from, (System.Numerics.Vector2 Point, CUiRgba Colour)? to)
	{
		if (outline.Count < 3)
		{
			return;
		}
		var points = new Vector2[outline.Count];
		var colours = new Color[outline.Count];
		for (int i = 0; i < outline.Count; i++)
		{
			points[i] = new Vector2(outline[i].X, outline[i].Y);
			colours[i] = ToColor(from is { } a && to is { } b ? Along(points[i], a, b) : colour);
		}
		if (IsNothing(points))
		{
			return;
		}
		Fill(rid, points, colours, from is not null);
		if (EdgesTogether && points.Length >= RoundFrom)
		{
			Feather(rid, points, colours);
			return;
		}
		// A cut corner's edge smoothed: a line a pixel wide along each edge that is neither across nor down.
		for (int i = 0; i < points.Length; i++)
		{
			Vector2 p = points[i], q = points[(i + 1) % points.Length];
			if (Math.Abs(p.X - q.X) > 1e-3f && Math.Abs(p.Y - q.Y) > 1e-3f)
			{
				RenderingServer.CanvasItemAddLine(rid, p, q, colours[i], (float)Pixel, true);
			}
		}
	}

	/// <summary>An outline of no more points is filled a few corners at a time, where it is bent one way all round.</summary>
	private const int FewCorners = 12;

	/// <summary>
	/// An outline filled. **As the renderer's primitives, of three or four corners each, where it can be**: a polygon has a vertex and an
	/// index buffer of its own made for it on the card, five kilobytes of memory for a rectangle's four corners, and is drawn by
	/// itself, where primitives are figures in the item's list and drawn together (<c>docs/performance.md</c>, section 58). Not a shaded outline but a
	/// rectangle shaded straight across or down: between corners of other colours what is seen hangs on how it is cut into triangles.
	/// </summary>
	private static void Fill(Rid rid, Vector2[] points, Color[] colours, bool shaded)
	{
		if (points.Length > FewCorners || (shaded && !Banded(colours)) || !BendsOneWay(points))
		{
			RenderingServer.CanvasItemAddPolygon(rid, points, shaded ? colours : new[] { colours[0] });
			return;
		}
		for (int i = 1; i + 1 < points.Length; i += 2)
		{
			bool four = i + 2 < points.Length;
			Vector2[] corners = four ? new[] { points[0], points[i], points[i + 1], points[i + 2] } : new[] { points[0], points[i], points[i + 1] };
			Color[] shades = four ? new[] { colours[0], colours[i], colours[i + 1], colours[i + 2] } : new[] { colours[0], colours[i], colours[i + 1] };
			RenderingServer.CanvasItemAddPrimitive(rid, corners, shades, System.Array.Empty<Vector2>(), new Rid());
		}
	}

	/// <summary>Whether four corners' colours run one way alone, each the same as one beside it.</summary>
	private static bool Banded(Color[] colours) => colours.Length == 4
		&& ((colours[0] == colours[1] && colours[2] == colours[3]) || (colours[1] == colours[2] && colours[3] == colours[0]));

	/// <summary>Whether an outline turns the same way at every corner, so that triangles from its first fill it.</summary>
	private static bool BendsOneWay(Vector2[] points)
	{
		int way = 0;
		for (int i = 0; i < points.Length; i++)
		{
			Vector2 a = points[i], b = points[(i + 1) % points.Length], c = points[(i + 2) % points.Length];
			float bend = (b - a).Cross(c - b);
			if (Math.Abs(bend) < 1e-6f)
			{
				continue;
			}
			int here = bend > 0f ? 1 : -1;
			if (way != 0 && here != way)
			{
				return false;
			}
			way = here;
		}
		return way != 0;
	}

	/// <summary>
	/// Whether a round outline's edge is smoothed in one piece: for a marker, of which a map has dozens. Each edge's own smoothed line is three commands of the
	/// renderer's, and a ring has ninety-six edges: two dozen of them cost it a millisecond and a half a frame.
	/// </summary>
	public bool EdgesTogether { get; set; }

	/// <summary>An outline of so many points is round: a plate's cut corners are fewer, and stay as every window's are.</summary>
	private const int RoundFrom = 16;

	/// <summary>A strip a pixel wide outside an outline, fading to nothing: one command, whatever its points.</summary>
	private void Feather(Rid rid, Vector2[] points, Color[] colours)
	{
		float turning = 0f;
		for (int i = 0; i < points.Length; i++)
		{
			Vector2 p = points[i] - points[0], q = points[(i + 1) % points.Length] - points[0];
			turning += p.X * q.Y - q.X * p.Y;
		}
		float outwards = (float)Pixel * (turning > 0f ? 1f : -1f);
		var corners = new Vector2[points.Length * 4];
		var shades = new Color[points.Length * 4];
		var triangles = new int[points.Length * 6];
		for (int i = 0; i < points.Length; i++)
		{
			int next = (i + 1) % points.Length, at = i * 4, first = i * 6;
			Vector2 p = points[i], q = points[next], along = (q - p).Normalized();
			Vector2 off = new Vector2(along.Y, -along.X) * outwards;
			(corners[at], corners[at + 1], corners[at + 2], corners[at + 3]) = (p, q, q + off, p + off);
			(shades[at], shades[at + 1]) = (colours[i], colours[next]);
			(shades[at + 2], shades[at + 3]) = (colours[next] with { A = 0f }, colours[i] with { A = 0f });
			(triangles[first], triangles[first + 1], triangles[first + 2]) = (at, at + 1, at + 2);
			(triangles[first + 3], triangles[first + 4], triangles[first + 5]) = (at, at + 2, at + 3);
		}
		RenderingServer.CanvasItemAddTriangleArray(rid, triangles, corners, shades);
	}

	/// <summary>A gradient's colour at a point: its place along the line from start to end, the two mixed premultiplied.</summary>
	private static CUiRgba Along(Vector2 point, (System.Numerics.Vector2 Point, CUiRgba Colour) from, (System.Numerics.Vector2 Point, CUiRgba Colour) to)
	{
		var start = new Vector2(from.Point.X, from.Point.Y);
		Vector2 run = new Vector2(to.Point.X, to.Point.Y) - start;
		float length = run.LengthSquared();
		double share = length <= 0 ? 0 : Math.Clamp((point - start).Dot(run) / length, 0, 1);
		return CUiRgba.Mix(from.Colour, to.Colour, share);
	}

	/// <summary>
	/// Whether an outline holds nothing to see: thinner than a 256th of a unit, as a rule is in the first frame it is drawn out in. The renderer refuses to fill
	/// such a one, with an error in the log. Measured from its first point, or the figures of a place far down the screen drown it.
	/// </summary>
	private static bool IsNothing(Vector2[] points)
	{
		float area = 0, reach = 0;
		for (int i = 0; i < points.Length; i++)
		{
			Vector2 p = points[i] - points[0], q = points[(i + 1) % points.Length] - points[0];
			area += p.X * q.Y - q.X * p.Y;
			reach = Math.Max(reach, Math.Max(Math.Abs(p.X), Math.Abs(p.Y)));
		}
		return Math.Abs(area) / 2 <= reach / 256;
	}

	private void Line(Rid rid, CUiDrawLine line)
	{
		if (line.Points.Count < 2 || line.Width <= 0)
		{
			return;
		}
		var points = new List<Vector2>(line.Points.Count + 1);
		points.AddRange(line.Points.Select(point => new Vector2(point.X, point.Y)));
		if (line.Closed)
		{
			points.Add(points[0]);
		}
		bool slanted = false;
		for (int i = 0; i + 1 < points.Count; i++)
		{
			slanted |= Math.Abs(points[i].X - points[i + 1].X) > 1e-3f && Math.Abs(points[i].Y - points[i + 1].Y) > 1e-3f;
		}
		// A line across or down is never thinner than a pixel of the screen: on a canvas drawn a little smaller, one a unit wide
		// would lie between two pixels' middles here and there, and not be drawn at all.
		double width = slanted ? line.Width : Math.Max(line.Width, Pixel);
		if (slanted || !Straight(rid, points, (float)width, ToColor(line.Colour)))
		{
			RenderingServer.CanvasItemAddPolyline(rid, points.ToArray(), new[] { ToColor(line.Colour) }, (float)width, slanted);
		}
	}

	/// <summary>
	/// A line whose every part runs across or down drawn as primitives, a part each, their corners mitred as the renderer mitres a
	/// polyline's - which has buffers of its own on the card, as a polygon has (<see cref="Fill"/>). False where it turns back on
	/// itself or stands still.
	/// </summary>
	private static bool Straight(Rid rid, List<Vector2> points, float width, Color colour)
	{
		int parts = points.Count - 1;
		var way = new Vector2[parts];
		for (int i = 0; i < parts; i++)
		{
			Vector2 along = points[i + 1] - points[i];
			if (along.LengthSquared() < 1e-6f)
			{
				return false;
			}
			way[i] = along.Normalized();
		}
		bool closed = points[0].IsEqualApprox(points[^1]);
		var aside = new Vector2[points.Count];
		for (int i = 0; i < points.Count; i++)
		{
			Vector2 before = way[i > 0 ? i - 1 : closed ? parts - 1 : 0], after = way[i < parts ? i : closed ? 0 : parts - 1];
			float turn = before.Dot(after);
			if (turn < -0.01f)
			{
				return false;
			}
			Vector2 one = new(before.Y, -before.X), other = new(after.Y, -after.X);
			aside[i] = (turn > 0.99f ? one : one + other) * (width * 0.5f);
		}
		var shades = new[] { colour, colour, colour, colour };
		for (int i = 0; i < parts; i++)
		{
			RenderingServer.CanvasItemAddPrimitive(rid, new[] { points[i] + aside[i], points[i + 1] + aside[i + 1], points[i + 1] - aside[i + 1], points[i] - aside[i] },
				shades, System.Array.Empty<Vector2>(), new Rid());
		}
		return true;
	}

	private void Shadow(Rid rid, CUiDrawShadow shadow)
	{
		CUiRect own = shadow.Rect;
		CUiShape shape = shadow.Shape;
		double spread = shadow.Inner ? -shadow.Spread : shadow.Spread;
		CUiRect box = new CUiRect(own.X + shadow.Offset.X, own.Y + shadow.Offset.Y, own.W, own.H).Inflate(spread);
		double sigma = shadow.Blur / 2;
		int side = shadow.Glow switch { "top" => 1, "right" => 2, "bottom" => 3, "left" => 4, _ => 0 };
		Vector4 Cuts(double grow) => new(
			(float)Corner(shape.CutUpperLeft, shape.RoundUpperLeft, grow), (float)Corner(shape.CutUpperRight, shape.RoundUpperRight, grow),
			(float)Corner(shape.CutLowerRight, shape.RoundLowerRight, grow), (float)Corner(shape.CutLowerLeft, shape.RoundLowerLeft, grow));
		RenderingServer.CanvasItemSetInstanceShaderParameter(rid, BoxParameter, Vec(box));
		RenderingServer.CanvasItemSetInstanceShaderParameter(rid, CutsParameter, Cuts(spread));
		RenderingServer.CanvasItemSetInstanceShaderParameter(rid, OwnParameter, Vec(own));
		RenderingServer.CanvasItemSetInstanceShaderParameter(rid, OwnCutsParameter, Cuts(0));
		RenderingServer.CanvasItemSetInstanceShaderParameter(rid, ColourParameter, Figures(shadow.Colour));
		RenderingServer.CanvasItemSetInstanceShaderParameter(rid, BlurParameter, new Vector4((float)sigma, (float)Pixel, shadow.Inner ? 1f : 0f, side));
		double reach = Math.Abs(shadow.Offset.X) + Math.Abs(shadow.Offset.Y) + Math.Abs(spread) + 3 * sigma + 2 * Pixel;
		CUiRect drawn = shadow.Inner ? own : own.Inflate(reach);
		RenderingServer.CanvasItemAddRect(rid, Rect(drawn), Colors.White);
	}

	/// <summary>A corner for the shadow: a cut kept the same length, a round grown by the spread (CSS).</summary>
	private static double Corner(double cut, double round, double grow) =>
		cut > 0 ? cut : round > 0 ? -Math.Max(0, round + grow) : 0;

	// ---- pictures --------------------------------------------------------------------------------------------------

	private void Picture(Rid rid, CUiDrawPicture picture)
	{
		string name = picture.Sprite.Length > 0 ? picture.Sprite : picture.File;
		(Texture2D? texture, CSpriteType? sprite) = CUiOwnPicture.NodeOf(name) is { } node ? (OwnPicture(node), null)
			: CUiOwnPicture.FlagOf(name) is { } flagged ? (FlagOf(flagged), null) : _client.Pictures.Find(name);
		if (texture is null)
		{
			return;
		}
		if (picture.ClipTo is not null)
		{
			_client.NotBuilt("cover cut", "a picture covering a shape that is not a rectangle is cut at the rectangle");
		}
		Color modulate = ToColor(picture.Modulate);
		Rect2 dest = Rect(picture.Dest);
		if (picture.Mask)
		{
			RenderingServer.CanvasItemSetInstanceShaderParameter(rid, TintParameter, Figures(picture.Tint ?? CUiRgba.White));
			RenderingServer.CanvasItemSetInstanceShaderParameter(rid, Tint2Parameter, Figures(picture.Tint2 ?? CUiRgba.Clear));
		}
		switch (picture.Mode)
		{
			case "tile":
				RenderingServer.CanvasItemAddTextureRect(rid, dest, texture.GetRid(), true, modulate);
				return;
			case "nine":
				Vector2 border = sprite?.Border ?? Vector2.Zero;
				RenderingServer.CanvasItemAddNinePatch(rid, dest, new Rect2(Vector2.Zero, texture.GetSize()), texture.GetRid(), border, border,
					RenderingServer.NinePatchAxisMode.Tile, RenderingServer.NinePatchAxisMode.Tile, true, modulate);
				return;
		}
		int frames = Math.Max(1, picture.Frames > 0 ? picture.Frames : sprite?.FrameCount ?? 1);
		float frameWidth = texture.GetWidth() / (float)frames;
		int frame = Math.Clamp(picture.Frame, 1, frames) - 1;
		CUiRect share = picture.Source;
		var source = new Rect2(frame * frameWidth + (float)share.X * frameWidth, (float)share.Y * texture.GetHeight(),
			(float)share.W * frameWidth, (float)share.H * texture.GetHeight());
		if (texture is AtlasTexture part)
		{
			source.Position += part.Region.Position;        // a frame of a sprite its screen turned to: the renderer knows the whole texture alone
		}
		RenderingServer.CanvasItemAddTextureRectRegion(rid, dest, texture.GetRid(), source, modulate, false, true);
	}

	// ---- words -----------------------------------------------------------------------------------------------------

	private void Text(Rid rid, CUiDrawText command)
	{
		CUiTextStyle style = command.Style;
		double size = command.Size;
		Font font = _client.Faces.For(style.Font, enlarged: Enlarged(command.Node));
		int fontSize = CUiGodotMeasure.FontSize(size);
		CUiGodotMeasure measure = _client.Measure;
		string text = style.Upper ? CUiTextPictures.Upper(command.Text) : command.Text;
		if (style.Codes == "strip")
		{
			text = CColouredText.Strip(text);
		}
		CUiRect box = command.Box;
		double whole = box.W;
		if (style.Columns > 1)
		{
			box = box with { W = style.ColumnWidth(box.W) };        // each line in its column; the box is the first one's
		}
		List<string> lines = command.Lines > 1 ? measure.Lines(text, style, size, style.ColumnWidth(command.Room ?? whole)) : new List<string> { text.Replace('\n', ' ') };
		int most = Math.Max(1, command.Lines);
		bool cut = command.Cut || lines.Count > most;
		if (lines.Count > most)
		{
			lines.RemoveRange(most, lines.Count - most);
		}
		if (cut && style.Fit != EUiTextFit.Clip && style.Fit != EUiTextFit.Overflow)
		{
			lines[^1] = Shortened(lines[^1], style, size, box.W);
		}
		else if (cut && style.Fit == EUiTextFit.Clip)
		{
			lines[^1] = Clipped(lines[^1], style, size, box.W);
		}
		double lineHeight = measure.LineHeight(style, size);
		double ascent = measure.Ascent(style, size);
		int deep = style.Deep(lines.Count);
		double block = deep * lineHeight;
		double top = style.Valign switch
		{
			EUiTextValign.Top => box.Y,
			EUiTextValign.Bottom => box.Bottom - block,
			_ => box.Y + (box.H - block) / 2,
		};
		top += command.Offset.Y * lineHeight;
		double shift = command.Offset.X * box.W;
		bool scaled = Math.Abs(command.Scale - 1) > 1e-6;
		if (scaled)
		{
			var about = new Vector2((float)box.CentreX, (float)box.CentreY);
			RenderingServer.CanvasItemAddSetTransform(rid, Transform2D.Identity.Translated(-about)
				.Scaled(new Vector2((float)command.Scale, (float)command.Scale)).Translated(about));
		}
		double digit = style.Tabular ? CUiGodotMeasure.Digit(font, fontSize) : 0;
		for (int i = 0; i < lines.Count; i++)
		{
			(string line, string? which) = style.Parted(lines[i]);
			double column = shift + i / Math.Max(1, deep) * (box.W + style.ColumnGap);
			double x, baseline = top + i % Math.Max(1, deep) * lineHeight + ascent;
			if (which is not null)
			{
				double room = measure.Width(which, style, size);
				x = box.Right - room + column;
				Line(which);
				line = Shortened(line, style, size, Math.Max(0, box.W - room - size / 2));
			}
			double width = measure.Width(line, style, size);
			x = style.Align switch
			{
				EUiTextAlign.Centre when which is null => box.X + (box.W - width) / 2,
				EUiTextAlign.Right when which is null => box.Right - width,
				_ => box.X,
			} + column;
			Line(line);

			void Line(string written)
			{
				foreach (CTextRun run in CColouredText.Parse(written))
				{
					CUiRgba tone = RunColour(run.Colour, command.Colour, style);
					if (command.Over.Strength > 0)
					{
						tone = CUiRgba.Mix(tone, command.Over.Colour with { A = tone.A }, command.Over.Strength);
					}
					Color colour = ToColor(tone);
					double rule = style.Codes == "theme" ? CCodeLine.Under(_client.Look.On(style.Ground), run.Colour, run.Text) : 0;
					double from = x;
					if (!CUiTextPictures.Any(run.Text))
					{
						Words(run.Text, colour);
						Rule(rule, from, colour);
						continue;
					}
					foreach (CTextPiece piece in CTextIcons.Split(run.Text))
					{
						if (!CUiTextPictures.Is(piece))
						{
							Words(piece.Text, colour);
							continue;
						}
						(double wide, double high, double advance) = CUiTextPictures.Of(piece, style.PicturesAt(fontSize));
						if (_client.Context.TextIcons.Picture(piece) is { } picture)
						{
							var dest = new Rect2((float)x, (float)(baseline - fontSize * CUiTextPictures.Middle - high / 2), (float)wide, (float)high);
							RenderingServer.CanvasItemAddTextureRectRegion(rid, dest, picture.Texture.GetRid(), picture.Source, new Color(1f, 1f, 1f, colour.A), false, true);
						}
						x += advance + style.Spacing;
					}
				}
			}

			void Rule(double thick, double from, Color colour)
			{
				if (thick > 0)
				{
					RenderingServer.CanvasItemAddRect(rid, new Rect2((float)from, (float)(baseline + fontSize * 0.12), (float)(x - from), (float)thick), colour);
				}
			}

			void Words(string words, Color colour)
			{
				if (style.Tabular || style.Spacing != 0)
				{
					foreach (char c in words)
					{
						double advance = style.Tabular && char.IsAsciiDigit(c) ? digit : CUiGodotMeasure.Advance(font, c, fontSize);
						double inset = style.Tabular && char.IsAsciiDigit(c) ? (advance - CUiGodotMeasure.Advance(font, c, fontSize)) / 2 : 0;
						font.DrawChar(rid, new Vector2((float)(x + inset), (float)baseline), c, fontSize, colour);
						x += advance + style.Spacing;
					}
					return;
				}
				font.DrawString(rid, new Vector2((float)x, (float)baseline), words, HorizontalAlignment.Left, -1f, fontSize, colour);
				x += font.GetStringSize(words, HorizontalAlignment.Left, -1f, fontSize).X;
			}
		}
		if (scaled)
		{
			RenderingServer.CanvasItemAddSetTransform(rid, Transform2D.Identity);
		}
	}

	/// <summary>
	/// A run's colour, its alpha the words': the words' own before any escape and after <c>§!</c>; else by <c>codes</c> - the
	/// theme's <c>code_X</c>, a letter it gives none the words' own; or, kept, the original's for the letter.
	/// </summary>
	private CUiRgba RunColour(char letter, CUiRgba plain, CUiTextStyle style)
	{
		if (CTextColours.IsPlain(letter))
		{
			return plain;
		}
		CUiLook look = _client.Look.On(style.Ground);
		if (style.Codes == "theme")
		{
			return look.Code(letter) is { } given ? given with { A = given.A * plain.A } : plain;
		}
		if (CTextColours.TryGet(letter, null, _client.Colours, out CColor colour))
		{
			return new CUiRgba(colour.R / 255.0, colour.G / 255.0, colour.B / 255.0, plain.A);
		}
		return plain;
	}

	private string Shortened(string line, CUiTextStyle style, double size, double width)
	{
		CUiGodotMeasure measure = _client.Measure;
		if (measure.Width(line, style, size) <= width + 1e-6)
		{
			return line;
		}
		for (int keep = line.Length - 1; keep > 0; keep--)
		{
			string tried = line[..CUiTextPictures.Cut(line, keep)].TrimEnd() + Ellipsis;
			if (measure.Width(tried, style, size) <= width + 1e-6)
			{
				return tried;
			}
		}
		return Ellipsis.ToString();
	}

	private string Clipped(string line, CUiTextStyle style, double size, double width)
	{
		CUiGodotMeasure measure = _client.Measure;
		int keep = line.Length;
		while (keep > 0 && measure.Width(line[..keep], style, size) > width + 1e-6)
		{
			keep--;
		}
		return line[..CUiTextPictures.Cut(line, keep)];
	}

	// ---- conversions -----------------------------------------------------------------------------------------------

	private static Transform2D Transform(CUiDrawTransform transform)
	{
		var about = new Vector2((float)transform.About.X, (float)transform.About.Y);
		return Transform2D.Identity.Translated(-about)
			.Scaled(new Vector2((float)transform.Scale, (float)transform.Scale))
			.Rotated(Mathf.DegToRad((float)transform.Turn))
			.Translated(about + new Vector2((float)transform.Dx, (float)transform.Dy));
	}

	private static Rect2 Rect(CUiRect rect) => new((float)rect.X, (float)rect.Y, (float)rect.W, (float)rect.H);

	private static Vector4 Vec(CUiRect rect) => new((float)rect.X, (float)rect.Y, (float)rect.W, (float)rect.H);

	/// <summary>A colour as an instance's shader takes it: as four figures, since Godot turns a Color given to one into linear light.</summary>
	private static Vector4 Figures(CUiRgba colour) => new((float)colour.R, (float)colour.G, (float)colour.B, (float)colour.A);

	private static Color ToColor(CUiRgba colour) => new((float)colour.R, (float)colour.G, (float)colour.B, (float)colour.A);
}
