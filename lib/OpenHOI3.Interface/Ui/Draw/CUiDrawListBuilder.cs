using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;
using OpenHOI3.Interface.Ui.Groups;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// Paints a laid-out window into its display list (<c>docs/mechanics/uilanguage.md</c>, sections 9, 10.2, 14.1 and 19.1).
/// For each node, in the order drawn: a transform where it is lifted, scaled or turned; a group where it is one; its
/// style's layers in the order written - a <c>fill</c> its shape filled (or through its material), a <c>line</c>, a
/// <c>shadow</c>, a <c>glow</c>, a <c>bar</c>, a <c>picture</c> fitted as CSS's <c>object-fit</c>; then its content - words,
/// a picture part, a meter; a clip where it clips; its children; and what closes them. **Every alpha is multiplied in**
/// (section 7): a colour's own, its layer's <c>alpha</c>, the node's <c>opacity</c> and every ancestor's, the window's
/// fade - but inside a <c>group</c>, whose one opacity is the group's. A layer of <c>snap = none</c>, and a node its
/// motion is moving, are drawn where layout put them unrounded; otherwise on the rounded rectangle. An element drawn
/// <c>own</c> or <c>both</c> draws its own picture and words, and the list only its style's layers where it has them.
/// </summary>
public sealed class CUiDrawListBuilder
{
	private readonly CUiTree _tree;
	private readonly CUiBox _root;
	private readonly IReadOnlyDictionary<int, CUiComputedStyle> _styles;
	private readonly CUiLook _plain;

	/// <summary>The look the node being drawn has: on the ground it stands on (section 8.6).</summary>
	private CUiLook _look;
	private readonly Dictionary<int, CUiBox> _boxes = new();
	private readonly Dictionary<int, int> _parents = new();

	public CUiDrawListBuilder(CUiTree tree, CUiBox root, IReadOnlyDictionary<int, CUiComputedStyle> styles, CUiLook look)
	{
		_tree = tree;
		_root = root;
		_styles = styles;
		_look = _plain = look;
		foreach (CUiBox box in CUiDrawOrder.Walk(root, tree))
		{
			_boxes[box.Node] = box;
			foreach (CUiBox child in box.Children)
			{
				_parents[child.Node] = box.Node;
			}
		}
	}

	public IUiPictures? Pictures { get; init; }

	public IUiSources? Sources { get; init; }

	/// <summary>What a node's <c>when</c>s ask: a picture tinted, a meter coloured by one. The keys written alone where none is given.</summary>
	public IUiConditions? Conditions { get; init; }

	/// <summary>A pie chart's slices as its screen gave them, each a share of the whole in its colour; null for any other icon.</summary>
	public Func<CUiTreeNode, IReadOnlyList<(double Share, CUiRgba Colour)>?>? Slices { get; init; }

	/// <summary>The slice of a pie its screen chose, by its place among them; -1 for none.</summary>
	public Func<CUiTreeNode, int>? ChosenSlice { get; init; }

	/// <summary>A chart icon's lines as its screen gave them, each its heights as shares of the box; null for any other element.</summary>
	public Func<CUiTreeNode, IReadOnlyList<(IReadOnlyList<double> Heights, CUiRgba Colour)>?>? Lines { get; init; }

	/// <summary>What a node writes, as for layout: a label's words in the mod's language, what a screen wrote into a text.</summary>
	public Func<CUiTreeNode, string?>? Words { get; init; }

	/// <summary>For a roll's characters, each set where the text's own advances put it; the whole text where none is given.</summary>
	public IUiTextMeasure? Measure { get; init; }

	/// <summary>Whether it is a marker that declares two views, whose parts stand in groups that go from the one to the other (<see cref="CUiFarView"/>).</summary>
	public bool Views { get; init; }

	/// <summary>The window's fade as it comes and goes.</summary>
	public double Fade { get; set; } = 1;

	/// <summary>A node's face as its motion has it now; its computed face where null.</summary>
	public Func<int, CUiComputedStyle?>? Live { get; set; }

	/// <summary>Whether a node's motion moves its edges now: it is drawn unsnapped.</summary>
	public Func<int, bool>? Moving { get; set; }

	/// <summary>A node's value's change as it plays now.</summary>
	public Func<int, CUiChangeFrame?>? Changes { get; set; }

	/// <summary>How hot each of a meter's lit blocks still is, given how many are lit and over how long one cools; none where not given.</summary>
	public Func<int, int, double, Func<int, double>>? Heat { get; set; }

	/// <summary>How far a rule with <c>sweep = yes</c> is drawn out, nought to one.</summary>
	public Func<int, double>? Sweep { get; set; }

	/// <summary>How far a <c>scroll</c>'s content is moved up in it, in units; nought where not given.</summary>
	public Func<int, double>? Scrolled { get; set; }

	/// <summary>How a <c>view</c>'s content stands in it; as it was laid out where not given.</summary>
	public Func<int, CUiViewed>? Viewed { get; set; }

	/// <summary>What a node's own <c>animate</c> does to it now; null at rest.</summary>
	public Func<int, CUiAnimFrame?>? Motion { get; set; }

	/// <summary>The pulses of a node, each its own opacity's or a layer's; null or empty for none.</summary>
	public Func<int, IReadOnlyList<CUiPulse>?>? Pulses { get; set; }

	/// <summary>Whether a node laid out is not to be seen: an element its screen hides whose place is kept (<c>keeps_room</c>).</summary>
	public Func<CUiTreeNode, bool>? Unseen { get; init; }

	/// <summary>How large a panel that <c>widens</c> is drawn on its way (section 10.4), from the corner it is laid out at; null for one that is not on it.</summary>
	public Func<int, (double W, double H)?>? Growing { get; set; }

	/// <summary>The plate under such a panel while it is on its way; null at rest.</summary>
	public Func<int, CUiComputedStyle?>? Under { get; set; }

	/// <summary>How far past a panel at rest what stands in it may still be drawn: anywhere.</summary>
	private const double Uncut = 4000;

	public CUiDrawList Build()
	{
		var list = new CUiDrawList();
		Paint(list, _root, 1);
		list.Built();
		return list;
	}

