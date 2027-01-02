using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Check;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.UiCheck;

/// <summary>
/// The check's run (<c>docs/uicheck.md</c>; <c>uilanguage.md</c>, section 20.2): every declared window that did not fail at
/// load, under every theme and density the set declares, on every screen of the run and in every language measured, its
/// tree built, its boxes laid out and placed, and every rule of <see cref="CUiCheck"/> run on it - the very code the client
/// runs. Each finding goes to the report once, with the looks it was found under.
/// </summary>
internal sealed class CUiCheckRun
{
	/// <summary>How many of the widest capital a text that says nothing of its words is measured with (20.2).</summary>
	public const int SampleLength = 12;

	private readonly CUiCheckInputs _inputs;
	private readonly CUiCheckOptions _options;
	private readonly CUiCheckReport _report;
	private readonly CTypefaceMeasure _measure;

	public CUiCheckRun(CUiCheckInputs inputs, CUiCheckOptions options, CUiCheckReport report)
	{
		_inputs = inputs;
		_options = options;
		_report = report;
		_measure = new CTypefaceMeasure(token => inputs.Typefaces.For(token));
	}

	private CUiCheckFaces? _faces;

	private CUiSet Set => _inputs.Set;

	public void Run()
	{
		if (Set.IsEmpty)
		{
			return;
		}
		using CUiCheckFaces? faces = _options.Faces is { } path ? new CUiCheckFaces(path) : null;
		_faces = faces;
		List<CUiAxisContexts> axes = CUiAxisContexts.Of(Set);
		List<string> themes = Names(axes, "theme", _options.Themes);
		List<string> densities = Names(axes, "density", _options.Densities);
		var looks = new List<(CUiCheckContext Context, CUiLook Look)>();
		foreach (string theme in themes)
		{
			foreach (string density in densities)
			{
				var chosen = new Dictionary<string, string> { ["theme"] = theme, ["density"] = density };
				foreach (CUiCheckShape screen in _options.Shapes)
				{
					CUiCheckShape shape = screen with { LeastScale = Set.Canvas?.LeastScale ?? 0 };
					List<CUiCheckContext> contexts = _inputs.Words.Keys
						.Select(language => new CUiCheckContext(theme.Length > 0 ? theme : "-", density, shape, language)).ToList();
					// One look a shape, whatever the language: what it reports - when resolved, or when a window first uses a
					// token it has not - is the look's, said once and under its first language's context.
					CUiLook look = CUiLook.Resolve(Set, chosen, shape.CanvasWidth,
						message => _report.Add("report", "", "", 0, message, false, contexts[0]), scale: shape.PixelScale);
					if (density.Length > 0 && !look.Density.Equals(density, StringComparison.OrdinalIgnoreCase))
					{
						continue;                                 // never seen on a canvas so narrow, which has another by itself
					}
					foreach (CUiCheckContext context in contexts)
					{
						looks.Add((context, look));
						_report.Looks.Add(context);
					}
				}
			}
		}
		foreach (CUiWindow window in Set.Windows.Values.Concat(Set.Markers.Values.Select(marker => marker.Window)).Where(window => !window.Failed).OrderBy(window => window.File, StringComparer.Ordinal)
			.ThenBy(window => window.Line))
		{
			if (_options.Windows.Count > 0 && !_options.Windows.Contains(window.Name) && !_options.Windows.Contains(window.Window))
			{
				continue;
			}
			_report.Windows.Add((window.Name, window.File, window.Line));
			foreach ((CUiCheckContext context, CUiLook look) in looks)
			{
				// A theme may have a marker whole for itself, as it may a window (section 8.4).
				bool marks = Set.Markers.TryGetValue(window.Name, out CUiMarker? marker) && ReferenceEquals(marker.Window, window);
				Open(marks ? Set.FindMarker(window.Name, look.Themes) ?? window : Set.InTheme(window, look.Themes), context, look);
			}
		}
		foreach (string why in _inputs.Pictures.Missing.Values)
		{
			_report.Remarks.Add($"{why}: laid out as the size its keys give");
		}
		foreach ((string chosen, IUiCheckFace face) in _inputs.Typefaces.Made)
		{
			_report.Typefaces.Add($"{(chosen.Length > 0 ? chosen : "no font")}: {face.Name}");
		}
	}

