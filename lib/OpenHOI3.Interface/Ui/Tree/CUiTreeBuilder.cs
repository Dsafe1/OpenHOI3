using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Tree;

/// <summary>
/// Builds a declared window's tree (<c>docs/mechanics/uilanguage.md</c>, sections 11 and 12): every <c>use</c> made its
/// template's nodes, its parameters replaced and read again as their keys' types, its holes filled with the use's
/// blocks or left holding their defaults; a window inside the window made from its own declaration, for that parent
/// alone where one is given so; then every patch on a template or a window applied, the rearmost layer's first and one
/// layer's in the order read - <c>replace</c> a block, <c>add</c> to one <c>at</c> its start or end or before or after a
/// node, <c>set</c> keys on a node, <c>hide</c> nodes - each only where its <c>when</c> holds; and the window's elements
/// gathered over every patch, whatever its <c>when</c>, as the union of 11.5.
/// <para>A use's keys that are no parameter of its template - <c>height</c>, <c>col</c>, <c>style</c> - are set on the
/// template's root; where a template has several roots they are put in a <c>stack</c> that takes them. **An <c>each</c> makes its
/// container's content once for every entry of a list of the page's data** (13.3), its <c>item</c> written out as the entry's own
/// path in the data, so that all after this knows only <c>data</c>. A value that
/// held a parameter is read again with its key's type; inside a block of keys (a <c>hit</c>, a <c>when</c>) as written.</para>
/// </summary>
public sealed class CUiTreeBuilder
{
	private readonly CUiSet _set;
	private readonly IUiConditions _conditions;
	private readonly CUiLook? _look;
	private readonly Action<string> _problem;
	private readonly HashSet<string> _elements = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<string> _unapplied = new();
	private readonly IReadOnlyList<CUiPlacedItem> _items;
	private readonly CUiEntries? _entries;
	private readonly List<CUiRepeat> _repeats = new();
	private readonly HashSet<string> _places = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _inlined = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Whether what is made now is not to stand: another theme's declaration of the window, made for the names of its elements alone.</summary>
	private bool _gathers;

	private CUiTreeBuilder(CUiSet set, IUiConditions conditions, CUiLook? look, Action<string> problem, IReadOnlyList<CUiPlacedItem>? items,
		CUiEntries? entries)
	{
		_entries = entries;
		_items = items ?? Array.Empty<CUiPlacedItem>();
		_set = set;
		_conditions = conditions;
		_look = look;
		_problem = problem;
	}

	private CUiRegistry Registry => _set.Registry;

	/// <summary>
	/// A window's tree under these conditions; <paramref name="look"/> evaluates a when's lengths where they are tokens, and
	/// <paramref name="items"/> are what its screen has put at its places, each made a child of its place, and
	/// <paramref name="entries"/> the lists its <c>each</c>es repeat over; with none given each is made as often as its
	/// <c>samples</c> says, for the check.
	/// </summary>
	public static CUiTree Build(CUiSet set, CUiWindow window, IUiConditions conditions, Action<string>? problem = null, CUiLook? look = null,
		IReadOnlyList<CUiPlacedItem>? items = null, CUiEntries? entries = null)
	{
		var builder = new CUiTreeBuilder(set, conditions, look, problem ?? CDiagnostics.Problem, items, entries);
		var scope = new Scope(window.Window, window.File);
		scope.Windows.Add(window.Name);
		List<CUiTreeNode> content = builder.MakeAll(window.Content, scope);
		builder.PatchWindow(content, window, scope);
		builder.Gather(window, scope);
		var rootProps = new CUiProps(window.Props.All.ToList());
		var root = new CUiTreeNode(builder.Registry.Kinds["window"], rootProps, window.File, window.Line, builder.WhensOf(rootProps))
		{
			Window = window.Window,
		};
		root.Children.AddRange(content);
		builder.Duplicates(root);
		if (look is not null)
		{
			CUiGrounds.Stand(root, look);
		}
		return new CUiTree(window.Window, root, builder._elements, builder._unapplied)
		{
			Repeats = builder._repeats, Places = builder._places, LaidInside = builder._inlined,
		};
	}

