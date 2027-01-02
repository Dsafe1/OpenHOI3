using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Interface.Ui.Styles;

/// <summary>
/// Computes a node's style (<c>docs/mechanics/uilanguage.md</c>, section 9) under one look. **A style by name** is the
/// chosen theme's, nearest first along its chain, before the top level's (8.2); a <c>parent</c> of its own name is the
/// next of that name behind it. **The order keys are laid in, the later standing before the earlier**:
/// <list type="number">
/// <item>the style's chain, its root first: its keys, its layers merged by name (a new name added, a known one's keys
/// laid over), its <c>text</c> key by key;</item>
/// <item>the node's own keys: its <c>layers</c>' keys, by their names, its words' keys, <c>opacity</c>, <c>pad</c>, <c>snap</c>, <c>change</c>;</item>
/// <item>every <c>when</c> of the chain that holds, in the order written;</item>
/// <item>every state the node is in, in the order its block first stands along the chain, each state's blocks of the
/// whole chain merged root first - and <c>disabled</c> after all.</item>
/// </list>
/// So a hover still lights a node that set its own colour, and a child style's <c>hover</c> changes its parent's
/// hover where it stood. A state's layer <c>kind = none</c> takes the layer away. **The keys of several meanings**
/// (<c>uilanguagenotes.md</c>, *Found while building stage 0*) are read so: on a node that writes words (its kind takes <c>as</c>),
/// <c>align</c> is its words' - <c>start</c> and <c>end</c> as left and right - and on any other it is layout's; a
/// <c>size</c> that is one figure is the words', a pair a <c>free</c> child's box; <c>fit</c> by its word, the words'
/// and the picture's being apart.
/// </summary>
public sealed class CUiStyleSheet
{
	private static readonly HashSet<string> TextWords = new(StringComparer.OrdinalIgnoreCase)
		{ "shrink", "ellipsis", "wrap", "clip", "overflow" };

	/// <summary>A node's own keys that are a style's.</summary>
	private static readonly HashSet<string> NodeStyleKeys = new(StringComparer.OrdinalIgnoreCase)
		{ "opacity", "snap", "moving", "pad", "change" };

	private readonly Dictionary<string, List<CUiStyle>> _chains;