	private void Paint(CUiDrawList list, CUiBox box, double inherited)
	{
		(List<CUiDrawCommand> before, List<CUiDrawCommand> after, double passed) = Own(box, inherited);
		list.Add(box.Node, before, closing: false);
		foreach (CUiBox child in CUiDrawOrder.Children(box, _tree))
		{
			Paint(list, child, passed);
		}
		list.Add(box.Node, after, closing: true);
	}

	/// <summary>A node's own commands again - a hover, a colour easing, a frame - patched into the list where they stand.</summary>
	public void Repaint(CUiDrawList list, int node)
	{
		if (!_boxes.TryGetValue(node, out CUiBox? box))
		{
			return;
		}
		(List<CUiDrawCommand> before, List<CUiDrawCommand> after, _) = Own(box, Inherited(node));
		list.Patch(node, before, after);
	}

	/// <summary>Every alpha an ancestor passes down to a node: their opacities, the window's fade, but past no group.</summary>
	private double Inherited(int node)
	{
		var chain = new List<int>();
		for (int at = node; _parents.TryGetValue(at, out int parent); at = parent)
		{
			chain.Add(parent);
		}
		double alpha = 1;
		for (int i = chain.Count - 1; i >= 0; i--)
		{
			alpha = Passed(_boxes[chain[i]], alpha);
		}
		return alpha;
	}

	/// <summary>The alpha a node passes to what stands in it, as <see cref="Own"/> has it, none of its commands made.</summary>
	private double Passed(CUiBox box, double inherited)
	{
		CUiTreeNode node = _tree.Nodes[box.Node];
		if (node.Kind.Name == "view" || (node.Kind.Name == "group" && node.Props.Text("effect").Length > 0))
		{
			return 1;                                       // its one opacity is the group's
		}
		return inherited * StyleOf(box.Node).Opacity * (box == _root ? Fade : 1) * (Motion?.Invoke(box.Node)?.Opacity ?? 1);
	}

	private CUiComputedStyle StyleOf(int node) => Live?.Invoke(node) ?? _styles.GetValueOrDefault(node) ?? CUiComputedStyle.None;

	private (List<CUiDrawCommand> Before, List<CUiDrawCommand> After, double Passed) Own(CUiBox box, double inherited)
	{
		var before = new List<CUiDrawCommand>();
		var after = new List<CUiDrawCommand>();
		int id = box.Node;
		CUiTreeNode node = _tree.Nodes[id];
		_look = _plain.On(node.Ground);
		if (Unseen?.Invoke(node) == true)
		{
			return (before, after, inherited);
		}
		CUiComputedStyle style = StyleOf(id);
		bool moving = Moving?.Invoke(id) == true && !style.MovingSnapped;
		CUiAnimFrame? play = Motion?.Invoke(id);
		CUiRect rect = moving ? box.Exact : box.Rect;
		bool widens = CUiWide.Widens(node);
		bool growing = false;
		if (widens && Growing?.Invoke(id) is { } size)
		{
			rect = rect with { W = size.W, H = size.H };
			growing = true;
		}
		double alpha = inherited * style.Opacity * (box == _root ? Fade : 1) * (play?.Opacity ?? 1);
		CUiChangeFrame? change = Changes?.Invoke(id);
		double turn = CUiBindingEval.Turn(node, node.EffectiveProps(Conditions), Sources, _look) + (play?.Turn ?? 0);
		double lift = style.Lift + (change is { ScaleOf: "node" } ? change.Lift : 0);
		double scale = style.Scale * (change is { ScaleOf: "node" } ? change.Scale : 1) * (play?.Scale ?? 1);
		(double dx, double dy) = ((play?.Dx ?? 0) + style.Shift.X, (play?.Dy ?? 0) + style.Shift.Y - lift);
		bool transformed = dx != 0 || dy != 0 || scale != 1 || turn != 0;
		CUiFarView? far = Views && _parents.TryGetValue(id, out int holder)
			? CUiFarView.Of(node, node.EffectiveProps(Conditions), style, rect, _boxes[holder].Rect, _look) : null;
		if (far is not null)
		{
			before.Add(new CUiDrawGroup(id, true, "far") { Far = far });
		}
		if (transformed)
		{
			before.Add(new CUiDrawTransform(id, true) { Dx = dx, Dy = dy, Scale = scale, Turn = turn, About = (rect.CentreX, rect.CentreY) });
		}
		double passed = alpha;
		IReadOnlyList<CUiPulse> pulses = Pulses?.Invoke(id) ?? Array.Empty<CUiPulse>();
		CUiPulse? whole = pulses.Count == 0 ? null : pulses.FirstOrDefault(pulse => pulse.Layer.Length == 0);
		if (whole is not null)
		{
			before.Add(new CUiDrawGroup(id, true, "pulse") { Pulse = whole });
		}
		// A view is faded as one too: what it holds is not made again as it comes and goes.
		string effect = node.Kind.Name == "group" ? node.Props.Text("effect") : node.Kind.Name == "view" ? "view" : "";
		if (effect.Length > 0)
		{
			before.Add(new CUiDrawGroup(id, true, effect) { Opacity = alpha, Lean = CUiLean.Of(node, box.Rect, _look) });
			passed = 1;
		}
		// A panel that can be made wide stands on a plate of the surface's own, which goes before the elements of the page under it.
		if (widens)
		{
			before.Add(new CUiDrawGroup(id, true, "wide"));
			if (Under?.Invoke(id) is { } plate)
			{
				foreach (CUiComputedLayer layer in plate.Layers)
				{
					Layer(before, id, layer, rect, plate.Shape, passed * layer.Alpha);
				}
			}
		}
		double sweep = node.Kind.Name == "rule" && node.Props.Get("sweep")?.IsTrue == true ? Sweep?.Invoke(id) ?? 1 : 1;
		if (node.Kind.Name == "rule")
		{
			sweep *= OwnSweep(id);
		}
		if (sweep < 1)
		{
			before.Add(new CUiDrawClip(id, true, rect with { W = rect.W * Math.Clamp(sweep, 0, 1) }));
		}
		// A scrollbar's style is its track's, drawn by the bar itself between its keys and as thick as it says (section 10.3).
		foreach (CUiComputedLayer layer in node.Kind.Name == "scrollbar" ? Array.Empty<CUiComputedLayer>() : style.Layers)
		{
			CUiRect at = layer.Snap == EUiSnap.None && !growing ? box.Exact : rect;
			CUiComputedLayer shown = change?.Flash is { } flash && change.FlashOf.Equals(layer.Name, StringComparison.OrdinalIgnoreCase)
				? layer with { Colour = CUiRgba.Mix(layer.Colour, flash, change.FlashStrength) } : layer;
			if (play is not null && play.SweepOf.Length > 0 && play.SweepOf.Equals(layer.Name, StringComparison.OrdinalIgnoreCase))
			{
				shown = shown with { Length = Math.Clamp(play.Sweep, 0, 1), LengthIsShare = true };
			}
			double own = play is not null && play.LayerOf.Length > 0 && play.LayerOf.Equals(layer.Name, StringComparison.OrdinalIgnoreCase)
				? play.LayerAlpha : layer.Alpha;
			if (own <= 0)
			{
				continue;                                   // nothing of it to see: nothing drawn
			}
			CUiPulse? swelling = pulses.Count == 0 ? null : Swelling(pulses, layer.Name);
			if (swelling is not null)
			{
				before.Add(new CUiDrawGroup(id, true, "pulse") { Pulse = swelling });
			}
			Layer(before, id, shown, at, style.Shape, passed * own);
			if (swelling is not null)
			{
				before.Add(new CUiDrawGroup(id, false, "pulse"));
			}
		}
		if (style.Change is not null)
		{
			before.Add(new CUiDrawSeam(id));
		}
		Content(before, box, node, style, rect, passed, change);
		if (style.Change is not null)
		{
			before.Add(new CUiDrawSeam(id));
		}
		if (sweep < 1)
		{
			before.Add(new CUiDrawClip(id, false, rect));
		}
		if (widens)
		{
			before.Add(new CUiDrawClip(id, true, growing ? rect : rect.Inflate(Uncut)));
		}
		if ((box.ClipX || box.ClipY) && box != _root)
		{
			bool shape = node.Props.Get("clip")?.Text == "shape" && !style.Shape.IsRectangle;
			before.Add(new CUiDrawClip(id, true, rect) { Shape = shape ? style.Shape.Outline(rect) : null });
			if (node.Kind.Name == "scroll")
			{
				// Its content moved in it, a group's transform alone: gliding, nothing inside is drawn again.
				double down = Scrolled?.Invoke(id) ?? 0;
				before.Add(new CUiDrawTransform(id, true) { Dy = -down, About = (rect.CentreX, rect.CentreY) });
				after.Add(new CUiDrawTransform(id, false));
				Edges(after, id, box, rect, down, node.EffectiveProps(Conditions), passed);
			}
			else if (node.Kind.Name == "view")
			{
				CUiViewed viewed = Viewed?.Invoke(id) ?? new CUiViewed(0, 0, 1);
				before.Add(new CUiDrawTransform(id, true) { Dx = viewed.X, Dy = viewed.Y, Scale = viewed.Zoom, About = (rect.X, rect.Y) });
				after.Add(new CUiDrawTransform(id, false));
			}
			after.Add(new CUiDrawClip(id, false, rect));
		}
		if (widens)
		{
			after.Add(new CUiDrawClip(id, false, rect));
			after.Add(new CUiDrawGroup(id, false, "wide"));
		}
		if (effect.Length > 0)
		{
			after.Add(new CUiDrawGroup(id, false, effect));
		}
		if (whole is not null)
		{
			after.Add(new CUiDrawGroup(id, false, "pulse"));
		}
		if (transformed)
		{
			after.Add(new CUiDrawTransform(id, false));
		}
		if (far is not null)
		{
			after.Add(new CUiDrawGroup(id, false, "far"));
		}
		return (before, after, passed);
	}