	/// <summary>A window's patches, on its bare name and on the one it is declared by. **A theme's own window is whole**: none is laid on it.</summary>
	private void PatchWindow(List<CUiTreeNode> content, CUiWindow window, Scope scope)
	{
		if (window.Theme.Length > 0)
		{
			return;
		}
		Patch(content, window.Window, onTemplate: false, scope);
		if (window.Within.Length > 0)
		{
			Patch(content, window.Name, onTemplate: false, scope);
		}
	}

	/// <summary>The names every other theme's declaration of the window places, for the union of 11.5: a switch of theme makes no element.</summary>
	private void Gather(CUiWindow window, Scope scope)
	{
		bool gathered = _gathers;                           // a window inside one that is gathered itself has its other themes' too
		_gathers = true;
		foreach (CUiWindow other in _set.Variants(window).Where(other => other != window))
		{
			PatchWindow(MakeAll(other.Content, new Scope(scope.Window, other.File) { Windows = scope.Windows.ToList() }), other, new Scope(scope.Window, other.File) { Windows = scope.Windows.ToList() });
		}
		_gathers = gathered;
	}

	/// <summary>What a node's values are made in: a template's parameters and its holes' fillings, the templates and windows open.</summary>
	private sealed class Scope
	{
		public Scope(string window, string file)
		{
			Window = window;
			File = file;
		}

		public string Window { get; init; }

		public string File { get; }

		public string Template { get; init; } = "";

		public Dictionary<string, string> Params { get; init; } = new(StringComparer.OrdinalIgnoreCase);

		public Dictionary<string, (IReadOnlyList<CUiNode> Nodes, Scope Scope)> Fills { get; init; } = new(StringComparer.OrdinalIgnoreCase);

		public List<string> Templates { get; init; } = new();

		public List<string> Windows { get; init; } = new();

		/// <summary>The entry at hand inside an <c>each</c>: its path in the data - <c>rows.3</c> - and its place, from one; none outside.</summary>
		public string Item { get; init; } = "";

		public int At { get; init; }

		/// <summary>What the entry's nodes are known by (<see cref="CUiTreeNode.Entry"/>).</summary>
		public string Entry { get; init; } = "";

		/// <summary>The same scope inside an entry; as it is where the entry is its own already.</summary>
		public Scope In(string item, int at, string entry) => item == Item ? this : new Scope(Window, File)
		{
			Template = Template, Params = Params, Fills = Fills, Templates = Templates, Windows = Windows, Item = item, At = at, Entry = entry,
		};
	}

	private List<CUiTreeNode> MakeAll(IEnumerable<CUiNode> nodes, Scope scope)
	{
		var made = new List<CUiTreeNode>();
		foreach (CUiNode node in nodes)
		{
			if (Make(node, scope) is { } one)
			{
				made.Add(one);
			}
		}
		return made;
	}

	private CUiTreeNode? Make(CUiNode node, Scope scope)
	{
		if (node.Kind.Name == "use")
		{
			return Use(node, scope);
		}
		CUiProps props = Substitute(node.Props, node.Kind, scope, node.Line);
		var made = new CUiTreeNode(node.Kind, props, node.File, node.Line, WhensOf(props))
		{
			Template = scope.Template, Window = scope.Window, Entry = scope.Entry,
		};
		if (made.IsElement)
		{
			_elements.Add(made.Name);                       // every element made, before any patch takes one away
		}
		if (node.Kind.Family == EUiKindFamily.Hole && scope.Fills.TryGetValue(props.Text("name"), out var fill))
		{
			made.Children.AddRange(MakeAll(fill.Nodes, fill.Scope.In(scope.Item, scope.At, scope.Entry)));
		}
		else if (props.Text("each") is { Length: > 0 } each)
		{
			Repeat(made, node, each, scope);
		}
		else
		{
			made.Children.AddRange(MakeAll(node.Children, scope));
		}
		if (node.Kind.Name == "window" && made.Children.Count == 0)
		{
			Inline(made, scope);
			if (made.Children.Count > 0)
			{
				_inlined.Add(made.Name);
			}
		}
		if (node.Kind.Name == "place")
		{
			_places.Add(made.Name);
			PutItems(made, scope);
		}
		return made;
	}