	/// <param name="chains">The chains found under this look, kept by whoever makes many sheets of one look; its own where none.</param>
	public CUiStyleSheet(CUiLook look, IUiSources? sources = null, Dictionary<string, List<CUiStyle>>? chains = null)
	{
		Look = _plain = look;
		Sources = sources;
		_from = sources;
		_chains = chains ?? new Dictionary<string, List<CUiStyle>>(StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>The look computed with: the one it was made for, or, while a node's style is computed, that on the ground the node stands on.</summary>
	public CUiLook Look { get; private set; }

	private readonly CUiLook _plain;

	public IUiSources? Sources { get; }

	/// <summary>The sources as the node being computed reads them: from inside the window its declaration belongs to.</summary>
	private IUiSources? _from;

	private CUiTreeNode? _node;

	private CUiSet Set => Look.Set;

	/// <summary>Every style of a name, nearest the chosen theme first, the top level's last.</summary>
	private List<CUiStyle> Candidates(string name)
	{
		var found = new List<CUiStyle>();
		foreach (CUiAxisContext context in Look.Chain("theme").Reverse())
		{
			if (context.Declaration is CUiTheme theme)
			{
				found.AddRange(theme.Styles.Where(style => style.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
			}
		}
		if (Set.Styles.TryGetValue(name, out CUiStyle? top))
		{
			found.Add(top);
		}
		return found;
	}

	/// <summary>Whether a style has the name under the theme in force; nothing is reported where none has.</summary>
	public bool Has(string name) => Candidates(name).Count > 0;

	/// <summary>A style's chain, its root first; empty, and reported once, where no style has the name.</summary>
	public IReadOnlyList<CUiStyle> Chain(string name)
	{
		if (_chains.TryGetValue(name, out List<CUiStyle>? known))
		{
			return known;
		}
		var chain = new List<CUiStyle>();
		List<CUiStyle> candidates = Candidates(name);
		if (candidates.Count == 0)
		{
			Look.Report($"style:{name}", $"no style is called {name} under theme {Look.Theme}; the node is drawn with none");
		}
		CUiStyle? at = candidates.FirstOrDefault();
		while (at is not null && !chain.Contains(at))
		{
			chain.Add(at);
			if (at.ParentCut || at.Parent.Length == 0)
			{
				break;
			}
			List<CUiStyle> next = Candidates(at.Parent);
			at = at.Parent.Equals(at.Name, StringComparison.OrdinalIgnoreCase)
				? next.SkipWhile(style => style != at).Skip(1).FirstOrDefault()
				: next.FirstOrDefault();
		}
		chain.Reverse();
		_chains[name] = chain;
		return chain;
	}

	/// <summary>The ground a style begins, its own or the nearest of its chain that says; empty for none.</summary>
	public string GroundOf(string style)
	{
		return Chain(style).Reverse().Select(one => one.Props.Text("ground")).FirstOrDefault(ground => ground.Length > 0) ?? "";
	}

	/// <summary>A node's face in a set of states; its style's alone where no node is given.</summary>
	public CUiComputedStyle Compute(string? styleName, IReadOnlySet<string>? states = null, IUiConditions? conditions = null,
		CUiTreeNode? node = null)
	{
		if (!_plain.HasGrounds)
		{
			return Computed(styleName, states, conditions, node);
		}
		// What the node names stands before its style's, and that before what it stands on.
		string named = node?.Props.Text("stands_on") ?? "";
		string begun = named.Length > 0 || string.IsNullOrEmpty(styleName) ? named : GroundOf(styleName);
		Look = _plain.On(begun.Length > 0 ? begun : node?.Ground ?? "");
		CUiComputedStyle computed = Computed(styleName, states, conditions, node);
		Look = _plain;
		return computed;
	}

	private CUiComputedStyle Computed(string? styleName, IReadOnlySet<string>? states, IUiConditions? conditions, CUiTreeNode? node)
	{
		states ??= CUiTreeNode.EmptyStates;
		_node = node;
		_from = node is { Window.Length: > 0 } ? Sources?.Within(node.Window) : Sources;
		IReadOnlyList<CUiStyle> chain = string.IsNullOrEmpty(styleName) ? Array.Empty<CUiStyle>() : Chain(styleName);
		var merge = new Merge();
		foreach (CUiStyle style in chain)
		{
			merge.Base(style, Set.Registry);
		}
		if (node is not null)
		{
			merge.Node(node.EffectiveProps(conditions, states), node.Kind.Schema.Find("as")?.Types.Any(type => type.Type == EUiType.TextStyle) == true);
		}
		IUiConditions? asked = conditions is null ? null : new CUiNodeConditions(conditions, states, node?.Name ?? "", node?.Window ?? "");
		if (asked is not null)
		{
			foreach (CUiStyle style in chain)
			{
				foreach (CUiWhen when in style.Whens.Where(when => CUiConditionEval.Holds(when, asked, Look)))
				{
					merge.Block(when.Sets, $"style {style.Name}, when");
				}
			}
		}
		var order = new List<string>();
		var blocks = new Dictionary<string, List<(CUiProps, string)>>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiStyle style in chain)
		{
			foreach (CUiStateBlock block in style.States)
			{
				if (!blocks.TryGetValue(block.State, out var list))
				{
					list = new List<(CUiProps, string)>();
					blocks[block.State] = list;
					order.Add(block.State);
				}
				list.Add((block.Props, $"style {style.Name}, {block.State}"));
			}
		}
		foreach (string state in order.Where(state => !state.Equals("disabled", StringComparison.OrdinalIgnoreCase))
			.Append("disabled").Where(states.Contains))
		{
			bool pointed = Look.Still && Pointed.Contains(state);
			foreach ((CUiProps props, string from) in blocks.GetValueOrDefault(state) ?? new List<(CUiProps, string)>())
			{
				merge.Block(pointed ? new CUiProps(props.All.Where(prop => !Moving.Contains(prop.Key)).ToList()) : props, from);
			}
		}
		return Typed(styleName ?? "", merge);
	}

	/// <summary>The pointer's own states, and what a state does that moves the node: under a look where nothing moves the one leaves the other out (section 14.2).</summary>
	private static readonly HashSet<string> Pointed = new(StringComparer.OrdinalIgnoreCase) { "hover", "held" },
		Moving = new(StringComparer.OrdinalIgnoreCase) { "lift", "shift", "scale", "raise" };

	// ---- merging ---------------------------------------------------------------------------------------------------

	private sealed class LayerState
	{
		public LayerState(string name, string kind)
		{
			Name = name;
			Kind = kind;
		}

		public string Name { get; }

		public string Kind { get; set; }

		public Dictionary<string, CUiValue> Keys { get; } = new(StringComparer.OrdinalIgnoreCase);
	}

	private sealed class Merge
	{
		public Dictionary<string, CUiValue> Keys { get; } = new(StringComparer.OrdinalIgnoreCase);

		public Dictionary<string, string> From { get; } = new(StringComparer.OrdinalIgnoreCase);

		public Dictionary<string, CUiValue> Text { get; } = new(StringComparer.OrdinalIgnoreCase);

		public List<LayerState> Layers { get; } = new();

		public void Base(CUiStyle style, CUiRegistry registry)
		{
			string from = $"style {style.Name}";
			foreach (CUiProp prop in style.Props.All)
			{
				switch (prop.Key)
				{
					case "name":
					case "parent":
					case "ground":
					case "when":
					case "state":
						break;
					case "layers":
						foreach (CUiLayer layer in style.Layers)
						{
							Layer(layer.Name, layer.Props, from);
						}
						break;
					case "text":
						TextKeys(prop.Value.Block, from);
						break;
					default:
						if (!registry.States.ContainsKey(prop.Key))
						{
							Set(prop.Key, prop.Value, from);
						}
						break;
				}
			}
		}

		/// <summary>A state's or a when's block: its layers by their names, its text key by key, the rest key by key.</summary>
		public void Block(CUiProps props, string from)
		{
			foreach (CUiProp prop in props.All)
			{
				if (prop.Key is "name" or "when")
				{
					continue;
				}
				if (prop.Key == "text")
				{
					TextKeys(prop.Value.Block, from);
				}
				else if (prop.Value.Block is { } block && Layers.Any(layer => layer.Name.Equals(prop.Key, StringComparison.OrdinalIgnoreCase)))
				{
					Layer(prop.Key, block, from);
				}
				else
				{
					Set(prop.Key, prop.Value, from);
				}
			}
		}

		public void Node(CUiProps props, bool writesWords)
		{
			foreach (CUiProp prop in props.All)
			{
				string key = prop.Key;
				CUiValue value = prop.Value;
				if (NodeStyleKeys.Contains(key))
				{
					Set(key, value, "node");
				}
				else if (key == "layers")
				{
					foreach (CUiProp layer in value.Block?.All ?? CUiProps.Empty.All)
					{
						if (layer.Value.Block is { } keys)
						{
							Layer(layer.Key, keys, "node");
						}
					}
				}
				else if (key == "size" && value.Form != EUiValueForm.List)
				{
					Text[key] = value;
				}
				else if (key == "fit" && TextWords.Contains(value.Text))
				{
					Text[key] = value;
				}
				else if (key == "align" && writesWords)
				{
					Text[key] = value;
				}
				else if (writesWords && key is "as" or "colour" or "valign" or "spacing" or "leading" or "case" or "lines" or "least" or "step"
					or "codes" or "figures" or "number" or "text_columns" or "text_gap" or "text_pairs" or "text_pictures")
				{
					Text[key] = value;
				}
			}
		}

		private void Set(string key, CUiValue value, string from)
		{
			Keys[key] = value;
			From[key] = from;
		}

		private void TextKeys(CUiProps? block, string from)
		{
			foreach (CUiProp prop in block?.All ?? CUiProps.Empty.All)
			{
				Text[prop.Key] = prop.Value;
				From["text." + prop.Key] = from;
			}
		}

		private void Layer(string name, CUiProps props, string from)
		{
			LayerState? layer = Layers.FirstOrDefault(known => known.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
			string kind = props.Text("kind");
			if (layer is null)
			{
				if (kind.Length == 0)
				{
					return;                                 // a state naming a layer the style has not: reported at load
				}
				layer = new LayerState(name, kind);
				Layers.Add(layer);
			}
			else if (kind.Length > 0)
			{
				layer.Kind = kind;
			}
			foreach (CUiProp prop in props.All.Where(prop => prop.Key != "kind"))
			{
				layer.Keys[prop.Key] = prop.Value;
			}
			From["layer." + name] = from;
		}
	}

	// ---- typing ----------------------------------------------------------------------------------------------------

	private CUiComputedStyle Typed(string name, Merge merge)
	{
		var layers = merge.Layers.Where(layer => layer.Kind != "none").Select(Layer).ToList();
		CUiProps? change = merge.Keys.GetValueOrDefault("change")?.Block;
		return new CUiComputedStyle
		{
			Name = name,
			Shape = Shape(merge.Keys.GetValueOrDefault("shape")?.Block),
			Layers = layers,
			Text = Text(merge.Text, change),
			Pad = merge.Keys.TryGetValue("pad", out CUiValue? pad) ? Edges(pad) : null,
			Lift = Figure(merge.Keys.GetValueOrDefault("lift"), 0),
			Raise = Math.Clamp(Figure(merge.Keys.GetValueOrDefault("raise"), 0), 0, 1),
			Shift = merge.Keys.GetValueOrDefault("shift") is { Items.Count: 2 } shift ? (Look.NumberOf(shift.Items[0]), Look.NumberOf(shift.Items[1])) : (0, 0),
			Opacity = Math.Clamp(Figure(merge.Keys.GetValueOrDefault("opacity"), 1), 0, 1),
			Scale = Figure(merge.Keys.GetValueOrDefault("scale"), 1),
			Transition = merge.Keys.TryGetValue("transition", out CUiValue? transition) ? Look.MotionOf(transition) : CUiMotionSpec.Instant,
			Sounds = Sounds(merge.Keys.GetValueOrDefault("sound")?.Block),
			Change = change,
			Snap = Snap(merge.Keys.GetValueOrDefault("snap")),
			MovingSnapped = merge.Keys.GetValueOrDefault("moving")?.Text == "snapped",
			From = merge.From,
		};
	}

	private double Figure(CUiValue? value, double fallback)
	{
		if (value is null)
		{
			return fallback;
		}
		if (value.Form == EUiValueForm.Binding)
		{
			return _from is null ? fallback : CUiBindingEval.Number(value, _from, Look) ?? fallback;
		}
		return Look.NumberOf(value);
	}

	/// <summary>A colour as written, a binding's through the sources where there are any.</summary>
	public CUiRgba Colour(CUiValue value)
	{
		if (value.Form == EUiValueForm.Binding)
		{
			return _from is null ? CUiRgba.Clear : CUiBindingEval.Colour(value, _from, Look) ?? CUiRgba.Clear;
		}
		return Look.ColourOf(value);
	}

	public CUiEdges Edges(CUiValue value)
	{
		CUiValue[]? four = value.Edges();
		if (four is null)
		{
			return CUiEdges.None;
		}
		return new CUiEdges(Look.NumberOf(four[0]), Look.NumberOf(four[1]), Look.NumberOf(four[2]), Look.NumberOf(four[3]));
	}

	private static EUiSnap? Snap(CUiValue? value) => value?.Text switch
	{
		"pixel" => EUiSnap.Pixel,
		"unit" => EUiSnap.Unit,
		"none" => EUiSnap.None,
		_ => null,
	};

	private CUiShape Shape(CUiProps? shape)
	{
		if (shape is null)
		{
			return CUiShape.Rectangle;
		}
		double[] cut = Corners(shape.Get("cut"));
		double[] round = Corners(shape.Get("round"));
		return new CUiShape
		{
			CutUpperLeft = cut[0], CutUpperRight = cut[1], CutLowerRight = cut[2], CutLowerLeft = cut[3],
			RoundUpperLeft = round[0], RoundUpperRight = round[1], RoundLowerRight = round[2], RoundLowerLeft = round[3],
			Slant = Figure(shape.Get("slant"), 0),
			NotchLeft = Figure(shape.Get("notch")?.Block?.Get("left"), 0), NotchRight = Figure(shape.Get("notch")?.Block?.Get("right"), 0),
		};

		double[] Corners(CUiValue? value)
		{
			if (value is null)
			{
				return new double[4];
			}
			if (value.Block is not { } corners)
			{
				double all = Look.NumberOf(value);
				return new[] { all, all, all, all };
			}
			return new[] { "upper_left", "upper_right", "lower_right", "lower_left" }
				.Select(corner => corners.Get(corner) is { } given ? Look.NumberOf(given) : 0).ToArray();
		}
	}

	private IReadOnlyDictionary<string, string> Sounds(CUiProps? block)
	{
		var sounds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiProp prop in block?.All ?? CUiProps.Empty.All)
		{
			sounds[prop.Key] = prop.Key is "once" or "volume" ? Look.NumberOf(prop.Value).ToString(System.Globalization.CultureInfo.InvariantCulture)
				: Look.SoundOf(prop.Value);
		}
		return sounds;
	}

	private CUiComputedLayer Layer(LayerState layer)
	{
		var keys = layer.Keys;
		CUiValue? Key(string name) => keys.GetValueOrDefault(name);
		var parameters = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
		var known = Set.Registry.LayerKinds.TryGetValue(layer.Kind, out var variant) ? variant.Schema : null;
		foreach ((string key, CUiValue value) in keys)
		{
			if (known?.Find(key) is null && Set.Registry.LayerSchema.Find(key) is null && keys.ContainsKey("material"))
			{
				parameters[key] = value.Form is EUiValueForm.Colour || value.Token?.Group == "colour"
					|| (value.Form == EUiValueForm.Expression && value.Text.Contains('#'))
					? Look.ColourOf(value) : Figure(value, 0);         // bound to a fact or an element, a figure
			}
		}
		(double, double) Pair(CUiValue? value, (double, double) fallback) =>
			value is { Items.Count: 2 } pair ? (Look.NumberOf(pair.Items[0]), Look.NumberOf(pair.Items[1])) : fallback;
		CUiValue? length = Key("length");
		CUiProps? gradient = Key("gradient")?.Block;
		return new CUiComputedLayer(layer.Name, layer.Kind)
		{
			Colour = Key("colour") is { } colour ? Colour(colour) : CUiRgba.Clear,
			Gradient = gradient is null ? null : (
				gradient.Get("from") is { } from ? Colour(from) : CUiRgba.Clear,
				gradient.Get("to") is { } to ? Colour(to) : CUiRgba.Clear,
				gradient.Get("angle") is { } angle ? Look.NumberOf(angle) : 180),
			Side = Key("side")?.Text ?? (layer.Kind == "bar" ? "left" : "all"),
			Width = Key("width") is { } width ? Look.NumberOf(width) : layer.Kind == "bar" ? 2 : 1,
			Inset = Figure(Key("inset"), 0),
			Ends = Key("ends") is { } ends ? Look.NumberOf(ends) : null,
			Length = length is null ? null : length.Form == EUiValueForm.Percent ? length.Number / 100 : Look.NumberOf(length),
			LengthIsShare = length?.Form == EUiValueForm.Percent,
			Offset = Pair(Key("offset"), (0, 0)),
			Blur = Figure(Key("blur"), 0),
			Spread = Figure(Key("spread"), 0),
			Inner = Key("inner")?.IsTrue == true,
			Reach = Figure(Key("reach"), 0),
			Sprite = Key("sprite") is { Form: EUiValueForm.Binding } bound && _from is not null
				? CUiBindingEval.Text(bound.Text, _from, Look) : Key("flag_of") is { } flagged ? Draw.CUiOwnPicture.Flag(flagged.Text, _node?.Window ?? "") : Key("sprite")?.Text ?? "",
			File = Key("file") is { } file ? file.Text.Contains('[') && _from is not null ? CUiBindingEval.Text(file.Text, _from, Look) : file.Text : "",
			Own = Key("source")?.Text == "own",
			Frame = (int)Figure(Key("frame"), Key("source")?.Text == "own" ? 0 : 1), Frames = (int)Figure(Key("frames"), 0),
			Fit = Key("fit")?.Text ?? "stretch",
			At = Pair(Key("at"), (0.5, 0.5)),
			Crop = CUiCrop.Of(Key("crop"), Look),
			Pad = Key("pad")?.Edges() is { } pad ? (Look.NumberOf(pad[0]), Look.NumberOf(pad[1]), Look.NumberOf(pad[2]), Look.NumberOf(pad[3])) : null,
			Tint = Key("tint") is { } tint ? Colour(tint) : null,
			Tint2 = Key("tint2") is { } tint2 ? Colour(tint2) : null,
			Material = Key("material")?.Text ?? "",
			Params = parameters,
			Blend = Key("blend")?.Text ?? "mix",
			Alpha = Math.Clamp(Figure(Key("alpha"), 1), 0, 1),
			Snap = Snap(Key("snap")),
		};
	}

	private CUiTextStyle Text(Dictionary<string, CUiValue> written, CUiProps? change)
	{
		var keys = new Dictionary<string, CUiValue>(StringComparer.OrdinalIgnoreCase);
		if (written.TryGetValue("as", out CUiValue? style) && style.Token is { Group: "text" } token)
		{
			foreach ((string key, CUiValue value) in Look.Text(token.Name))
			{
				keys[key] = value;
			}
		}
		foreach ((string key, CUiValue value) in written.Where(pair => pair.Key != "as"))
		{
			keys[key] = value;
		}
		CUiValue? Key(string name) => keys.GetValueOrDefault(name);
		string? figures = Key("figures")?.Text;
		bool rolls = change is not null && ChangeKinds(change).Any(kind => kind is "roll" or "count");
		return new CUiTextStyle
		{
			Ground = Look.Ground,
			Font = Key("font") is { } font ? Look.Font(font.Text) : CUiFontToken.Shipped,
			Size = Key("size") is { } size ? Look.NumberOf(size) : CUiLook.MissingLength,
			Colour = Key("colour") is { } colour ? Colour(colour) : CUiRgba.White,
			Align = Key("align")?.Text switch
			{
				"centre" => EUiTextAlign.Centre,
				"right" or "end" => EUiTextAlign.Right,
				_ => EUiTextAlign.Left,
			},
			Valign = Key("valign")?.Text switch
			{
				"top" => EUiTextValign.Top,
				"bottom" => EUiTextValign.Bottom,
				_ => EUiTextValign.Centre,
			},
			Spacing = Figure(Key("spacing"), 0),
			Leading = Figure(Key("leading"), 0),
			Upper = Key("case")?.Text == "upper",
			Columns = Math.Max(1, (int)Figure(Key("text_columns"), 1)),
			ColumnGap = Figure(Key("text_gap"), 12),
			Pairs = Key("text_pairs")?.Text ?? "",
			Pictures = Figure(Key("text_pictures"), 0),
			Lines = Key("lines") is { } lines ? (int)Look.NumberOf(lines) : null,
			Fit = Key("fit")?.Text switch
			{
				"shrink" => EUiTextFit.Shrink,
				"ellipsis" => EUiTextFit.Ellipsis,
				"clip" => EUiTextFit.Clip,
				"overflow" => EUiTextFit.Overflow,
				_ => EUiTextFit.Wrap,
			},
			Least = Figure(Key("least"), 0),
			Step = Math.Max(Figure(Key("step"), 1), 0.01),
			Codes = Key("codes")?.Text is { } codes && codes != "keep" ? codes : Look.ThemesCodes ? "theme" : "keep",
			Tabular = figures == "tabular" || (figures is null && rolls),
			Number = (int)Figure(Key("number"), 1),
		};
	}

	/// <summary>Every kind a change names: its <c>kind</c>, the kinds written under their names, those of its directions.</summary>
	private static IEnumerable<string> ChangeKinds(CUiProps change)
	{
		foreach (CUiProp prop in change.All)
		{
			if (prop.Key == "kind")
			{
				yield return prop.Value.Text;
			}
			else if (prop.Value.Block is { } inner)
			{
				yield return prop.Key;
				foreach (string kind in ChangeKinds(inner))
				{
					yield return kind;
				}
			}
		}
	}
}