	/// <summary>The swelling of a layer; null for one that stands lit.</summary>
	private static CUiPulse? Swelling(IReadOnlyList<CUiPulse> pulses, string layer) =>
		pulses.FirstOrDefault(pulse => pulse.Layer.Equals(layer, StringComparison.OrdinalIgnoreCase));

	/// <summary>A scroll's edges faded where there is more past them: full once there is as much more as the fade is deep.</summary>
	private void Edges(List<CUiDrawCommand> into, int id, CUiBox box, CUiRect rect, double down, CUiProps props, double alpha)
	{
		double deep = Math.Min(Figure(props.Get("fade"), 0), rect.H / 2);
		if (deep <= 0 || props.Get("fade_colour") is not { } written)
		{
			return;
		}
		CUiRgba colour = Colour(written);
		void Edge(CUiRect strip, bool top, double more)
		{
			CUiRgba full = colour.TimesAlpha(alpha * Math.Clamp(more / deep, 0, 1));
			var from = new Vector2((float)strip.X, (float)(top ? strip.Top : strip.Bottom));
			var to = new Vector2((float)strip.X, (float)(top ? strip.Bottom : strip.Top));
			into.Add(new CUiDrawPolygon(id, CUiShape.Rectangle.Outline(strip), full)
			{
				GradientFrom = (from, full), GradientTo = (to, colour.TimesAlpha(0)),
			});
		}
		Edge(rect with { H = deep }, true, down);
		Edge(new CUiRect(rect.X, rect.Bottom - deep, rect.W, deep), false, CUiScrolling.Most(box) - down);
	}

	// ---- layers ----------------------------------------------------------------------------------------------------