	/// <summary>A container's content made once for every entry of the list its <c>each</c> names (section 13.3).</summary>
	private void Repeat(CUiTreeNode container, CUiNode node, string each, Scope scope)
	{
		string key = node.Props.Text("key");
		string path = _entries?.Path(each) ?? each;
		int count = _entries?.Count(path) ?? (int)(node.Props.Get("samples")?.Number ?? 2);
		if (_entries is not null && !_gathers)
		{
			_repeats.Add(new CUiRepeat(each, key, _entries.Signature(each, key)));
		}
		for (int at = 1; at <= count; at++)
		{
			string known = _entries?.KeyOf(path, at, key) ?? at.ToString(CultureInfo.InvariantCulture);
			container.Children.AddRange(MakeAll(node.Children, scope.In($"{path}.{at}", at, $"{scope.Entry}{path}#{known}/")));
		}
	}

	/// <summary>What the screen put at a place, its children in the order put there, each given the style, or the keys, of the place's <c>item</c>.</summary>
	private void PutItems(CUiTreeNode place, Scope scope)
	{
		foreach (CUiPlacedItem item in _items)
		{
			if (!item.Place.Equals(place.Name, StringComparison.OrdinalIgnoreCase) || !item.Window.Equals(scope.Window, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			var props = new List<CUiProp> { Named("name", item.Name) };
			if (place.Props.Get("item") is { Block: { } given })
			{
				props.AddRange(given.All.Select(prop => new CUiProp(prop.Key, OfItem(prop.Value, item.Name), prop.Line)));
			}
			else if (place.Props.Text("item") is { Length: > 0 } style)
			{
				props.Add(Named("style", style));
			}
			place.Children.Add(new CUiTreeNode(Registry.Kinds[item.Kind], new CUiProps(props), place.File, place.Line, Array.Empty<CUiWhen>())
			{
				Template = scope.Template, Window = scope.Window, IsPlaced = true, Offset = item.Offset,
			});
		}

		CUiProp Named(string key, string text) => new(key, new CUiValue { Form = EUiValueForm.Text, Text = text, Line = place.Line }, place.Line);
	}

	/// <summary>In a place's <c>item</c>, <c>[element:self.country]</c> is the element put there.</summary>
	private static CUiValue OfItem(CUiValue value, string name) => value.Text.Contains("[element:self.", StringComparison.OrdinalIgnoreCase)
		? new CUiValue
		{
			Form = value.Form, Line = value.Line, Text = value.Text.Replace("[element:self.", "[element:" + name + ".", StringComparison.OrdinalIgnoreCase),
			Bindings = value.Bindings.Select(binding => binding.Path.StartsWith("self.", StringComparison.OrdinalIgnoreCase)
				? binding with { Path = name + binding.Path["self".Length..] } : binding).ToList(),
		} : value;

	/// <summary>A window inside the window, made from its own declaration where it has one (section 11.2).</summary>
	private void Inline(CUiTreeNode placed, Scope scope)
	{
		string name = placed.Name;
		if (_set.PutIn.Contains($"{scope.Window}/{name}"))
		{
			return;                                         // its screen puts it in, with a surface of its own
		}
		CUiWindow? declared = _set.FindWindow(name, scope.Window, _look?.Themes);
		if (declared is null || scope.Windows.Contains(declared.Name, StringComparer.OrdinalIgnoreCase))
		{
			return;
		}
		var inner = new Scope(declared.Window, declared.File) { Windows = scope.Windows.Append(declared.Name).ToList() };
		List<CUiTreeNode> content = MakeAll(declared.Content, inner);
		PatchWindow(content, declared, inner);
		Gather(declared, inner);
		// The placement's keys stand before the declaration's own: `height = fill` where it is placed.
		var props = declared.Props.All.Where(prop => !placed.Props.Has(prop.Key)).Concat(placed.Props.All).ToList();
		placed.Props = new CUiProps(props);
		placed.Whens = WhensOf(placed.Props);
		placed.Children.AddRange(content);
		foreach (CUiTreeNode node in content.SelectMany(node => node.Walk()))
		{
			node.Window = node.Window.Length == 0 ? declared.Window : node.Window;
		}
	}

	private CUiTreeNode? Use(CUiNode use, Scope scope)
	{
		if (!_set.Templates.TryGetValue(use.Template, out CUiTemplate? template) || template.Failed
			|| scope.Templates.Contains(template.Name, StringComparer.OrdinalIgnoreCase))
		{
			return null;                                    // each reported by the reader at load
		}
		var parameters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiParam param in template.Parameters)
		{
			CUiProp? given = use.Props.All.FirstOrDefault(prop => prop.Unchecked && prop.Key.Equals(param.Name, StringComparison.OrdinalIgnoreCase));
			if (given is not null)
			{
				parameters[param.Name] = Item(Replace(Written(given.Value), scope), "", scope);
			}
			else if (param.Default is { } fallback)
			{
				parameters[param.Name] = Written(fallback);
			}
		}
		var fills = new Dictionary<string, (IReadOnlyList<CUiNode>, Scope)>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiProp fill in use.Props.All.Where(prop => prop.Value.Form == EUiValueForm.Nodes))
		{
			fills[fill.Key] = (fill.Value.Nodes, scope);
		}
		var inner = new Scope(scope.Window, template.File)
		{
			Template = template.Name, Params = parameters, Fills = fills,
			Templates = scope.Templates.Append(template.Name).ToList(), Windows = scope.Windows,
			Item = scope.Item, At = scope.At, Entry = scope.Entry,
		};
		List<CUiTreeNode> roots = MakeAll(template.Content.Where(node => !template.CutUses.Contains(node)), inner);
		Patch(roots, template.Name, onTemplate: true, inner);
		List<CUiProp> own = use.Props.All
			.Where(prop => !prop.Unchecked && prop.Value.Form != EUiValueForm.Nodes && prop.Key != "template").ToList();
		CUiTreeNode root;
		if (roots.Count == 1)
		{
			root = roots[0];
		}
		else
		{
			root = new CUiTreeNode(Registry.Kinds["stack"], CUiProps.Empty, use.File, use.Line, Array.Empty<CUiWhen>())
			{
				Template = template.Name, Window = scope.Window, Entry = scope.Entry,
			};
			root.Children.AddRange(roots);
		}
		if (own.Count > 0)
		{
			CUiProps ownProps = Substitute(new CUiProps(own), use.Kind, scope, use.Line);
			root.Props = Laid(root.Props, ownProps.All);
			root.Whens = WhensOf(root.Props);
		}
		return root;
	}