	/// <summary>The contexts of an axis, in the order declared, those the run names alone; one nameless where it declares none.</summary>
	private static List<string> Names(List<CUiAxisContexts> axes, string axis, IReadOnlyCollection<string> wanted)
	{
		CUiAxisContexts? found = axes.FirstOrDefault(each => each.Name == axis);
		List<string> names = found?.Contexts.Values.Select(context => context.Name).ToList() ?? new List<string>();
		if (wanted.Count > 0)
		{
			names = names.Where(name => wanted.Contains(name, StringComparer.OrdinalIgnoreCase)).ToList();
		}
		return names.Count > 0 ? names : new List<string> { found?.Default ?? "" };
	}

	/// <summary>The parts of other windows that windows of one look measure from, each window laid out once; those being laid out now.</summary>
	private readonly Dictionary<(CUiLook, string), CUiCheckLaid> _others = new();
	private readonly HashSet<string> _laying = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Where a named part of another declared window stands under a look; null where there is none, or where the two measure from each other.</summary>
	private CUiRect? PartOf(string name, string part, CUiCheckContext context, CUiLook look)
	{
		if (!_others.TryGetValue((look, name), out CUiCheckLaid? other))
		{
			if (Set.FindWindow(name, null, look.Themes) is not { Failed: false } window || !_laying.Add(name))
			{
				return null;
			}
			other = _others[(look, name)] = Lay(window, context, look);
			_laying.Remove(name);
		}
		return other.Tree.Nodes.FirstOrDefault(node => node.Name.Equals(part, StringComparison.OrdinalIgnoreCase)) is { } found
			&& other.Builder.Boxes.TryGetValue(found.Id, out CUiBox? box) ? box.Rect : null;
	}

	/// <summary>One window under one look, and once more with each panel of it that <c>widens</c> made wide (<c>uilanguage.md</c>, section 10.4).</summary>
	private void Open(CUiWindow window, CUiCheckContext context, CUiLook look)
	{
		CUiCheckLaid made = Lay(window, context, look);
		Check(window, context, look, made, "");
		foreach (string panel in made.Tree.Nodes.Where(node => CUiWide.Widens(node) && made.Builder.Boxes.ContainsKey(node.Id)).Select(node => node.Name).Distinct().ToList())
		{
			Check(window, context, look, Lay(window, context, look, panel), panel);
		}
	}

	/// <summary>A window laid out, checked.</summary>
	/// <param name="wide">The panel of it that is wide; empty for none.</param>
	private void Check(CUiWindow window, CUiCheckContext context, CUiLook look, CUiCheckLaid made, string wide)
	{
		(CUiTree tree, CUiBox root, CUiLayoutBuilder builder, CUiConditionSet conditions, CGuiWindowType? type) =
			(made.Tree, made.Root, made.Builder, made.Conditions, made.Type);
		CUiCheckShape shape = context.Shape;
		var laid = new CUiLaidWindow(tree, root, builder.Styles, shape.PixelScale);
		if (wide.Length == 0)
		{
			_faces?.Write($"{context.Theme}/{context.Density}/{shape.CanvasWidth:0}x{shape.CanvasHeight:0}/{context.Language}", tree, root, builder.Styles, look, conditions, _inputs.Pictures);
		}
		CUiHits hits = CUiHits.Build(tree, root, builder.Styles, look, grip: window.Props.Text("grip"));
		var findings = new List<CUiFinding>();
		if (type is not null && wide.Length == 0)
		{
			findings.AddRange(CUiCheck.Elements(laid, type.Children.Select(child => child.Name).Where(name => name.Length > 0)
				.Concat(Set.PutIn.Where(put => put.StartsWith(window.Window + "/", StringComparison.OrdinalIgnoreCase))
					.Select(put => put[(window.Window.Length + 1)..])).ToList()));
		}
		findings.AddRange(CUiCheck.Fits(laid, made.Guessed, anyHeight: made.Screen is null));
		findings.AddRange(CUiCheck.Outside(laid, made.Screen, node => CUiBindingEval.Turn(node, node.EffectiveProps(conditions), null, look)));
		findings.AddRange(CUiCheck.Overlaps(laid, hits));
		// The least size of words is the screen's; of what is pressed it is the interface's, at the scale the player gave it.
		findings.AddRange(CUiCheck.Sizes(laid, hits, look.Number("least_text", 11), look.Number("least_hit", CUiCheck.LeastHit) * shape.InterfaceScale));
		findings.AddRange(CUiCheck.ScreenInGroups(laid, Set));
		// Where the engine puts an element is where layout put its box (section 5's CUiBuilder): set beside where its
		// drawn shape takes the pointer, a style's lift, scale or turn moving it.
		var taken = laid.Boxes.Values.Where(box => tree.Nodes[box.Node].IsElement).ToDictionary(box => box.Node, box => box.Rect);
		findings.AddRange(CUiCheck.HitsDrawn(laid, hits, taken));
		findings.AddRange(CUiCheck.Themeable(laid));
		if (_options.Contrast > 0)
		{
			foreach (string state in new[] { "", "hover", "chosen" })
			{
				findings.AddRange(Contrast(state));
			}
		}
		foreach (CUiFinding finding in findings)
		{
			_report.Add(Kind(finding.Kind), window.Name, finding.File, finding.Line, wide.Length == 0 ? finding.Message : $"{finding.Message}, with {wide} made wide", finding.IsNote, context);
		}

		// Every node in a state at once, as a pointer or a choice has the whole of a row lit.
		List<CUiFinding> Contrast(string state)
		{
			var styles = builder.Styles;
			if (state.Length > 0)
			{
				var sheet = new CUiStyleSheet(look);
				var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { state };
				styles = laid.Boxes.Values.ToDictionary(box => box.Node, box => sheet.Compute(tree.Nodes[box.Node].EffectiveProps(conditions, states).Text("style"), states,
					conditions, tree.Nodes[box.Node]));
			}
			var drawn = new OpenHOI3.Interface.Ui.Draw.CUiDrawListBuilder(tree, root, styles, look) { Pictures = _inputs.Pictures, Conditions = conditions };
			return CUiContrast.Read(tree, drawn.Build(), look, _options.Contrast, state);
		}
	}