	private void Layer(List<CUiDrawCommand> into, int id, CUiComputedLayer layer, CUiRect rect, CUiShape shape, double alpha)
	{
		switch (layer.Kind)
		{
			case "fill":
				if (layer.Material.Length > 0)
				{
					into.Add(new CUiDrawMaterial(id, layer.Material, rect, shape)
					{
						Base = layer.Colour, Params = layer.Params, Alpha = alpha, Blend = layer.Blend, Layer = layer.Name,
					});
					return;
				}
				var fill = new CUiDrawPolygon(id, shape.Outline(rect), layer.Colour.TimesAlpha(alpha)) { Blend = layer.Blend, Layer = layer.Name };
				if (layer.Gradient is { } gradient)
				{
					(Vector2 from, Vector2 to) = GradientLine(rect, gradient.Angle);
					fill = fill with
					{
						Colour = gradient.From.TimesAlpha(alpha),
						GradientFrom = (from, gradient.From.TimesAlpha(alpha)),
						GradientTo = (to, gradient.To.TimesAlpha(alpha)),
					};
				}
				into.Add(fill);
				return;
			case "line":
				into.Add(Line(id, layer, rect, shape, alpha));
				return;
			case "shadow":
				into.Add(new CUiDrawShadow(id, rect, shape, layer.Colour.TimesAlpha(alpha))
				{
					Offset = layer.Offset, Blur = layer.Blur, Spread = Math.Max(0, layer.Spread), Inner = layer.Inner, Layer = layer.Name,
				});
				return;
			case "glow":
				into.Add(new CUiDrawShadow(id, rect, shape, layer.Colour.TimesAlpha(alpha)) { Blur = layer.Reach, Glow = layer.Side, Layer = layer.Name });
				return;
			case "bar":
				into.Add(new CUiDrawPolygon(id, CUiShape.Rectangle.Outline(Bar(rect, layer)), layer.Colour.TimesAlpha(alpha)) { Layer = layer.Name });
				return;
			case "picture":
				if (layer.Pad is { } room)
				{
					rect = CUiRect.FromEdges(rect.Left + room.Left, rect.Top + room.Top, rect.Right - room.Right, rect.Bottom - room.Bottom);
				}
				if (Picture(id, layer.Own ? CUiOwnPicture.Name(id) : layer.Sprite, layer.File, layer.Frame, layer.Fit, layer.At, layer.Tint, layer.Tint2, rect, shape, alpha, layer.Blend, layer.Frames, layer.Crop) is { } picture)
				{
					if (layer.Material.Length > 0)
					{
						into.Add(Through(picture, layer.Material, shape) with
						{
							Params = layer.Params, Alpha = alpha, Layer = layer.Name, Tint = layer.Tint ?? CUiRgba.White,
						});
						return;
					}
					into.Add(picture with { Layer = layer.Name });
				}
				return;
		}
	}

	/// <summary>A picture drawn through a material, where it is fitted and of it what shows.</summary>
	private static CUiDrawMaterial Through(CUiDrawPicture picture, string material, CUiShape shape) => new(picture.Node, material, picture.Dest, shape)
	{
		Sprite = picture.Sprite.Length > 0 ? picture.Sprite : picture.File, Frame = picture.Frame, Frames = picture.Frames, Source = picture.Source, Blend = picture.Blend,
	};

	/// <summary>
	/// CSS's linear gradient line (CSS Images 3, section 3.1.1): through the middle of the rectangle at the angle - nought up,
	/// clockwise - <c>abs(W sin A) + abs(H cos A)</c> long, so its two colours fall on opposite corners; from its start to its end.
	/// </summary>
	public static (Vector2 From, Vector2 To) GradientLine(CUiRect rect, double angle)
	{
		double a = angle * Math.PI / 180;
		double dx = Math.Sin(a), dy = -Math.Cos(a);
		double half = (Math.Abs(rect.W * Math.Sin(a)) + Math.Abs(rect.H * Math.Cos(a))) / 2;
		return (new Vector2((float)(rect.CentreX - dx * half), (float)(rect.CentreY - dy * half)),
			new Vector2((float)(rect.CentreX + dx * half), (float)(rect.CentreY + dy * half)));
	}

	/// <summary>A line along one side of the shape, inside it by its inset and half its width, between the side's cuts; or round it all.</summary>
	private static CUiDrawLine Line(int id, CUiComputedLayer layer, CUiRect rect, CUiShape shape, double alpha)
	{
		double inset = layer.Inset + layer.Width / 2;
		CUiRgba colour = layer.Colour.TimesAlpha(alpha);
		if (layer.Side == "all")
		{
			return new CUiDrawLine(id, shape.Outline(rect.Inflate(-inset)), layer.Width, colour, true) { Layer = layer.Name };
		}
		bool across = layer.Side is "top" or "bottom";
		double start = layer.Side switch
		{
			"top" => rect.Left + Math.Max(shape.CutUpperLeft, shape.RoundUpperLeft),
			"bottom" => rect.Left + Math.Max(shape.CutLowerLeft, shape.RoundLowerLeft),
			"left" => rect.Top + Math.Max(shape.CutUpperLeft, shape.RoundUpperLeft),
			_ => rect.Top + Math.Max(shape.CutUpperRight, shape.RoundUpperRight),
		};
		double end = layer.Side switch
		{
			"top" => rect.Right - Math.Max(shape.CutUpperRight, shape.RoundUpperRight),
			"bottom" => rect.Right - Math.Max(shape.CutLowerRight, shape.RoundLowerRight),
			"left" => rect.Bottom - Math.Max(shape.CutLowerLeft, shape.RoundLowerLeft),
			_ => rect.Bottom - Math.Max(shape.CutLowerRight, shape.RoundLowerRight),
		};
		if (layer.Length is { } length)
		{
			end = Math.Min(end, start + (layer.LengthIsShare ? (end - start) * length : length));
		}
		double at = layer.Side switch
		{
			"top" => rect.Top + inset,
			"bottom" => rect.Bottom - inset,
			"left" => rect.Left + inset,
			_ => rect.Right - inset,
		};
		Vector2 a = across ? new Vector2((float)start, (float)at) : new Vector2((float)at, (float)start);
		Vector2 b = across ? new Vector2((float)end, (float)at) : new Vector2((float)at, (float)end);
		return new CUiDrawLine(id, new[] { a, b }, layer.Width, colour, false) { Layer = layer.Name };
	}

	private static CUiRect Bar(CUiRect rect, CUiComputedLayer layer)
	{
		double i = layer.Inset, w = layer.Width, e = layer.Ends ?? i;
		return layer.Side switch
		{
			"right" => new CUiRect(rect.Right - i - w, rect.Top + e, w, Math.Max(0, rect.H - 2 * e)),
			"top" => new CUiRect(rect.Left + e, rect.Top + i, Math.Max(0, rect.W - 2 * e), w),
			"bottom" => new CUiRect(rect.Left + e, rect.Bottom - i - w, Math.Max(0, rect.W - 2 * e), w),
			_ => new CUiRect(rect.Left + i, rect.Top + e, w, Math.Max(0, rect.H - 2 * e)),
		};
	}