	// ---- parameters ------------------------------------------------------------------------------------------------

	/// <summary>A parameter's value as text: a figure, a word, a name, a token as written.</summary>
	private static string Written(CUiValue value) => value.Form switch
	{
		EUiValueForm.Number when value.Text.Length == 0 => value.Number.ToString(CultureInfo.InvariantCulture),
		EUiValueForm.Colour when value.Text.Length == 0 => value.Colour.ToString(),
		EUiValueForm.List => string.Join(" ", value.Items.Select(Written)),
		_ => value.Text.Length > 0 ? value.Text : value.ToString(),
	};

	/// <summary>Every <c>$name$</c> of a text replaced by the scope's parameter; one the scope lacks by nothing (the reader reported it).</summary>
	private static string Replace(string text, Scope scope)
	{
		if (!text.Contains('$'))
		{
			return text;
		}
		var result = new StringBuilder();
		int at = 0;
		while (at < text.Length)
		{
			int open = text.IndexOf('$', at);
			int close = open < 0 ? -1 : text.IndexOf('$', open + 1);
			if (close < 0)
			{
				result.Append(text, at, text.Length - at);
				break;
			}
			result.Append(text, at, open - at);
			result.Append(scope.Params.GetValueOrDefault(text[(open + 1)..close], ""));
			at = close + 1;
		}
		return result.ToString();
	}

