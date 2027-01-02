using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Interface.Ui.Check;

/// <summary>
/// The check's rules (<c>docs/mechanics/uilanguage.md</c>, section 20.2), as functions of a window laid out: what
/// <c>OpenHOI3.UiCheck</c> runs under every theme, density and canvas shape, and the client's <c>--uicheck</c> on the
/// windows it laid out - the very code the client runs. Each answers its findings, one a line; none changes anything.
/// </summary>
public static class CUiCheck
{
	/// <summary>Within this many units of its room a text is reported as close, not as fitting (20.2).</summary>
	public const double CloseBy = 2;

	/// <summary>A hit area's least side, in the screen's pixels, where a theme's <c>least_hit</c> gives none.</summary>
	public const double LeastHit = 16;

	/// <summary>The share of a type's size that is air over its capitals in a line: a room less high than the line by no more cuts no letter.</summary>
	public const double LineAir = 0.25;

	private static CUiFinding Found(EUiFinding kind, CUiLaidWindow window, CUiTreeNode? node, string message) =>
		new(kind, window.Window, node?.Name ?? "", message) { File = node?.File ?? "", Line = node?.Line ?? 0 };

	private static string Of(CUiTreeNode node) => node.Name.Length > 0 ? node.Name : node.ToString();

	private static string Units(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

	/// <summary>
	/// Missing: a name placed that the window's type lacks. Left out: a name of the type's that no variant places and
	/// <c>omit</c> does not list (11.1). <paramref name="typeNames"/> are the type's element names, from its <c>.gui</c> declaration.
	/// </summary>
	public static List<CUiFinding> Elements(CUiLaidWindow window, IReadOnlyCollection<string> typeNames)
	{
		var findings = new List<CUiFinding>();
		var type = new HashSet<string>(typeNames, StringComparer.OrdinalIgnoreCase);
		var omitted = new HashSet<string>(window.Tree.Root.Props.Names("omit"), StringComparer.OrdinalIgnoreCase);
		foreach (CUiTreeNode node in window.Tree.Nodes.Skip(1).Where(node => node.IsElement && node.Window == window.Window))
		{
			if (node.Kind.Name != "place" && !type.Contains(node.Name))
			{
				findings.Add(Found(EUiFinding.Missing, window, node, $"places {node.Name}, which window {window.Window} of the .gui files does not have"));
			}
		}
		var placed = new HashSet<string>(window.Tree.Nodes.Skip(1).Where(node => node.Window == window.Window).Select(node => node.Name),
			StringComparer.OrdinalIgnoreCase);
		placed.UnionWith(window.Tree.Elements);
		foreach (string name in typeNames.Where(name => !placed.Contains(name) && !omitted.Contains(name)))
		{
			findings.Add(Found(EUiFinding.LeftOut, window, window.Tree.Root, $"leaves out {name} without saying so in omit"));
		}
		return findings;
	}

	/// <summary>
	/// Does not fit: a text wider or taller than its room after its fit; a container whose children overflow it once every
	/// one is at its least; a <c>fill</c> with nothing left to take. Close: a text within two units of its room.
	/// Cut off: a text cut by its ellipsis, its clip or its <c>lines</c>; one held to the least size and wrapped, as a note.
	/// Words drawn in no colour or not at all are not words to be read, and not judged. No sample: the same of a text whose words
	/// are the check's guess, and of a container only such a text makes too large.
	/// </summary>
	/// <param name="guessed">The nodes whose words nothing says, measured by a guess; none where not given.</param>
	/// <param name="anyHeight">Whether what holds the window says how high it is, which only that knows: a <c>fill</c> down it is not judged.</param>
	public static List<CUiFinding> Fits(CUiLaidWindow window, IReadOnlySet<int>? guessed = null, bool anyHeight = false)
	{
		var findings = new List<CUiFinding>();
		bool Guess(CUiBox box) => guessed is not null && (guessed.Contains(box.Node) || box.Children.Any(Guess));
		CUiFinding Fault(EUiFinding kind, CUiBox box, string message) => Guess(box)
			? Found(EUiFinding.NoSample, window, window.Node(box), message + " by a guess at words nothing gives a sample of")
			: Found(kind, window, window.Node(box), message);
		foreach (CUiBox box in window.Boxes.Values.OrderBy(box => box.Node))
		{
			CUiTreeNode node = window.Node(box);
			if (box.Overflows && box.Text is null)
			{
				findings.Add(Fault(EUiFinding.DoesNotFit, box, $"what {Of(node)} holds is larger than it even with every child at its least"));
			}
			if (box.Starved && !(anyHeight && box.H <= 1e-6 && box.W > 1e-6))
			{
				findings.Add(Found(EUiFinding.DoesNotFit, window, node, $"{Of(node)} fills, and nothing is left to take"));
			}
			if (box.Text is null || box.TextStyle.Colour.A <= 0 || node.Props.Get("opacity") is { Form: EUiValueForm.Number, Number: <= 0 })
			{
				continue;
			}
			double room = Math.Max(0, box.W - box.Pad.Across);
			double tall = box.H - box.Pad.Down;
			// The line of a typeface is higher than its letters: air above the capitals, a quarter of the size and more.
			double air = box.TextSize * LineAir;
			if (box.Overflows || box.TextWidth > room + 1e-6)
			{
				findings.Add(Fault(EUiFinding.DoesNotFit, box, $"{Of(node)}'s words are {Units(box.TextWidth)} wide in a room of {Units(room)}"));
			}
			// A box as wide as its words want is sized by them and cannot be close: its room is its words' own width.
			else if (!box.TextCut && box.Lines == 1 && room - box.TextWidth <= CloseBy
				&& !(box.Width.Kind == EUiLength.Fit && box.W + 1e-6 >= box.WishW))
			{
				findings.Add(Found(EUiFinding.Close, window, node,
					$"{Of(node)}'s words are {Units(box.TextWidth)} wide in a room of {Units(room)}: within {Units(CloseBy)} units"));
			}
			if (box.TextCut)
			{
				findings.Add(Fault(EUiFinding.CutOff, box, $"{Of(node)}'s words are cut at {Units(room)} units"));
			}
			// Raised to the floor and still one line - a word wider than its room - is reported as not fitting, above.
			if (box.Wrapped && box.Lines > 1)
			{
				findings.Add(Fault(EUiFinding.CutOff, box,
					$"{Of(node)}'s words are held to the least size and wrap onto {box.Lines} lines: a design to look at"));
			}
			if (box.TextHeight > tall + air + 1e-6)
			{
				findings.Add(Fault(EUiFinding.DoesNotFit, box,
					$"{Of(node)}'s words are {Units(box.TextHeight)} high in a room of {Units(tall)}"));
			}
		}
		return findings;
	}

	/// <summary>
	/// Cut off: a node, or part of one, outside the clip of a container above it, or outside the screen, by more than the
	/// pixel its edges are rounded by. **Of a container it is what it holds that counts**, and a <c>rule</c> holds nothing: a
	/// plate that runs under the screen's edge, or a row higher than the room of its words, cuts nothing where all in it is
	/// seen. A window put in the one checked is checked by itself.
	/// </summary>
	/// <param name="screen">The screen; null for a window that stands in another, which alone knows where.</param>
	/// <param name="turned">How far a node is turned, in degrees; not at all where not given.</param>
	public static List<CUiFinding> Outside(CUiLaidWindow window, CUiRect? screen, Func<CUiTreeNode, double>? turned = null)
	{
		var findings = new List<CUiFinding>();
		double pixel = Math.Max(1, 1 / Math.Max(1e-6, window.Scale)) + 1e-3;
		Visit(window.Root, screen ?? new CUiRect(-1e9, -1e9, 2e9, 2e9));
		return findings;

		// As it is drawn: turned about its middle.
		CUiRect Drawn(CUiBox box)
		{
			double turn = turned?.Invoke(window.Node(box)) ?? 0;
			if (turn == 0)
			{
				return box.Rect;
			}
			double cos = Math.Abs(Math.Cos(turn * Math.PI / 180)), sin = Math.Abs(Math.Sin(turn * Math.PI / 180));
			double w = box.Rect.W * cos + box.Rect.H * sin, h = box.Rect.W * sin + box.Rect.H * cos;
			return new CUiRect(box.Rect.CentreX - w / 2, box.Rect.CentreY - h / 2, w, h);
		}

		bool Holds(CUiRect within, CUiRect drawn) => drawn.Left >= within.Left - pixel && drawn.Top >= within.Top - pixel
			&& drawn.Right <= within.Right + pixel && drawn.Bottom <= within.Bottom + pixel;

		void Visit(CUiBox box, CUiRect within)
		{
			CUiTreeNode node = window.Node(box);
			if (box != window.Root && box.Children.Count == 0 && node.Kind.Family != EUiKindFamily.Container && node.Kind.Name is not ("rule" or "window" or "place") && box.Rect.W > 0 && box.Rect.H > 0 && Drawn(box) is var drawn && !Holds(within, drawn))
			{
				findings.Add(Found(EUiFinding.CutOff, window, node, $"{Of(node)} at {drawn} runs outside {within}"));
				return;
			}
			if (node.Kind.Name == "view")
			{
				return;                                     // larger than it shows, and moved: what it holds is the screen's to put
			}
			CUiRect inner = box.ClipX || box.ClipY ? box.Rect : within;
			if (node.Kind.Name == "scroll")
			{
				inner = inner with { H = Math.Max(inner.H, CUiScrolling.Most(box) + box.H) };   // what runs past its foot is scrolled to
			}
			foreach (CUiBox child in box.Children)
			{
				Visit(child, inner);
			}
		}
	}

	/// <summary>
	/// Overlap: two siblings' rectangles in a <c>free</c>; two siblings' hit areas, one of them to be pressed, where the later
	/// does not say <c>over = yes</c>. A line that crosses another or ends on what it leads to is drawn so on purpose, unless it runs
	/// through words; and two texts that take the pointer for their tooltips alone take no press from each other. What overlaps by no more than the pixel its edges are rounded by does not.
	/// </summary>
	public static List<CUiFinding> Overlaps(CUiLaidWindow window, CUiHits hits)
	{
		var findings = new List<CUiFinding>();
		double pixel = Math.Max(1, 1 / Math.Max(1e-6, window.Scale)) + 1e-3;
		bool Overlap(CUiRect a, CUiRect b) => Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left) > pixel
			&& Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top) > pixel;
		bool Lines(CUiBox a, CUiBox b) => window.Node(a).Kind.Name == "rule" && b.Text is null || window.Node(b).Kind.Name == "rule" && a.Text is null;
		bool Press(CUiHitArea area) => Pressed.Contains(window.Tree.Nodes[area.Node].Kind.Name);
		foreach (CUiBox free in window.Boxes.Values.Where(box => box.Kind == EUiBoxKind.Free && window.Node(box).Kind.Name != "view"))
		{
			for (int i = 0; i < free.Children.Count; i++)
			{
				for (int j = i + 1; j < free.Children.Count; j++)
				{
					CUiBox a = free.Children[i], b = free.Children[j];
					CUiTreeNode later = window.Node(b);
					if (Overlap(a.Rect, b.Rect) && !Lines(a, b) && later.Props.Get("over")?.IsTrue != true)
					{
						findings.Add(Found(EUiFinding.Overlap, window, later, $"{Of(window.Node(a))} and {Of(later)} overlap in a free"));
					}
				}
			}
		}
		foreach ((CUiHitArea earlier, CUiHitArea later) in hits.Overlaps())
		{
			if (!Press(earlier) && !Press(later) || !Overlap(CUiPolygon.Bounds(earlier.Outline), CUiPolygon.Bounds(later.Outline)))
			{
				continue;
			}
			CUiTreeNode node = window.Tree.Nodes[later.Node];
			findings.Add(Found(EUiFinding.Overlap, window, node,
				$"the hit areas of {Of(window.Tree.Nodes[earlier.Node])} and {Of(node)} overlap; the later may say over = yes"));
		}
		return findings;
	}

	/// <summary>
	/// The kinds a player presses, whose hit area <c>least_hit</c> is for: an element of the original's that is pressed or
	/// typed into, and the mod's own key and field. A text, an icon, a list's ground or a window takes the pointer for its
	/// tooltip or to keep it from the map, and is not a target to be hit.
	/// </summary>
	private static readonly HashSet<string> Pressed = new(StringComparer.Ordinal) { "button", "checkbox", "edit", "scrollbar", "key", "field" };

	/// <summary>
	/// Too small: a text under the least size in the screen's pixels; a hit area of what a player presses (<see cref="Pressed"/>)
	/// smaller than <c>least_hit</c> on a side.
	/// </summary>
	public static List<CUiFinding> Sizes(CUiLaidWindow window, CUiHits hits, double leastText = 11, double leastHit = LeastHit)
	{
		var findings = new List<CUiFinding>();
		foreach (CUiBox box in window.Boxes.Values.Where(box => box.Text is not null).OrderBy(box => box.Node))
		{
			if (box.TextSize * window.Scale < leastText - 1e-6)
			{
				findings.Add(Found(EUiFinding.TooSmall, window, window.Node(box),
					$"{Of(window.Node(box))}'s words are {Units(box.TextSize * window.Scale)} pixels, under {Units(leastText)}"));
			}
		}
		foreach (CUiHitArea area in hits.Areas.Where(area => area.Presses && Pressed.Contains(window.Tree.Nodes[area.Node].Kind.Name)))
		{
			CUiRect bounds = CUiPolygon.Bounds(area.Outline);
			if (Math.Min(bounds.W, bounds.H) * window.Scale < leastHit - 1e-6)
			{
				findings.Add(Found(EUiFinding.TooSmall, window, window.Tree.Nodes[area.Node],
					$"{Of(window.Tree.Nodes[area.Node])} takes the pointer over {Units(bounds.W * window.Scale)} by {Units(bounds.H * window.Scale)} pixels, under {Units(leastHit)}"));
			}
		}
		return findings;
	}

	/// <summary>
	/// What reads the screen - a material that does (<c>glass</c>, or a mod's whose shader says <c>reads screen</c>), a
	/// veil - inside a <c>tilt</c>, <c>lean</c> or <c>fade</c> group, or in a window on the HUD's tilted plane: it would read
	/// the group's own buffer and not the screen (15.3).
	/// </summary>
	public static List<CUiFinding> ScreenInGroups(CUiLaidWindow window, CUiSet set, Func<string, bool>? readsScreen = null)
	{
		readsScreen ??= material => set.Registry.Materials.TryGetValue(material, out var engine) && engine.ReadsScreen;
		var findings = new List<CUiFinding>();
		bool tilted = window.Tree.Root.Props.Text("tilt") == "with_hud";
		Visit(window.Tree.Root, tilted ? "the HUD's tilt" : "");
		return findings;

		void Visit(CUiTreeNode node, string group)
		{
			string effect = node.Kind.Name == "group" ? node.Props.Text("effect") : "";
			if (effect is "tilt" or "lean" or "fade")
			{
				group = $"a {effect} group";
			}
			if (group.Length > 0)
			{
				IEnumerable<string> materials = window.Styles.TryGetValue(node.Id, out var style)
					? style.Layers.Select(layer => layer.Material).Where(name => name.Length > 0) : Enumerable.Empty<string>();
				materials = materials.Append(node.Props.Text("material")).Where(name => name.Length > 0);
				foreach (string material in materials.Where(readsScreen).Distinct())
				{
					findings.Add(Found(EUiFinding.BlurInGroup, window, node,
						$"{Of(node)}'s material {material} reads the screen inside {group}: it would read the group's own buffer"));
				}
				if (node.Props.Has("veil"))
				{
					findings.Add(Found(EUiFinding.BlurInGroup, window, node, $"{Of(node)}'s veil stands inside {group}"));
				}
			}
			foreach (CUiTreeNode child in node.Children)
			{
				Visit(child, group);
			}
		}
	}

	/// <summary>
	/// Hit is not drawn: where an element takes the pointer - as the engine placed it, <paramref name="taken"/> by node - is
	/// not where its hit area, its drawn shape, is: the input trap of section 1.4. Compared by bounds, to half a unit.
	/// </summary>
	public static List<CUiFinding> HitsDrawn(CUiLaidWindow window, CUiHits hits, IReadOnlyDictionary<int, CUiRect> taken)
	{
		var findings = new List<CUiFinding>();
		foreach (CUiHitArea area in hits.Areas)
		{
			if (!taken.TryGetValue(area.Node, out CUiRect clicks))
			{
				continue;
			}
			CUiRect drawn = CUiPolygon.Bounds(area.Outline);
			// What stands in a scroll is cut at its rectangle, the pointer with it; in a view it is enlarged with it.
			bool viewed = false;
			for (CUiTreeNode? at = window.Tree.Nodes[area.Node].Parent; at is not null; at = at.Parent)
			{
				if (at.Kind.Name == "scroll" && window.Boxes.TryGetValue(at.Id, out CUiBox? view))
				{
					clicks = CUiRect.FromEdges(Math.Max(clicks.Left, view.Rect.Left), Math.Max(clicks.Top, view.Rect.Top),
						Math.Min(clicks.Right, view.Rect.Right), Math.Min(clicks.Bottom, view.Rect.Bottom));
				}
				viewed |= at.Kind.Name == "view";
			}
			if (area.Declared || viewed)
			{
				continue;                                   // the declaration takes it past the shape, or as its parent's
			}
			if (Math.Abs(drawn.X - clicks.X) > 0.5 || Math.Abs(drawn.Y - clicks.Y) > 0.5 || Math.Abs(drawn.W - clicks.W) > 0.5
				|| Math.Abs(drawn.H - clicks.H) > 0.5)
			{
				CUiTreeNode node = window.Tree.Nodes[area.Node];
				findings.Add(Found(EUiFinding.HitNotDrawn, window, node, $"{Of(node)} takes the pointer at {clicks} and is hit and drawn at {drawn}"));
			}
		}
		return findings;
	}

	/// <summary>Not themeable: a colour written out in a window, or a length that is not a token, a fill, a fit or a share (section 8).</summary>
	public static List<CUiFinding> Themeable(CUiLaidWindow window)
	{
		string[] lengths = { "width", "height", "gap", "pad", "margin", "least_width", "most_width", "least_height", "most_height", "line_gap" };
		var findings = new List<CUiFinding>();
		foreach (CUiTreeNode node in window.Tree.Nodes.Where(node => node.Template.Length == 0))
		{
			foreach (CUiProp prop in node.Props.All)
			{
				foreach (CUiValue value in CUiValueWalk.Values(prop.Value))
				{
					if (value.Form == EUiValueForm.Colour)
					{
						findings.Add(Found(EUiFinding.NotThemeable, window, node, $"{Of(node)}'s {prop.Key} is a colour written out, {value}"));
					}
					else if (value.Form == EUiValueForm.Number && lengths.Contains(prop.Key) && value.Number != 0)
					{
						findings.Add(Found(EUiFinding.NotThemeable, window, node, $"{Of(node)}'s {prop.Key} is a bare length, {value}"));
					}
				}
			}
		}
		return findings;
	}
}