	/// <summary>One window under one look, built and laid out where it stands.</summary>
	private CUiCheckLaid Lay(CUiWindow window, CUiCheckContext context, CUiLook look, string wide = "")
	{
		CUiCheckShape shape = context.Shape;
		var screen = new CUiRect(0, 0, shape.CanvasWidth, shape.CanvasHeight);
		CLocalisation? words = _inputs.Words.GetValueOrDefault(context.Language);
		var conditions = new CUiConditionSet(look, shape.CanvasWidth);
		if (wide.Length > 0)
		{
			conditions.Facts["wide"] = wide;
		}
		void Problem(string message) => _report.Add("report", window.Name, "", 0, message, false, context);

		CGuiWindowType? type = _inputs.Gui is null ? null : CUiElementCheck.TypeOf(_inputs.Gui, window);
		// What holds a row or a window put in another says where it stands: it is laid out by itself, at the corner.
		// A marker stands on the map, which has no edges to be cut at: in the middle.
		bool standsInAnother = window.Props.Has("sample_width") || (type is not null && !window.IsMarker && !window.Props.Has("place") && _inputs.Gui?.FindWindow(type.Name) != type);
		CUiRect host = window.IsMarker ? new CUiRect(screen.CentreX, screen.CentreY, 0, 0) : window.Props.Has("sample_width") ? new CUiRect(0, 0, 0, 0) : Host(type, screen);
		var anchors = new CUiCheckAnchors(screen, host, (name, part) => PartOf(name, part, context, look));
		CUiTree tree = CUiTreeBuilder.Build(Set, window, conditions, Problem, look);
		var guessed = new HashSet<int>();
		CUiLayoutBuilder? builder = null;
		builder = new CUiLayoutBuilder(new CUiStyleSheet(look), conditions)
		{
			Wide = CUiWide.Find(tree.Nodes.Where(CUiWide.Widens), wide) is { } panel ? new CUiWide(panel) { Covers = true } : null,
			Pictures = _inputs.Pictures,
			Anchors = anchors,
			Words = node =>
			{
				string? said = Words(node, conditions, words, builder!, type, tree, look, out bool guess);
				if (guess)
				{
					guessed.Add(node.Id);
				}
				return said;
			},
			Declared = node => Declared(node, type, tree),
		};
		CUiBox root = builder.Build(tree);
		// An element whose style names no typeface is written in its .gui declaration's font (11.1).
		foreach (CUiBox box in builder.Boxes.Values.Where(box => box.Text is not null))
		{
			string gui = GuiFont(tree.Nodes[box.Node], type, tree);
			if (box.TextStyle.Font.IsShipped && gui.Length > 0)
			{
				box.TextStyle = box.TextStyle with { Font = new CUiFontToken("", "", gui) };
			}
		}
		// A row, or a window its screen puts in another, is as wide as what holds it gives it, which only it can say here.
		if (window.Props.Get("sample_width") is { } sampleWidth)
		{
			root.Width = CUiLength.Units(look.NumberOf(sampleWidth));
		}
		var options = new CUiLayoutOptions(_measure)
		{
			Scale = shape.PixelScale,
			LeastText = look.Number("least_text", 11),
		};
		CUiProps? placing = window.Props.Get("place")?.Block;
		// A window that is the screen, whatever its file's size, is laid out to it.
		bool full = type?.FullScreen == true && placing is null;
		CUiRect place = CUiWindowPlace.Lay(root, options, screen, full || CUiWindowPlace.SizesHeight(placing),
			() => full ? screen : CUiWindowPlace.Rect(placing, look, anchors, host, (root.W, root.H)));
		double height = place.H;
		if (standsInAnother && type is not null && !window.Props.Has("height") && root.Children.All(child => child.Height.Kind == EUiLength.Fill))
		{
			height = Math.Max(height, type.Size.Y);     // it fills what holds it, down too: as high as the .gui file has it
			root.Height = CUiLength.Units(height);
		}
		CUiLayout.Run(root, options, place.W, height, place.X, place.Y);

		return new CUiCheckLaid(tree, root, builder, conditions, type, guessed, standsInAnother ? null : screen);
	}