	private CUiProps Substitute(CUiProps props, CUiKind kind, Scope scope, int line)
	{
		if (!props.All.Any(prop => HasParam(prop.Value) || (scope.Item.Length > 0 && SaysItem(prop.Value))))
		{
			return props;
		}
		var substituted = new List<CUiProp>();
		foreach (CUiProp prop in props.All)
		{
			CUiKey key = kind.Schema.Find(prop.Key) ?? CUiKeys.Any(prop.Key);
			CUiValue? value = SubstituteValue(prop.Value, key, scope);
			if (value is not null)
			{
				substituted.Add(prop with { Value = value });
			}
		}
		return new CUiProps(substituted);
	}

	private CUiValue? SubstituteValue(CUiValue value, CUiKey key, Scope scope)
	{
		bool named = scope.Item.Length > 0 && SaysItem(value);
		if (!HasParam(value) && !named)
		{
			return value;
		}
		if (value.Form == EUiValueForm.Param || (named && value.Items.Count == 0 && value.Block is null))
		{
			CUiValue? read = CUiParamText.Read(Item(Replace(value.Text, scope), key.Name, scope), key, Registry, scope.File, value.Line, _problem, out string fault);
			if (read is null)
			{
				_problem(CDiagnostics.Located(scope.File, value.Line, $"template {scope.Template}: {fault}; passed over"));
			}
			return read;
		}
		if (value.Form == EUiValueForm.List)
		{
			CUiKey item = key.Item is { } type ? new CUiKey(key.Name) { Types = new[] { type }, Bindable = key.Bindable } : CUiKeys.Any(key.Name);
			var items = value.Items.Select(one => SubstituteValue(one, item, scope)).OfType<CUiValue>().ToList();
			return new CUiValue { Form = EUiValueForm.List, Items = items, Line = value.Line };
		}
		if (value.Block is { } block)
		{
			// A name written where a key stands is a parameter's too: `when = { fact = { $fact$ = on } }`.
			var props = block.All.Select(prop => (Prop: prop, Key: prop.Key.Contains('$') ? Replace(prop.Key, scope) : prop.Key))
				.Select(one => one.Prop with { Key = one.Key, Value = SubstituteValue(one.Prop.Value, Inner(key, one.Key), scope) ?? one.Prop.Value });
			return new CUiValue { Form = value.Form, Block = new CUiProps(props.ToList()), Nodes = value.Nodes, Line = value.Line };
		}
		return value;
	}

	/// <summary>A key inside a block, by the block's own schema - a layer's among a node's <c>layers</c> by every layer kind's.</summary>
	private CUiKey Inner(CUiKey block, string name)
	{
		CUiSchema? schema = block.Block?.Invoke(Registry);
		if (schema?.Find(name) is { } known)
		{
			return known;
		}
		return ReferenceEquals(schema, Registry.LayersSchema)
			? CUiKeys.Block(name, _ => _layerKeys ??= new CUiSchema("a layer", Registry.LayerKinds.Values.SelectMany(kind => kind.Schema.Keys)
				.Concat(Registry.LayerSchema.Keys)))
			: CUiKeys.Any(name);
	}

	private CUiSchema? _layerKeys;

	private static bool HasParam(CUiValue value) =>
		value.Form == EUiValueForm.Param || value.Items.Any(HasParam) || (value.Block?.All.Any(prop => prop.Key.Contains('$') || HasParam(prop.Value)) ?? false);

	private static bool SaysItem(CUiValue value) =>
		value.Text.Contains("item", StringComparison.OrdinalIgnoreCase) || value.Items.Any(SaysItem) || (value.Block?.All.Any(prop => SaysItem(prop.Value)) ?? false);