	/// <summary>
	/// A picture fitted to a rectangle as CSS's <c>object-fit</c> fits it (CSS Images 3, section 4.5), set at <c>at</c>:
	/// <c>stretch</c> fills, its ratio lost; <c>contain</c> the largest inside; <c>cover</c> the smallest covering, what runs
	/// past cut away - at the shape where it is no plain rectangle; <c>none</c> its own size; <c>scale_down</c> the smaller
	/// of <c>none</c> and <c>contain</c>. <c>tile</c> and <c>nine</c> fill the rectangle as the renderer repeats or borders.
	/// Tints only on a mask.
	/// </summary>
	/// <param name="crop">How much of the picture's own edges is left out before it is fitted: a photograph's frame, a button's
	/// words under its sign. In its own pixels, or shares of it.</param>
	public CUiDrawPicture? Picture(int id, string sprite, string file, int frame, string fit, (double X, double Y) at,
		CUiRgba? tint, CUiRgba? tint2, CUiRect rect, CUiShape shape, double alpha, string blend = "mix", int held = 0,
		CUiCrop? crop = null)
	{
		string name = sprite.Length > 0 ? sprite : file;
		if (name.Length == 0)
		{
			return null;
		}
		if (frame <= 0)
		{
			frame = Math.Max(1, Pictures?.FrameOf(name) ?? 1);
		}
		if (_look.Picture(name) is var shown && shown != name)
		{
			// The theme's own in its place: as many frames side by side as the one it stands for, where that is a sprite.
			if (held == 0 && Pictures?.TryGet(name, out _, out _, out int stood) == true && stood > 1)
			{
				held = stood;
			}
			bool isFile = shown.Contains('/');
			(name, sprite, file) = (shown, isFile ? "" : shown, isFile ? shown : "");
		}
		bool mask = Pictures?.IsMask(name) == true || _look.Set.Masks.Contains(name);
		var picture = new CUiDrawPicture(id, sprite, frame, rect, new CUiRect(0, 0, 1, 1))
		{
			File = file, Mask = mask, Tint = mask ? tint : null, Tint2 = mask ? tint2 : null,
			Modulate = CUiRgba.White.TimesAlpha(alpha), Blend = blend, Frames = held,
		};
		if (fit is "tile" or "nine")
		{
			return picture with { Mode = fit };
		}
		bool own = CUiOwnPicture.NodeOf(name) is not null;
		if ((fit == "stretch" && crop is null && !own) || Pictures is null || !Pictures.TryGet(name, out double width, out double height, out int frames))
		{
			return picture;
		}
		if (own && held == 0)
		{
			picture = picture with { Frames = frames };     // its sprite is not known where it is drawn: how many it holds goes with it
		}
		double pw = width / Math.Max(1, held > 0 ? held : frames), ph = height;
		if (pw <= 0 || ph <= 0 || rect.W <= 0 || rect.H <= 0)
		{
			return picture;
		}
		CUiRect kept = crop?.Kept(pw, ph) ?? new CUiRect(0, 0, 1, 1);
		pw *= kept.W;
		ph *= kept.H;
		if (fit == "stretch" || pw <= 0 || ph <= 0)
		{
			return picture with { Source = kept };
		}
		double contain = Math.Min(rect.W / pw, rect.H / ph);
		double scale = fit switch
		{
			"contain" => contain,
			"cover" => Math.Max(rect.W / pw, rect.H / ph),
			"none" => 1,
			"scale_down" => Math.Min(1, contain),
			_ => contain,
		};
		double dw = pw * scale, dh = ph * scale;
		var full = new CUiRect(rect.X + (rect.W - dw) * at.X, rect.Y + (rect.H - dh) * at.Y, dw, dh);
		// What runs past the rectangle is cut, the source cut with it.
		double left = Math.Max(full.Left, rect.Left), top = Math.Max(full.Top, rect.Top);
		double right = Math.Min(full.Right, rect.Right), bottom = Math.Min(full.Bottom, rect.Bottom);
		var dest = CUiRect.FromEdges(left, top, right, bottom);
		var source = new CUiRect((left - full.Left) / dw, (top - full.Top) / dh, dest.W / dw, dest.H / dh);
		return picture with
		{
			Dest = dest,
			Source = new CUiRect(kept.X + source.X * kept.W, kept.Y + source.Y * kept.H, source.W * kept.W, source.H * kept.H),
			ClipTo = fit == "cover" && !shape.IsRectangle ? shape.Outline(rect) : null,
		};
	}

	// ---- content ---------------------------------------------------------------------------------------------------

	/// <summary>The sources as the node being drawn reads them: from inside the window its declaration belongs to.</summary>
	private IUiSources? _from;