	/// <summary>A kind of the check's in words, as the tool prints it.</summary>
	public static string Kind(EUiFinding kind) => kind switch
	{
		EUiFinding.Missing => "missing",
		EUiFinding.LeftOut => "left out",
		EUiFinding.DoesNotFit => "does not fit",
		EUiFinding.Close => "close",
		EUiFinding.CutOff => "cut off",
		EUiFinding.TooSmall => "too small",
		EUiFinding.Overlap => "overlap",
		EUiFinding.BlurInGroup => "blur in a group",
		EUiFinding.HitNotDrawn => "hit not drawn",
		EUiFinding.NotThemeable => "not themeable",
		EUiFinding.NoSample => "no sample",
		EUiFinding.HardToRead => "hard to read",
		_ => kind.ToString().ToLowerInvariant(),
	};

	/// <summary>Where a window's <c>.gui</c> declaration puts it on the screen: its position from its orientation's point, its size.</summary>
	private CUiRect Host(CGuiWindowType? type, CUiRect screen)
	{
		if (type is null)
		{
			return new CUiRect(0, 0, 0, 0);
		}
		bool top = _inputs.Gui?.FindWindow(type.Name) == type;
		(float x, float y) = top ? CGuiLayout.UpperLeft(type, (float)screen.W, (float)screen.H) : (0f, 0f);
		return new CUiRect(x, y, type.Size.X, type.Size.Y);
	}