	/// <summary>
	/// A text's <c>item</c> written out inside an entry: <c>[item.name]</c> the entry's own path in the data, <c>[item.at]</c> its
	/// place in the list, from one; a condition's <c>data = "item.on"</c> and an inner <c>each = "item.tiers"</c> likewise.
	/// </summary>
	private static string Item(string text, string key, Scope scope)
	{
		if (scope.Item.Length == 0 || !text.Contains("item", StringComparison.OrdinalIgnoreCase))
		{
			return text;
		}
		if (key is "data" or "each" && (text.Equals("item", StringComparison.OrdinalIgnoreCase) || text.StartsWith("item.", StringComparison.OrdinalIgnoreCase)))
		{
			return (key == "each" ? "data." : "") + scope.Item + text["item".Length..];
		}
		text = text.Replace("[item.at]", scope.At.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase);
		foreach (char after in ".]|")
		{
			text = text.Replace("[item" + after, "[data." + scope.Item + after, StringComparison.OrdinalIgnoreCase);
		}
		return text;
	}

	private IReadOnlyList<CUiWhen> WhensOf(CUiProps props) => props.Every("when").Select(when => CUiWhen.Of(when, Registry)).ToList();

	/// <summary>Keys laid over keys: each given replaces the one of its name.</summary>
	private static CUiProps Laid(CUiProps under, IEnumerable<CUiProp> over)
	{
		List<CUiProp> overList = over.ToList();
		var keys = new HashSet<string>(overList.Where(prop => prop.Key != "when").Select(prop => prop.Key), StringComparer.OrdinalIgnoreCase);
		return new CUiProps(under.All.Where(prop => !keys.Contains(prop.Key)).Concat(overList).ToList());
	}

	// ---- patches ---------------------------------------------------------------------------------------------------

	/// <summary>Every patch on a template or a window, in the set's order: the rearmost layer's first (section 12.2).</summary>
	private void Patch(List<CUiTreeNode> roots, string target, bool onTemplate, Scope scope)
	{
		foreach (CUiPatch patch in _set.Patches.Where(patch => patch.OnTemplate == onTemplate
			&& patch.Name.Equals(target, StringComparison.OrdinalIgnoreCase)))
		{
			bool holds = !_gathers && (patch.When is null || CUiConditionEval.Holds(patch.When, _conditions, _look));
			var patchScope = new Scope(scope.Window, patch.File)
			{
				Template = scope.Template, Params = scope.Params, Fills = scope.Fills, Templates = scope.Templates, Windows = scope.Windows,
				Item = scope.Item, At = scope.At, Entry = scope.Entry,
			};
			foreach (CUiPatchOp op in patch.Ops)
			{
				List<CUiTreeNode> made = MakeAll(op.Nodes, patchScope);   // gathered for the union of 11.5, whatever the when says now
				if (holds)
				{
					Apply(roots, op, made, onTemplate, $"the patch on {target} at {CDiagnostics.Located(patch.File, op.Line, "").TrimEnd(':', ' ')}");
				}
			}
		}
	}

	private void Apply(List<CUiTreeNode> roots, CUiPatchOp op, List<CUiTreeNode> made, bool onTemplate, string which)
	{
		switch (op.Op)
		{
			case EUiPatchOp.Replace:
			{
				(CUiTreeNode? block, List<CUiTreeNode>? siblings) = Locate(roots, op.Block, blocks: true);
				if (block is null || siblings is null)
				{
					_unapplied.Add($"{which}: no block {op.Block}");
					return;
				}
				if (!onTemplate && siblings == roots)
				{
					_unapplied.Add($"{which}: replaces the window's root");
					return;
				}
				if (block.IsHole)
				{
					block.Children.Clear();
					block.Children.AddRange(made);
					return;
				}
				int at = siblings.IndexOf(block);
				siblings.RemoveAt(at);
				siblings.InsertRange(at, made);
				if (made.Count == 1 && made[0].BlockName.Length == 0)
				{
					made[0].Props = Laid(made[0].Props, new[] { new CUiProp("block", new CUiValue { Form = EUiValueForm.Text, Text = op.Block }, op.Line) });
				}
				return;
			}
			case EUiPatchOp.Add:
			{
				(CUiTreeNode? block, _) = Locate(roots, op.Block, blocks: true);
				if (block is null)
				{
					_unapplied.Add($"{which}: no block {op.Block}");
					return;
				}
				int index = op.At == "start" ? 0 : block.Children.Count;
				string beside = op.Before.Length > 0 ? op.Before : op.After;
				if (beside.Length > 0)
				{
					int found = block.Children.FindIndex(child => child.Answers(beside));
					if (found < 0)
					{
						_unapplied.Add($"{which}: block {op.Block} holds no {beside}; added at its end");
					}
					else
					{
						index = op.Before.Length > 0 ? found : found + 1;
					}
				}
				block.Children.InsertRange(index, made);
				return;
			}
			case EUiPatchOp.Set:
			{
				(CUiTreeNode? node, _) = Locate(roots, op.Node, blocks: false);
				if (node is null)
				{
					_unapplied.Add($"{which}: no node {op.Node}");
					return;
				}
				var typed = new List<CUiProp>();
				foreach (CUiProp key in op.Keys.All)
				{
					if (Typed(key, node.Kind, which) is { } prop)
					{
						typed.Add(prop);
					}
				}
				node.Props = Laid(node.Props, typed);
				node.Whens = WhensOf(node.Props);
				return;
			}
			case EUiPatchOp.Hide:
				foreach (string name in op.Names)
				{
					(CUiTreeNode? node, _) = Locate(roots, name, blocks: false);
					if (node is null)
					{
						_unapplied.Add($"{which}: no node {name} to hide");
						continue;
					}
					node.Hidden = true;
				}
				return;
		}
	}