	private void Content(List<CUiDrawCommand> into, CUiBox box, CUiTreeNode node, CUiComputedStyle style, CUiRect rect, double alpha,
		CUiChangeFrame? change)
	{
		CUiProps props = node.EffectiveProps(Conditions);
		_from = node.Window.Length > 0 ? Sources?.Within(node.Window) : Sources;
		switch (node.Kind.Name)
		{
			case "picture":
			{
				(double, double) at = _parents.TryGetValue(box.Node, out int parent) && _boxes[parent].Kind == EUiBoxKind.Free
					? (0.5, 0.5)
					: props.Get("at") is { Items.Count: 2 } pair ? (pair.Items[0].Number, pair.Items[1].Number) : (0.5, 0.5);
				string sprite = props.Get("sprite") is { Form: EUiValueForm.Binding } bound && _from is not null
					? CUiBindingEval.Text(bound.Text, _from, _look) : props.Text("flag_of") is { Length: > 0 } flagged ? CUiOwnPicture.Flag(flagged, node.Window) : props.Text("sprite");
				if (Picture(box.Node, sprite, props.Text("file") is var file && file.Contains('[') && _from is not null ? CUiBindingEval.Text(file, _from, _look) : file, Frame(props.Get("frame")), props.Text("fit", "stretch"), at,
					props.Get("tint") is { } tint ? Colour(tint) : null, props.Get("tint2") is { } tint2 ? Colour(tint2) : null,
					rect, style.Shape, alpha, held: (int)Figure(props.Get("frames"), 0), crop: CUiCrop.Of(props.Get("crop"), _look)) is { } picture)
				{
					if (props.Text("material").Length > 0)
					{
						into.Add(Through(picture, props.Text("material"), style.Shape) with
						{
							Alpha = alpha, Tint = props.Get("tint") is { } toned ? Colour(toned) : CUiRgba.White,
						});
					}
					else
					{
						into.Add(picture);
					}
				}
				return;
			}
			case "effect" when _look.Still:
				return;                                     // guns that never stand still (section 14.2)
			case "effect":
				// Its own keys over those of the named effect it uses.
				CUiProps named = _look.Effect(props.Text("use"))?.Props ?? CUiProps.Empty;
				into.Add(new CUiDrawEffect(box.Node, props.Text("kind", named.Text("kind")), rect)
				{
					Keys = new CUiProps(props.All.Concat(named.All.Where(prop => !props.Has(prop.Key))).ToList()), Alpha = alpha,
					Within = _parents.TryGetValue(box.Node, out int holder) ? _boxes[holder].Exact : rect,
				});
				return;
			case "meter":
				// Its value on its way to a new one, where it has a `change`.
				Meter(into, box.Node, props, rect, style, alpha, change is { Ended: false } && double.TryParse(change.Shown,
					System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double between) ? between : null);
				return;
			case "icon" when props.Text("as") == "lines":
				Chart(into, box.Node, props, rect.Inside(style.Pad ?? CUiEdges.None), Lines?.Invoke(node), alpha);
				return;
			case "icon" when props.Text("as") is "meter" or "ring":
			{
				if (props.Text("as") == "ring" && Slices?.Invoke(node) is { Count: > 0 } slices)
				{
					double raise = Figure(props.Get("raise"), 0);
					if (props.Get("palette")?.Items is { Count: > 0 } palette)
					{
						slices = slices.Select((slice, i) => (slice.Share, Colour(palette[i % palette.Count]))).ToList();
					}
					if (props.Get("lift") is { } lift)
					{
						CUiRgba towards = Colour(lift);
						double least = Figure(props.Get("lift_under"), CUiRgba.SeenFrom);
						slices = slices.Select(slice => (slice.Share, slice.Colour.Lifted(towards, least))).ToList();
					}
					Pie(into, box.Node, rect, slices, alpha, Hole(props), SweepOf(box.Node, props), raise, raise > 0 ? ChosenSlice?.Invoke(node) ?? -1 : -1);
					return;
				}
				// The value it is given, else a progress icon's fill, or its frame's share of its frames (section 10.3).
				double? share = props.Has("value") ? null : double.TryParse(_from?.Value("element", node.Name + ".value"), System.Globalization.NumberStyles.Float,
					System.Globalization.CultureInfo.InvariantCulture, out double read) ? read : 0;
				Meter(into, box.Node, props, rect, style, alpha, share);
				return;
			}
		}
		if (box.Text is null || !WritesHere(node, props))
		{
			return;
		}
		CUiRect inner = rect.Inside(style.Pad ?? CUiEdges.None);
		CUiRgba colour = style.Text.Colour;
		// A change's flash, or that of an animation of the node's own.
		(CUiRgba Colour, double Strength) over = change?.Flash is { } flash && change.FlashOf.Length == 0 ? (flash, change.FlashStrength)
			: Motion?.Invoke(box.Node) is { Flash: { } own } lit ? (own, lit.FlashStrength) : default;
		double size = box.TextSize > 0 ? box.TextSize : style.Text.Size;
		double wordsScale = change is { ScaleOf: "words" } ? change.Scale : 1;
		if (change?.Roll is { } roll && Measure is not null)
		{
			double x = 0;
			CUiTextStyle text = style.Text;
			foreach (CUiRollChar cell in roll)
			{
				string written = cell.New.Text.Length > 0 ? cell.New.Text : cell.Old.Text;
				double advance = Measure.Measure(written, text, size, 0, EUiMeasureMode.Unbounded).Width;
				var cellBox = new CUiRect(inner.X + x, inner.Y, advance, inner.H);
				if (cell.Changed && cell.Turned < 1 && cell.Old.Text.Length > 0)
				{
					into.Add(new CUiDrawText(box.Node, CUiValueText.Coloured(cell.Old), cellBox, text, size, 1, colour.TimesAlpha(alpha * (1 - cell.Turned)))
					{
						Offset = (0, cell.OldOffset(change.Direction)), Over = over,
					});
				}
				if (cell.New.Text.Length > 0)
				{
					into.Add(new CUiDrawText(box.Node, CUiValueText.Coloured(cell.New), cellBox, text, size, 1,
						colour.TimesAlpha(cell.Changed ? alpha * cell.Turned : alpha))
					{
						Offset = cell.Changed ? (0, cell.NewOffset(change.Direction)) : (0, 0),
						Over = cell.Lit > 0 && change.RollLight.A > 0 ? (change.RollLight with { A = 1 }, change.RollLight.A * cell.Lit) : over,
					});
				}
				x += advance + text.Spacing;
			}
			return;
		}
		if (change?.Leaving is { } leaving)
		{
			into.Add(new CUiDrawText(box.Node, leaving, inner, style.Text, size, box.Lines, colour.TimesAlpha(alpha * change.LeavingAlpha))
			{
				Offset = change.LeavingOffset, Cut = box.TextCut, Scale = wordsScale, Over = over,
			});
		}
		string shown = change?.Shown ?? RunUp(box.Node, box.Text);
		into.Add(new CUiDrawText(box.Node, shown, inner, style.Text, size, box.Lines, colour.TimesAlpha(alpha * (change?.ShownAlpha ?? 1)))
		{
			Cut = box.TextCut, Offset = change?.ShownOffset ?? (0, 0), Scale = wordsScale, Over = over, Room = Math.Max(0, box.W - box.Pad.Across),
		});
		if (change?.Cursor is { A: > 0 } cursor && Measure is not null)
		{
			double typed = shown.Length == 0 ? 0 : Measure.Measure(shown, style.Text, size, 0, EUiMeasureMode.Unbounded).Width + 3;
			into.Add(new CUiDrawPolygon(box.Node, CUiShape.Rectangle.Outline(new CUiRect(inner.X + typed, inner.CentreY - size * 0.47, size * 0.5, size * 0.94)),
				cursor.TimesAlpha(alpha)));
		}
	}

	/// <summary>Whether the list writes a node's words: a part's always; an element's where it is drawn <c>face</c>.</summary>
	private static bool WritesHere(CUiTreeNode node, CUiProps props)
	{
		if (!node.IsElement)
		{
			return true;
		}
		string draw = props.Text("draw", props.Text("style").Length > 0 ? "face" : "own");
		return draw == "face";
	}