	/// <summary>The <c>.gui</c> window a node's elements are of: the window checked, or one inside it a node is inside.</summary>
	private CGuiWindowType? GuiWindow(string name, CGuiWindowType? type)
	{
		if (type is null || type.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
		{
			return type;
		}
		return Inside(type, name) ?? _inputs.Gui?.FindWindow(name);

		static CGuiWindowType? Inside(CGuiWindowType parent, string name)
		{
			foreach (CGuiWindowType child in parent.Children.OfType<CGuiWindowType>())
			{
				if (child.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
				{
					return child;
				}
				if (Inside(child, name) is { } deeper)
				{
					return deeper;
				}
			}
			return null;
		}
	}

	private CGuiType? Element(CUiTreeNode node, CGuiWindowType? type, CUiTree tree) =>
		node.IsElement && node.Name.Length > 0 ? GuiWindow(node.Window.Length > 0 ? node.Window : tree.Window, type)?.Find<CGuiType>(node.Name) : null;

	private string GuiFont(CUiTreeNode node, CGuiWindowType? type, CUiTree tree) => Element(node, type, tree) switch
	{
		CGuiTextBoxType text => text.Font,
		CGuiButtonType button => button.Font,
		_ => "",
	};

	/// <summary>
	/// What a node is measured writing (20.2): its <c>sample</c>; its <c>text</c>, the bindings in it written out as far as
	/// they are known here (<see cref="CUiCheckSources"/>); an element's own words (<see cref="Own"/>).
	/// </summary>
	/// <param name="guess">Whether some of it is only known to a running game, and a guess.</param>
	private string? Words(CUiTreeNode node, IUiConditions conditions, CLocalisation? words, CUiLayoutBuilder builder,
		CGuiWindowType? type, CUiTree tree, CUiLook look, out bool guess)
	{
		guess = false;
		CUiProps props = node.EffectiveProps(conditions);
		string Localised(string key) => words?.Find(key) ?? key;
		if (props.Get("sample")?.Text is { Length: > 0 } sample)
		{
			return Localised(sample);
		}
		if (props.Get("text") is not { Form: EUiValueForm.Text or EUiValueForm.Binding } text)
		{
			return Own(node, conditions, words, builder, type, tree, out guess);
		}
		if (text.Text.Length == 0)
		{
			return null;                                    // an empty one takes the .gui file's words away
		}
		if (!text.Text.Contains('['))
		{
			return Localised(text.Text);
		}
		var sources = new CUiCheckSources(key => words?.Find(key), name =>
		{
			CUiTreeNode? named = tree.Nodes.FirstOrDefault(other => other.IsElement && other.Window == node.Window && other.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
				?? tree.Nodes.FirstOrDefault(other => other.IsElement && other.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
			string? said = named is null ? null : Own(named, conditions, words, builder, type, tree, out bool unknown) is { } own && !unknown ? own : null;
			return said ?? (GuiWindow(node.Window.Length > 0 ? node.Window : tree.Window, type)?.Find<CGuiType>(name) is { } element && Declared(element) is { Length: > 0 } written
				? Localised(written) : null);
		});
		string bound = Localised(CUiBindingEval.Text(text.Text, sources, look));
		guess = sources.Guessed;
		return bound;
	}

	/// <summary>The words an element's <c>.gui</c> declaration gives it; empty for none.</summary>
	private static string Declared(CGuiType? element) => element switch
	{
		CGuiTextBoxType box => box.Text,
		CGuiButtonType { Text: not CGuiButtonType.NoTextPlaceholder } button => button.Text,
		_ => "",
	};

	/// <summary>
	/// An element's words by themselves: its <c>sample</c>, or its <c>.gui</c> declaration's text, each the language's words where the
	/// key is one and as written where not - and where none, a <c>text</c>, which its screen fills, is measured by a guess, as
	/// twelve of its typeface's widest capital.
	/// </summary>
	private string? Own(CUiTreeNode node, IUiConditions conditions, CLocalisation? words, CUiLayoutBuilder builder, CGuiWindowType? type, CUiTree tree, out bool guess)
	{
		guess = false;
		string said = node.EffectiveProps(conditions).Get("sample")?.Text is { Length: > 0 } sample ? sample : Declared(Element(node, type, tree));
		if (said.Length > 0)
		{
			return words?.Find(said) ?? said;
		}
		// A button that says nothing draws its picture; a text a screen fills is measured with a sample.
		if (!node.IsElement || node.Kind.Name != "text")
		{
			return null;
		}
		guess = true;
		CUiFontToken font = builder.Styles.TryGetValue(node.Id, out CUiComputedStyle? style) ? style.Text.Font : CUiFontToken.Shipped;
		IUiCheckFace face = _inputs.Typefaces.For(font, GuiFont(node, type, tree));
		char widest = 'A';
		for (char capital = 'B'; capital <= 'Z'; capital++)
		{
			widest = face.Advance(capital) > face.Advance(widest) ? capital : widest;
		}
		return new string(widest, SampleLength);
	}

	/// <summary>Where an element's <c>.gui</c> declaration puts it in its parent's inner rectangle, for a <c>free</c> child that says no place.</summary>
	private CUiRect? Declared(CUiTreeNode node, CGuiWindowType? type, CUiTree tree)
	{
		CGuiType? element = Element(node, type, tree);
		CGuiWindowType? parent = GuiWindow(node.Window.Length > 0 ? node.Window : tree.Window, type);
		if (element is null || parent is null)
		{
			return null;
		}
		(float x, float y) = CGuiLayout.UpperLeft(element, parent.Size.X, parent.Size.Y);
		(double w, double h) = element switch
		{
			CGuiWindowType window => (window.Size.X, window.Size.Y),
			CGuiButtonType { Size: { X: > 0 } size } => (size.X, size.Y),
			CGuiButtonType button => Sprite(button.Sprite),
			CGuiIconType icon => Sprite(icon.Sprite) is var (sw, sh) ? (sw * icon.Scale, sh * icon.Scale) : (0, 0),
			CGuiTextBoxType text => (text.MaxWidth, text.MaxHeight),
			CGuiListBoxType list => (list.Size.X, list.Size.Y),
			CGuiOverlappingBoxType box => (box.Size.X, box.Size.Y),
			CGuiScrollbarType bar => (bar.Size.X, bar.Size.Y),
			CGuiOtherType other => (other.Size.X, other.Size.Y),
			_ => (0, 0),
		};
		return new CUiRect(x, y, w, h);
	}

	private (double, double) Sprite(string sprite) =>
		_inputs.Pictures.TryGet(sprite, out double w, out double h, out int frames) ? (w / Math.Max(1, frames), h) : (0, 0);
}