	/// <summary>A key a patch sets, read now as the type its node's kind gives it - the reader kept it as written.</summary>
	private CUiProp? Typed(CUiProp prop, CUiKind kind, string which)
	{
		if (kind.Schema.Find(prop.Key) is not { } key)
		{
			return null;                                    // reported by the reader at load
		}
		CUiValue value = prop.Value;
		CUiValue? read = value.Form switch
		{
			EUiValueForm.Block => value,
			EUiValueForm.List when key.Item is { } item => ReadItems(value, key, item, which),
			_ => CUiParamText.Read(Written(value), key, Registry, which, prop.Line, _problem, out string fault) ?? Fault(fault),
		};
		return read is null ? null : new CUiProp(key.Name, read, prop.Line);

		CUiValue? Fault(string fault)
		{
			_problem($"{which}: {fault}; passed over");
			return null;
		}
	}

	private CUiValue? ReadItems(CUiValue list, CUiKey key, CUiValueType item, string which)
	{
		var itemKey = new CUiKey(key.Name) { Types = new[] { item } };
		var items = new List<CUiValue>();
		foreach (CUiValue one in list.Items)
		{
			CUiValue? read = CUiParamText.Read(Written(one), itemKey, Registry, which, one.Line, _problem, out string fault);
			if (read is null)
			{
				_problem($"{which}: {fault}; passed over");
				return null;
			}
			items.Add(read);
		}
		return new CUiValue { Form = EUiValueForm.List, Items = items, Line = list.Line };
	}

	/// <summary>The first node a name answers to, depth first, with the list it stands in; by its block's name alone where asked.</summary>
	private static (CUiTreeNode?, List<CUiTreeNode>?) Locate(List<CUiTreeNode> nodes, string name, bool blocks)
	{
		foreach (CUiTreeNode node in nodes)
		{
			if (blocks ? node.BlockName.Equals(name, StringComparison.OrdinalIgnoreCase) : node.Answers(name))
			{
				return (node, nodes);
			}
			(CUiTreeNode? found, List<CUiTreeNode>? within) = Locate(node.Children, name, blocks);
			if (found is not null)
			{
				return (found, within);
			}
		}
		return (null, null);
	}

	// ---- elements --------------------------------------------------------------------------------------------------

	/// <summary>Two elements of one name in the tree as built: the second reported and not built (section 11.1).</summary>
	private void Duplicates(CUiTreeNode root)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiTreeNode node in root.Walk().Skip(1).Where(node => node.IsElement && !node.Hidden))
		{
			if (!seen.Add(node.Window + "/" + node.Name))
			{
				_problem(CDiagnostics.Located(node.File, node.Line,
					$"window {node.Window} places the element {node.Name} twice once its templates and patches are applied; the second is not built"));
				node.Hidden = true;
			}
		}
	}
}