	/// <summary>
	/// A meter (<c>docs/mechanics/uilanguage.md</c>, sections 10.2 and 21.3): a bar lit to its share; or <c>count</c> blocks
	/// <c>gap</c> apart, each lit where its index is under the share times the count rounded to the nearest, a half going
	/// up, in the shape of the node's style - with <c>partial</c>, the whole ones lit and the one the share ends in lit in part, by a clip; or a ring.
	/// <c>colours = { lit unlit edge }</c>, the last a line round an unlit block; lit in the words' colour and unlit clear where none is given.
	/// </summary>
	private void Meter(List<CUiDrawCommand> into, int id, CUiProps props, CUiRect rect, CUiComputedStyle style, double alpha, double? given)
	{
		double value = Math.Clamp(given ?? (props.Get("value") is { Form: EUiValueForm.Binding } bound && _from is not null
			? CUiBindingEval.Number(bound, _from, _look) ?? 0 : Figure(props.Get("value"), 0)), 0, 1);
		value *= SweepOf(id, props);
		IReadOnlyList<CUiValue> colours = props.Get("colours")?.Items ?? Array.Empty<CUiValue>();
		CUiRgba lit = (colours.Count > 0 ? Colour(colours[0]) : style.Text.Colour).TimesAlpha(alpha);
		CUiRgba unlit = (colours.Count > 1 ? Colour(colours[1]) : CUiRgba.Clear).TimesAlpha(alpha);
		CUiRgba edge = (colours.Count > 2 ? Colour(colours[2]) : CUiRgba.Clear).TimesAlpha(alpha);
		switch (props.Text("as") == "ring" ? "ring" : props.Text("form", "bar"))
		{
			case "blocks":
			{
				int count = Math.Clamp((int)(props.Get("count") is { Form: EUiValueForm.Binding } many && _from is not null
					? CUiBindingEval.Number(many, _from, _look) ?? 10 : Figure(props.Get("count"), 10)), 1, 64);
				double gap = Figure(props.Get("gap"), 2);
				double each = (rect.W - gap * (count - 1)) / count;
				bool partial = props.Get("partial")?.IsTrue == true;
				double share = value * count;
				int whole = partial ? (int)Math.Floor(share + 1e-9) : (int)Math.Floor(share + 0.5);
				Func<int, double>? heat = props.Get("hot") is not null && !_look.Still ? Heat?.Invoke(id, whole, Figure(props.Get("cool"), 0.5)) : null;
				CUiRgba hot = props.Get("hot") is { } glowing ? Colour(glowing).TimesAlpha(alpha) : lit;
				CUiRgba? glow = props.Get("glow") is { } lightOf ? Colour(lightOf) : null;
				for (int i = 0; i < count; i++)
				{
					var block = new CUiRect(rect.X + i * (each + gap), rect.Y, each, rect.H);
					List<Vector2> outline = style.Shape.Outline(block);
					if (i < whole)
					{
						double warm = heat?.Invoke(i) ?? 0;
						if (glow is { } light)
						{
							into.Add(new CUiDrawPolygon(id, style.Shape.Outline(block.Inflate(2)), light.TimesAlpha(alpha * (1 + 2.5 * warm))));
						}
						into.Add(new CUiDrawPolygon(id, outline, warm > 0 ? CUiRgba.Mix(lit, hot, warm) : lit));
						continue;
					}
					into.Add(new CUiDrawPolygon(id, outline, unlit));
					if (i == whole && props.Get("next") is { } next)
					{
						// Swelling by the renderer's group: nothing is drawn again for it.
						into.Add(new CUiDrawGroup(id, true, "pulse") { Pulse = _look.Still ? NextPulse.Stilled() : NextPulse });
						into.Add(new CUiDrawPolygon(id, outline, Colour(next).TimesAlpha(alpha)));
						into.Add(new CUiDrawGroup(id, false, "pulse"));
					}
					if (edge.A > 0)
					{
						into.Add(new CUiDrawLine(id, outline, 1, edge, true));
					}
					if (partial && i == whole && share - whole > 1e-9)
					{
						into.Add(new CUiDrawClip(id, true, block with { W = each * (share - whole) }));
						into.Add(new CUiDrawPolygon(id, outline, lit));
						into.Add(new CUiDrawClip(id, false, block));
					}
				}
				return;
			}
			case "ring":
			{
				double radius = Math.Min(rect.W, rect.H) / 2, inner = radius * Hole(props);
				into.Add(new CUiDrawPolygon(id, Arc(rect, radius, inner, 1), unlit));
				if (value > 0)
				{
					into.Add(new CUiDrawPolygon(id, Arc(rect, radius, inner, value), lit));
				}
				return;
			}
			default:
				bool up = props.Text("axis") == "up";
				into.Add(new CUiDrawPolygon(id, style.Shape.Outline(rect), unlit));
				if (value > 0)
				{
					InShape(up ? rect with { Y = rect.Y + rect.H * (1 - value), H = rect.H * value } : rect with { W = rect.W * value }, lit);
				}
				if (props.Get("tip") is { } tip)
				{
					double past = Figure(props.Get("tip_past"), TipPast);
					CUiRect line = up ? new CUiRect(rect.X - past, rect.Y + rect.H * (1 - value) - 1, rect.W + 2 * past, 2)
						: new CUiRect(rect.X + rect.W * value - 1, rect.Y - past, 2, rect.H + 2 * past);
					InShape(line, Colour(tip).TimesAlpha(alpha));
				}
				return;
		}

		// A part of a bar cut at its style's shape - a card's cut corner -; whole where it has none.
		void InShape(CUiRect part, CUiRgba colour)
		{
			List<Vector2> outline = style.Shape.Equals(CUiShape.Rectangle) ? CUiShape.Rectangle.Outline(part)
				: CUiPolygon.Within(style.Shape.Outline(rect), part);
			if (outline.Count > 2)
			{
				into.Add(new CUiDrawPolygon(id, outline, colour));
			}
		}
	}

	/// <summary>
	/// A pie's slices as a ring: from three o'clock against the clock, as the engine lays a pie and asks which slice the
	/// pointer is on (<c>CGuiIcon.SliceAt</c>); what runs past the whole is not drawn. A hair of the ground shows between two.
	/// </summary>
	/// <para>Swept out so far (<c>sweep</c>), each slice that share of its way round; the one its screen chose <c>raise</c> units
	/// further out than the rest and lighter (<c>raise</c>).</para>
	private static void Pie(List<CUiDrawCommand> into, int id, CUiRect rect, IReadOnlyList<(double Share, CUiRgba Colour)> slices, double alpha,
		double hole, double sweep, double raise, int chosen)
	{
		double radius = Math.Min(rect.W, rect.H) / 2, inner = radius * hole, gap = radius <= 0 ? 0 : 1 / (2 * Math.PI * radius);
		double start = 0;
		for (int i = 0; i < slices.Count; i++)
		{
			(double share, CUiRgba colour) = slices[i];
			share *= sweep;
			double from = start, to = Math.Min(1, start + share);
			start += share;
			if (to - from <= 0)
			{
				continue;
			}
			// A slice too thin for a hair at either side has less of one: many of them side by side are no hole in the ring.
			double hair = Math.Min(gap, (to - from) / 5);
			CUiRgba lit = i == chosen ? CUiRgba.Mix(colour, CUiRgba.White with { A = colour.A }, ChosenLight) : colour;
			into.Add(new CUiDrawPolygon(id, Band(rect, i == chosen ? radius + raise : radius, inner, 0.25 - to + hair, to - from - 2 * hair), lit.TimesAlpha(alpha)));
		}
	}

	/// <summary>
	/// A chart's lines from its box's left to its right, each point as high as its share of the box: the light round a line first,
	/// so wide (<c>glow</c>), then the line. One that never leaves nought is drawn in <c>flat</c>.
	/// </summary>
	private void Chart(List<CUiDrawCommand> into, int id, CUiProps props, CUiRect rect, IReadOnlyList<(IReadOnlyList<double> Heights, CUiRgba Colour)>? lines, double alpha)
	{
		double thick = Figure(props.Get("thick"), 2), glow = Figure(props.Get("glow"), 0);
		foreach ((IReadOnlyList<double> heights, CUiRgba given) in lines ?? Array.Empty<(IReadOnlyList<double>, CUiRgba)>())
		{
			if (heights.Count < 2)
			{
				continue;
			}
			CUiRgba colour = (props.Get("flat") is { } flat && heights.All(height => height <= 0.001) ? Colour(flat) : given).TimesAlpha(alpha);
			List<Vector2> points = heights.Select((height, i) => new Vector2((float)(rect.X + rect.W * i / (heights.Count - 1)),
				(float)(rect.Bottom - rect.H * Math.Clamp(height, 0, 1)))).ToList();
			if (glow > 0)
			{
				into.Add(new CUiDrawLine(id, points, glow, colour.TimesAlpha(GlowAlpha), false));
			}
			into.Add(new CUiDrawLine(id, points, thick, colour, false));
		}
	}

	/// <summary>How the block after the last lit swells: about once a second.</summary>
	private static readonly CUiPulse NextPulse = new("", 0.25, 0.6, 1.05, 0);

	/// <summary>How strong the light round a chart's line is.</summary>
	private const double GlowAlpha = 0.18;

	/// <summary>How far a bar's <c>tip</c> stands past either of its sides, where no <c>tip_past</c> says.</summary>
	private const double TipPast = 3;

	/// <summary>How much white is mixed into the slice its screen chose.</summary>
	private const double ChosenLight = 0.15;

	/// <summary>A ring's hole, a share of its breadth: two thirds where none is given.</summary>
	private double Hole(CUiProps props) => Math.Clamp(Figure(props.Get("hole"), 2.0 / 3), 0, 0.95);

	/// <summary>How far a part with <c>sweep = yes</c> is drawn out by its window's motion; all of it for any other.</summary>
	private double SweepOf(int id, CUiProps props) => (props.Get("sweep")?.IsTrue == true ? Math.Clamp(Sweep?.Invoke(id) ?? 1, 0, 1) : 1) * OwnSweep(id);

	/// <summary>How far a node is drawn out by a <c>sweep</c> of its own <c>animate</c> that names no layer; all of it where it has none.</summary>
	private double OwnSweep(int id) => Motion?.Invoke(id) is { SweepOf.Length: 0 } play ? Math.Clamp(play.Sweep, 0, 1) : 1;

	/// <summary>A text whose number is being run up from nought, as far as it has got, in its own form.</summary>
	private string RunUp(int id, string text)
	{
		double share = OwnSweep(id);
		if (share >= 1)
		{
			return text;
		}
		List<CUiTextUnit> units = CUiValueText.Split(text);
		return CUiValueText.Figure(units) is { } figure ? CUiValueText.WriteLike(figure.Value * share, units, figure) : text;
	}

	/// <summary>A band of a ring from the top, clockwise, so much of the way round.</summary>
	private static List<Vector2> Arc(CUiRect rect, double outer, double inner, double share) => Band(rect, outer, inner, 0, share);

	/// <summary>The same from so far round, a share of the turn from the top.</summary>
	private static List<Vector2> Band(CUiRect rect, double outer, double inner, double from, double share)
	{
		int steps = Math.Max(2, (int)Math.Ceiling(48 * share));
		var points = new List<Vector2>();
		for (int i = 0; i <= steps; i++)
		{
			double a = -Math.PI / 2 + 2 * Math.PI * (from + share * i / steps);
			points.Add(new Vector2((float)(rect.CentreX + outer * Math.Cos(a)), (float)(rect.CentreY + outer * Math.Sin(a))));
		}
		for (int i = steps; i >= 0; i--)
		{
			double a = -Math.PI / 2 + 2 * Math.PI * (from + share * i / steps);
			points.Add(new Vector2((float)(rect.CentreX + inner * Math.Cos(a)), (float)(rect.CentreY + inner * Math.Sin(a))));
		}
		return points;
	}

	private CUiRgba Colour(CUiValue value) =>
		value.Form == EUiValueForm.Binding ? (_from is null ? CUiRgba.Clear : CUiBindingEval.Colour(value, _from, _look) ?? CUiRgba.Clear)
		: _look.ColourOf(value);

	/// <summary>A picture's frame, from one: a figure, or an element's as it stands (<c>[element:x.frame]</c>).</summary>
	private int Frame(CUiValue? value) => value is { Form: EUiValueForm.Binding }
		? _from is null ? 1 : (int)(CUiBindingEval.Number(value, _from, _look) ?? 1) : (int)Figure(value, 1);

	private double Figure(CUiValue? value, double fallback) => value is null ? fallback : _look.NumberOf(value);
}
