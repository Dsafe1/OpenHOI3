using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// What can be checked once every layer is merged (<c>docs/mechanics/uilanguage.md</c>, section 20.1): every reference a
/// declaration makes - a parent, a style, a template and its parameters and holes, a columns set, a material, a named
/// effect or animation, a token, a ramp, a theme or a density a <c>when</c> names - to something some layer declares; a
/// theme's or a style's chain, or a template's uses, that reach themselves, reported and cut; a state's layer the style
/// lacks; a tint on a picture that is no mask; a material that reads the screen inside a group; a patch on a window,
/// block or node that is not there, or on a window's root. A window that uses a template missing or failed fails.
/// </summary>
public sealed class CUiCrossCheck
{
	private readonly CUiSet _set;
	private readonly Action<string> _problem;
	private readonly HashSet<string> _reportedTokens = new(StringComparer.OrdinalIgnoreCase);

	private CUiCrossCheck(CUiSet set, Action<string> problem)
	{
		_set = set;
		_problem = problem;
	}

	public static void Check(CUiSet set, Action<string> problem)
	{
		var check = new CUiCrossCheck(set, problem);
		check.ThemeChains();
		check.StyleChains();
		check.StyleLayers();
		check.TemplateCycles();
		check.Tokens();
		check.Trees();
		check.Patches();
	}

	private CUiRegistry Registry => _set.Registry;

	private void Report(string file, int line, string message) => _problem(CDiagnostics.Located(file, line, message));

	private IEnumerable<CUiStyle> AllStyles() => _set.Styles.Values.Concat(_set.Themes.Values.SelectMany(theme => theme.Styles));

	private HashSet<string>? _materialNames, _effectNames, _animationNames;

	/// <summary>Every material's name, the themes' own too: one a theme alone has is had under it.</summary>
	private HashSet<string> MaterialNames() => _materialNames ??= Names(_set.Materials.Keys, theme => theme.Materials);

	private HashSet<string> EffectNames() => _effectNames ??= Names(_set.Effects.Keys, theme => theme.Effects);

	private HashSet<string> AnimationNames() => _animationNames ??= Names(_set.Animations.Keys, theme => theme.Animations);

	private HashSet<string> Names(IEnumerable<string> top, Func<CUiTheme, IEnumerable<CUiDeclaration>> own) =>
		new(top.Concat(_set.Themes.Values.SelectMany(own).Select(declaration => declaration.Name)), StringComparer.OrdinalIgnoreCase);

	private IEnumerable<CUiDensity> AllDensities() => _set.Densities.Values.Concat(_set.Themes.Values.SelectMany(theme => theme.Densities));

	// ---- chains -------------------------------------------------------------------------------------------------

	/// <summary>Every theme's parent declared; a chain that reaches itself reported and cut at the theme that closes it.</summary>
	private void ThemeChains()
	{
		foreach (CUiTheme theme in _set.Themes.Values)
		{
			if (theme.Parent.Length > 0 && !_set.Themes.ContainsKey(theme.Parent))
			{
				Report(theme.File, theme.Line, $"theme {theme.Name}'s parent `{theme.Parent}` is declared by no layer" +
					CUiNearest.Suggest(theme.Parent, _set.Themes.Keys));
			}
			foreach (string theirs in theme.ByNation.Values.Distinct(StringComparer.OrdinalIgnoreCase).Where(name => !_set.Themes.ContainsKey(name)))
			{
				Report(theme.File, theme.Line, $"theme {theme.Name} has `{theirs}` for a nation, which is declared by no layer; those have {theme.Name}" +
					CUiNearest.Suggest(theirs, _set.Themes.Keys));
			}
		}
		foreach (CUiDensity density in _set.Densities.Values)
		{
			if (density.Parent.Length > 0 && !_set.Densities.ContainsKey(density.Parent))
			{
				Report(density.File, density.Line, $"density {density.Name}'s parent `{density.Parent}` is declared by no layer" +
					CUiNearest.Suggest(density.Parent, _set.Densities.Keys));
			}
		}
		foreach (CUiTheme start in _set.Themes.Values)
		{
			var path = new List<CUiTheme> { start };
			for (CUiTheme at = start; !at.ParentCut && _set.Themes.TryGetValue(at.Parent, out CUiTheme? next);)
			{
				if (ReferenceEquals(next, start))
				{
					Report(start.File, start.Line, "the chain of themes reaches itself: " +
						string.Join(" -> ", path.Select(theme => theme.Name)) + $" -> {start.Name}; cut at {at.Name}");
					at.ParentCut = true;
					break;
				}
				if (path.Contains(next))
				{
					break;
				}
				path.Add(next);
				at = next;
			}
		}
	}

	/// <summary>
	/// A style's parent: under a theme, the style of that name nearest it in the theme's chain, then the top level's; one
	/// of its own name is the next of that name behind it, so a theme restyles <c>key</c> with <c>parent = key</c>.
	/// </summary>
	private CUiStyle? ParentOf(CUiStyle style)
	{
		if (style.Parent.Length == 0 || style.ParentCut)
		{
			return null;
		}
		bool own = style.Parent.Equals(style.Name, StringComparison.OrdinalIgnoreCase);
		if (style.Theme.Length > 0 && _set.Themes.TryGetValue(style.Theme, out CUiTheme? theme))
		{
			var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			for (CUiTheme? at = own ? Parent(theme) : theme; at is not null && seen.Add(at.Name); at = Parent(at))
			{
				if (at.Styles.FirstOrDefault(s => s.Name.Equals(style.Parent, StringComparison.OrdinalIgnoreCase)) is { } found)
				{
					return found;
				}
			}
			return _set.Styles.GetValueOrDefault(style.Parent);
		}
		return own ? null : _set.Styles.GetValueOrDefault(style.Parent);
	}

	private CUiTheme? Parent(CUiTheme theme) => theme.ParentCut ? null : _set.Themes.GetValueOrDefault(theme.Parent);

	private void StyleChains()
	{
		foreach (CUiStyle style in AllStyles())
		{
			if (style.Parent.Length > 0 && ParentOf(style) is null)
			{
				bool own = style.Parent.Equals(style.Name, StringComparison.OrdinalIgnoreCase) && style.Theme.Length == 0;
				Report(style.File, style.Line, own
					? $"style {style.Name} names itself as its parent; a style of the top level has no other of its name behind it"
					: $"style {style.Name}'s parent `{style.Parent}` is declared by no layer" + CUiNearest.Suggest(style.Parent, StyleNames()));
			}
		}
		foreach (CUiStyle start in AllStyles())
		{
			var path = new List<CUiStyle> { start };
			for (CUiStyle at = start; ParentOf(at) is { } next;)
			{
				if (ReferenceEquals(next, start))
				{
					Report(start.File, start.Line, "the chain of styles reaches itself: " +
						string.Join(" -> ", path.Select(style => style.Name)) + $" -> {start.Name}; cut at {at.Name}");
					at.ParentCut = true;
					break;
				}
				if (path.Contains(next))
				{
					break;
				}
				path.Add(next);
				at = next;
			}
		}
	}

	private IEnumerable<string> StyleNames() => AllStyles().Select(style => style.Name).Distinct(StringComparer.OrdinalIgnoreCase);

	/// <summary>A style and every style behind it, nearest first.</summary>
	private IEnumerable<CUiStyle> Chain(CUiStyle style)
	{
		var seen = new HashSet<CUiStyle>();
		for (CUiStyle? at = style; at is not null && seen.Add(at); at = ParentOf(at))
		{
			yield return at;
		}
	}

	/// <summary>
	/// Every layer a state or a when of a style changes is one its chain has; a key a layer's change gives that no kind
	/// has is a parameter only where the layer has a material.
	/// </summary>
	private void StyleLayers()
	{
		foreach (CUiStyle style in AllStyles())
		{
			List<CUiLayer> layers = Chain(style).SelectMany(s => s.Layers).ToList();
			// A layer that says no kind takes the kind of the layer of its name in the styles it inherits.
			foreach (CUiLayer unkinded in style.Layers.Where(layer => layer.Kind.Length == 0))
			{
				if (!Chain(style).Skip(1).SelectMany(s => s.Layers).Any(l => l.Kind.Length > 0
					&& l.Name.Equals(unkinded.Name, StringComparison.OrdinalIgnoreCase)))
				{
					Report(style.File, unkinded.Line, $"style {style.Name}: layer {unkinded.Name} needs a kind - " +
						string.Join(", ", Registry.LayerKinds.Keys) + " - as no style it inherits has a layer of its name");
				}
			}
			IEnumerable<(string What, CUiProps Props)> changes = style.States.Select(state => ($"its {state.State}", state.Props))
				.Concat(style.Whens.Select(when => ("a when", when.Sets)));
			foreach ((string what, CUiProps props) in changes)
			{
				foreach (CUiProp prop in props.All)
				{
					if (Registry.StateSchema.Find(prop.Key) is not null || prop.Key is "name" || prop.Value.Form != EUiValueForm.Block)
					{
						continue;
					}
					CUiLayer? layer = layers.FirstOrDefault(l => l.Name.Equals(prop.Key, StringComparison.OrdinalIgnoreCase));
					if (layer is null)
					{
						Report(style.File, prop.Line, $"style {style.Name}: {what} changes a layer `{prop.Key}` it does not have; its " +
							$"layers are {(layers.Count == 0 ? "none" : string.Join(", ", layers.Select(l => l.Name).Distinct()))}" +
							CUiNearest.Suggest(prop.Key, layers.Select(l => l.Name)));
						continue;
					}
					CUiProps change = prop.Value.Block!;
					bool material = layer.Props.Has("material") || change.Has("material");
					string kind = change.Text("kind", layer.Kind);
					foreach (CUiProp key in change.All.Where(key => key.Unchecked))
					{
						if (material)
						{
							continue;
						}
						IEnumerable<string> names = Registry.LayerKinds.TryGetValue(kind, out CUiVariant? variant)
							? variant.Schema.Keys.Select(k => k.Name).Concat(CUiLayerKinds.Common.Select(k => k.Name))
							: Enumerable.Empty<string>();
						Report(style.File, key.Line, $"`{key.Key}` is no key of a {kind} layer, and layer {layer.Name} has no material " +
							"whose parameter it could be" + CUiNearest.Suggest(key.Key, names));
					}
				}
			}
		}
	}

	// ---- templates ----------------------------------------------------------------------------------------------

	/// <summary>A template whose uses reach itself: reported, and the use that closes the circle cut (section 12.1).</summary>
	private void TemplateCycles()
	{
		foreach (CUiTemplate start in _set.Templates.Values)
		{
			Visit(start, new List<CUiTemplate>());
		}

		void Visit(CUiTemplate template, List<CUiTemplate> stack)
		{
			stack.Add(template);
			foreach (CUiNode use in CUiNode.WalkAll(template.Content).Where(IsUse))
			{
				if (template.CutUses.Contains(use) || !_set.Templates.TryGetValue(use.Template, out CUiTemplate? used))
				{
					continue;
				}
				if (stack.Contains(used))
				{
					Report(use.File, use.Line, $"template {template.Name} reaches itself: " +
						string.Join(" -> ", stack.SkipWhile(t => !ReferenceEquals(t, used)).Select(t => t.Name)) +
						$" -> {used.Name}; this use is cut");
					template.CutUses.Add(use);
					continue;
				}
				Visit(used, stack);
			}
			stack.RemoveAt(stack.Count - 1);
		}
	}

	private bool IsUse(CUiNode node) => ReferenceEquals(node.Kind, Registry.Kinds.GetValueOrDefault("use"));

	// ---- tokens -------------------------------------------------------------------------------------------------

	/// <summary>
	/// Every token named anywhere is given by some theme or density of some layer (section 8.2): one none gives is
	/// reported where first used, once; the running engine draws a stand-in for it.
	/// </summary>
	private void Tokens()
	{
		var given = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var fonts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var ramps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		IEnumerable<CUiTokens> sets = _set.Themes.Values.Select(theme => theme.Tokens).Concat(AllDensities().Select(density => density.Tokens));
		foreach (CUiTokens tokens in sets)
		{
			foreach (string group in tokens.Groups)
			{
				foreach ((string name, _, _) in tokens.In(group))
				{
					given.Add($"{group}.{name}");
					if (group == "font")
					{
						fonts.Add(name);
					}
				}
			}
		}
		foreach (CUiTheme theme in _set.Themes.Values)
		{
			ramps.UnionWith(theme.Ramps.Select(ramp => ramp.Name));
		}

		foreach ((string file, CUiValue value) in EveryValue())
		{
			foreach (CUiTokenRef token in CUiValueWalk.Tokens(value))
			{
				string full = $"{token.Group}.{token.Name}";
				if (!given.Contains(full) && _reportedTokens.Add(full))
				{
					Report(file, value.Line, $"no theme or density gives the token `{token}`; a stand-in is drawn for it" +
						CUiNearest.Suggest(token.Name, given.Where(g => g.StartsWith(token.Group + ".", StringComparison.OrdinalIgnoreCase))
							.Select(g => g[(token.Group.Length + 1)..])));
				}
			}
			foreach (string ramp in CUiBindingParser.Ramps(value.Bindings))
			{
				if (!ramps.Contains(ramp) && _reportedTokens.Add("ramp:" + ramp))
				{
					Report(file, value.Line, $"no theme gives the ramp `{ramp}`" + CUiNearest.Suggest(ramp, ramps));
				}
			}
		}
		foreach (CUiTokens tokens in sets)
		{
			foreach ((string name, CUiValue value, int line) in tokens.In("text"))
			{
				string font = value.Block?.Text("font") ?? "";
				if (font.Length > 0 && !fonts.Contains(font) && _reportedTokens.Add("font." + font))
				{
					CUiDeclaration owner = Owner(tokens);
					Report(owner.File, line, $"the text token `@text.{name}` names a font `{font}` no theme or density gives" +
						CUiNearest.Suggest(font, fonts));
				}
			}
		}
	}

	private CUiDeclaration Owner(CUiTokens tokens) =>
		(CUiDeclaration?)_set.Themes.Values.FirstOrDefault(theme => ReferenceEquals(theme.Tokens, tokens))
		?? (CUiDeclaration?)_set.Themes.Values.SelectMany(theme => theme.Grounds).FirstOrDefault(ground => ReferenceEquals(ground.Tokens, tokens))
		?? AllDensities().First(density => ReferenceEquals(density.Tokens, tokens));

	/// <summary>Every value of every declaration taken, with its file: keys, nodes' keys, tokens, patches' keys and nodes.</summary>
	private IEnumerable<(string File, CUiValue Value)> EveryValue()
	{
		IEnumerable<CUiDeclaration> declarations = _set.Themes.Values.Cast<CUiDeclaration>()
			.Concat(_set.Densities.Values).Concat(AllStyles()).Concat(_set.Columns.Values).Concat(_set.Templates.Values)
			.Concat(_set.EveryWindow).Concat(_set.Materials.Values).Concat(_set.Effects.Values).Concat(_set.Animations.Values)
			.Concat(_set.Themes.Values.SelectMany(theme => theme.Materials.Cast<CUiDeclaration>().Concat(theme.Effects).Concat(theme.Animations)))
			.Concat(_set.Markers.Values).Concat(_set.Patches).Concat(_set.Themes.Values.SelectMany(theme => theme.Densities));
		foreach (CUiDeclaration declaration in declarations)
		{
			foreach (CUiValue value in CUiValueWalk.Values(declaration.Props))
			{
				yield return (declaration.File, value);
			}
			foreach (CUiNode node in Trees(declaration).SelectMany(nodes => CUiNode.WalkAll(nodes)))
			{
				foreach (CUiValue value in CUiValueWalk.Values(node.Props))
				{
					yield return (node.File, value);
				}
			}
		}
	}

	/// <summary>The trees a declaration holds: a window's, a template's or a marker's content; a patch's new blocks.</summary>
	private static IEnumerable<IReadOnlyList<CUiNode>> Trees(CUiDeclaration declaration) => declaration switch
	{
		CUiWindow window => new[] { window.Content },
		CUiTemplate template => new[] { template.Content },
		CUiMarker marker => new[] { marker.Content },
		CUiPatch patch => patch.Ops.Select(op => op.Nodes),
		_ => Array.Empty<IReadOnlyList<CUiNode>>(),
	};

	// ---- trees --------------------------------------------------------------------------------------------------

	private void Trees()
	{
		var ownStates = new HashSet<string>(AllStyles().SelectMany(style => style.States.Where(s => s.IsOwn).Select(s => s.State)),
			StringComparer.OrdinalIgnoreCase);
		foreach (CUiWindow window in _set.EveryWindow)
		{
			CheckTree(window.Content, window.Faults, ownStates);
			CheckWindowAnimations(window.Props, window.File);
			DuplicateElements(window);
		}
		foreach (CUiTemplate template in _set.Templates.Values)
		{
			CheckTree(template.Content, template.Faults, ownStates);
		}
		foreach (CUiMarker marker in _set.Markers.Values)
		{
			CheckTree(marker.Content, marker.Faults, ownStates);
			CheckWindowAnimations(marker.Props, marker.File);
			CheckFields(marker);
			CheckViews(marker);
		}
		foreach (CUiWindow window in _set.EveryWindow)
		{
			ReportFar(window.Content, "stands in no marker");
		}
		foreach (CUiPatch patch in _set.Patches)
		{
			foreach (CUiPatchOp op in patch.Ops)
			{
				CheckTree(op.Nodes, null, ownStates);
			}
			if (patch.When is { } when)
			{
				CheckWhen(when.Conditions, patch.File, ownStates);
			}
		}
	}

	private static readonly System.Text.RegularExpressions.Regex DataPath = new(@"\[data\.([A-Za-z0-9_]+)");

	/// <summary>What a marker reads of its <c>data</c> is something the engine hands for what it marks.</summary>
	private void CheckFields(CUiMarker marker)
	{
		IReadOnlyList<string> fields = _set.Registry.MarkerKinds[marker.Name].Fields;
		foreach (CUiNode node in CUiNode.WalkAll(marker.Content))
		{
			foreach (System.Text.RegularExpressions.Match read in CUiValueWalk.Values(node.Props).SelectMany(value => DataPath.Matches(value.Text ?? "")))
			{
				string field = read.Groups[1].Value;
				if (!fields.Contains(field))
				{
					Report(node.File, node.Line, $"`{marker.Name}` is handed no `{field}`; its data are {string.Join(", ", fields)}" + CUiNearest.Suggest(field, fields));
				}
			}
		}
	}

	/// <summary>A marker's two views: closed higher than opened, with a box of their own; and what is declared of the far one only where there is one.</summary>
	private void CheckViews(CUiMarker marker)
	{
		if (marker.Props.Get("views") is not { Block: { } views } written)
		{
			ReportFar(marker.Content, "its marker has no `views`");
			return;
		}
		if (views.Get("opens") is not { } opens || views.Get("size") is null)
		{
			Report(marker.File, written.Line, $"the `views` of `{marker.Name}` need `opens` and `size`; it has the near one alone");
		}
		else if (opens.Form == EUiValueForm.Number && views.Get("closes") is { Form: EUiValueForm.Number } closes && closes.Number < opens.Number)
		{
			Report(marker.File, written.Line, $"`{marker.Name}` closes at a height under the one it opens at; it closes where it opens");
		}
	}

	private void ReportFar(IReadOnlyList<CUiNode> content, string why)
	{
		foreach (CUiNode node in CUiNode.WalkAll(content).Where(node => node.Props.Has("far") || node.Props.Has("seen_from")))
		{
			Report(node.File, node.Line, $"a `{node.Kind.Name}` has a far view and {why}; it is as it is laid out");
		}
	}

	/// <summary>Each node's references; a use of a template missing or failed is a fault of the tree's owner.</summary>
	private void CheckTree(IReadOnlyList<CUiNode> roots, List<string>? faults, HashSet<string> ownStates)
	{
		foreach (CUiNode root in roots)
		{
			CheckNode(root, faults, ownStates, inBuffer: null);
		}
	}

	private void CheckNode(CUiNode node, List<string>? faults, HashSet<string> ownStates, CUiNode? inBuffer)
	{
		CUiProps props = node.Props;
		foreach (string key in new[] { "style", "rail", "wide_style" })
		{
			if (props.Get(key) is { Form: EUiValueForm.Text } named && FindStyleAnywhere(named.Text) is null)
			{
				Report(node.File, named.Line, $"no style is called `{named.Text}`" + CUiNearest.Suggest(named.Text, StyleNames()));
			}
		}
		if ((props.Get("item") is { Block: { } made } ? made.Get("style") : props.Get("item")) is { Form: EUiValueForm.Text } item
			&& FindStyleAnywhere(item.Text) is null)
		{
			Report(node.File, item.Line, $"no style is called `{item.Text}`" + CUiNearest.Suggest(item.Text, StyleNames()));
		}
		foreach (string key in new[] { "style", "thumb" })
		{
			if (props.Get("rail")?.Block?.Get(key) is { } railed && !StyleNames().Contains(railed.Text, StringComparer.OrdinalIgnoreCase))
			{
				Report(node.File, railed.Line, $"the rail's {key} `{railed.Text}` is no style any layer declares" +
					CUiNearest.Suggest(railed.Text, StyleNames()));
			}
		}
		if (props.Get("columns") is { Form: EUiValueForm.Text } columns && !_set.Columns.ContainsKey(columns.Text))
		{
			Report(node.File, columns.Line, $"no columns set is called `{columns.Text}`" + CUiNearest.Suggest(columns.Text, _set.Columns.Keys));
		}
		if (props.Get("material") is { Form: EUiValueForm.Text } material)
		{
			if (!Registry.Materials.TryGetValue(material.Text, out CUiEngineMaterial? engine) && !MaterialNames().Contains(material.Text))
			{
				Report(node.File, material.Line, $"no material is called `{material.Text}`" +
					CUiNearest.Suggest(material.Text, Registry.Materials.Keys.Concat(MaterialNames())));
			}
			else if (engine is { ReadsScreen: true } && inBuffer is not null)
			{
				Report(node.File, material.Line, $"`{material.Text}` reads the screen, and inside the {inBuffer.Props.Text("effect")} group " +
					$"at line {inBuffer.Line} it would read the group's own buffer; it is drawn without what it reads");
			}
		}
		if (node.Kind.Name == "effect" && props.Get("use") is { Form: EUiValueForm.Text } effect && !EffectNames().Contains(effect.Text))
		{
			Report(node.File, effect.Line, $"no effect is called `{effect.Text}`" + CUiNearest.Suggest(effect.Text, EffectNames()));
		}
		foreach (CUiValue animate in props.Every("animate"))
		{
			CheckAnimation(animate, node.File);
		}
		if (props.Get("widens") is { Form: not EUiValueForm.Bool } widens)
		{
			CheckAnimation(widens, node.File);
			if (props.Text("name").Length == 0 && !props.Has("name"))
			{
				Report(node.File, widens.Line, "a panel that `widens` needs a `name`, which the action `widen` says");
			}
		}
		foreach (CUiValue when in props.Every("when"))
		{
			CheckWhen(when.Block ?? CUiProps.Empty, node.File, ownStates);
		}
		if (node.Kind.Name == "picture" && props.Get("sprite") is { Form: EUiValueForm.Text } sprite && !_set.Masks.Contains(sprite.Text))
		{
			foreach (string tint in new[] { "tint", "tint2" })
			{
				if (props.Get(tint) is { } tinted)
				{
					Report(node.File, tinted.Line, $"`{tint}` on `{sprite.Text}`, which no layer lists as a mask: a picture that is no " +
						"mask is never tinted");
				}
			}
		}
		if (IsUse(node))
		{
			CheckUse(node, faults);
		}
		CUiNode? buffer = inBuffer;
		if (node.Kind.Name == "group" && props.Text("effect") is { Length: > 0 } groupEffect
			&& Registry.Effects.TryGetValue(groupEffect, out var kind) && kind.HasBuffer)
		{
			buffer = node;
		}
		foreach (CUiNode child in node.Children)
		{
			CheckNode(child, faults, ownStates, buffer);
		}
		foreach (CUiProp fill in props.All.Where(prop => prop.Value.Form == EUiValueForm.Nodes))
		{
			foreach (CUiNode child in fill.Value.Nodes)
			{
				CheckNode(child, faults, ownStates, buffer);
			}
		}
	}

	/// <summary>A use's template there and not failed; its parameters the template's, every one needed given; its fillings its holes.</summary>
	private void CheckUse(CUiNode use, List<string>? faults)
	{
		if (!_set.Templates.TryGetValue(use.Template, out CUiTemplate? template))
		{
			string message = $"it uses template `{use.Template}`, which no layer declares" + CUiNearest.Suggest(use.Template, _set.Templates.Keys);
			if (faults is not null)
			{
				faults.Add($"line {use.Line}: {message}");
			}
			else
			{
				Report(use.File, use.Line, message);
			}
			return;
		}
		if (template.Failed && faults is not null)
		{
			faults.Add($"line {use.Line}: it uses template {template.Name}, which fails");
		}
		var given = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiProp prop in use.Props.All.Where(prop => prop.Unchecked))
		{
			given.Add(prop.Key);
			if (!template.Parameters.Any(p => p.Name.Equals(prop.Key, StringComparison.OrdinalIgnoreCase)))
			{
				Report(use.File, prop.Line, $"template {template.Name} has no parameter `{prop.Key}`; its parameters are " +
					(template.Parameters.Count == 0 ? "none" : string.Join(", ", template.Parameters.Select(p => p.Name))) +
					CUiNearest.Suggest(prop.Key, template.Parameters.Select(p => p.Name)));
			}
		}
		foreach (CUiParam needed in template.Parameters.Where(p => p.Default is null && !given.Contains(p.Name)))
		{
			Report(use.File, use.Line, $"template {template.Name} is used without its parameter `{needed.Name}`");
		}
		List<string> holes = CUiNode.WalkAll(template.Content).Where(n => n.Kind.Family == EUiKindFamily.Hole)
			.Select(n => n.Name).ToList();
		foreach (CUiProp fill in use.Props.All.Where(prop => prop.Value.Form == EUiValueForm.Nodes))
		{
			if (!holes.Contains(fill.Key, StringComparer.OrdinalIgnoreCase))
			{
				Report(use.File, fill.Line, $"template {template.Name} has no block `{fill.Key}` to fill; its blocks are " +
					(holes.Count == 0 ? "none" : string.Join(", ", holes)) + CUiNearest.Suggest(fill.Key, holes));
			}
		}
	}

	private void CheckWindowAnimations(CUiProps props, string file)
	{
		foreach (string key in new[] { "enter", "leave", "change" })
		{
			if (props.Get(key) is { } animation)
			{
				CheckAnimation(animation, file);
			}
		}
	}

	/// <summary>A named animation an animation uses, or a window's <c>enter = name</c>, is declared.</summary>
	private void CheckAnimation(CUiValue animation, string file)
	{
		foreach (CUiValue value in CUiValueWalk.Values(animation))
		{
			string name = value == animation && value.Form == EUiValueForm.Text ? value.Text : value.Block?.Text("use") ?? "";
			if (name.Length > 0 && !AnimationNames().Contains(name))
			{
				Report(file, value.Line, $"no animation is called `{name}`" + CUiNearest.Suggest(name, AnimationNames()));
			}
		}
	}

	/// <summary>A when's theme, density and state are some layer's, or the engine's.</summary>
	private void CheckWhen(CUiProps conditions, string file, HashSet<string> ownStates)
	{
		if (conditions.Get("theme") is { } theme && !_set.Themes.ContainsKey(theme.Text))
		{
			Report(file, theme.Line, $"a when asks for theme `{theme.Text}`, which no layer declares" + CUiNearest.Suggest(theme.Text, _set.Themes.Keys));
		}
		if (conditions.Get("density") is { } density && !density.Text.Equals(CUiDensity.DefaultName, StringComparison.OrdinalIgnoreCase)
			&& !AllDensities().Any(d => d.Name.Equals(density.Text, StringComparison.OrdinalIgnoreCase)))
		{
			Report(file, density.Line, $"a when asks for density `{density.Text}`, which no layer declares" +
				CUiNearest.Suggest(density.Text, AllDensities().Select(d => d.Name).Append(CUiDensity.DefaultName)));
		}
		if (conditions.Get("state") is { } state && !Registry.States.ContainsKey(state.Text) && !ownStates.Contains(state.Text))
		{
			Report(file, state.Line, $"a when asks for state `{state.Text}`, which is neither the engine's nor any style's own" +
				CUiNearest.Suggest(state.Text, Registry.States.Keys.Concat(ownStates)));
		}
		if (conditions.Get("not")?.Block is { } not)
		{
			CheckWhen(not, file, ownStates);
		}
	}

	private CUiStyle? FindStyleAnywhere(string name) =>
		_set.Styles.GetValueOrDefault(name) ?? AllStyles().FirstOrDefault(style => style.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

	/// <summary>Two elements of one name in one declaration, outside its patches: the second is reported and not built (section 11.1).</summary>
	private void DuplicateElements(CUiWindow window)
	{
		var seen = new Dictionary<string, CUiNode>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiNode node in window.Nodes().Where(node => node.IsElement && node.Name.Length > 0))
		{
			if (seen.TryGetValue(node.Name, out CUiNode? first))
			{
				Report(node.File, node.Line, $"window {window.Name} places {node.Name} twice; the first, at line {first.Line}, is built");
				continue;
			}
			seen[node.Name] = node;
		}
	}

	// ---- patches ------------------------------------------------------------------------------------------------

	/// <summary>
	/// Every patch's target there; each block it replaces or adds to, and each node it sets, hides or adds beside, in the
	/// target's tree or a template it uses; never a window's root; each key it sets one of that node's kind.
	/// </summary>
	private void Patches()
	{
		foreach (CUiPatch patch in _set.Patches)
		{
			IReadOnlyList<CUiNode>? roots = patch.OnTemplate
				? _set.Templates.GetValueOrDefault(patch.Name)?.Content
				: _set.Windows.GetValueOrDefault(patch.Name)?.Content;
			string what = patch.OnTemplate ? "template" : "window";
			if (roots is null)
			{
				Report(patch.File, patch.Line, $"a patch on {what} {patch.Name}, which no layer declares" +
					CUiNearest.Suggest(patch.Name, patch.OnTemplate ? _set.Templates.Keys : _set.Windows.Keys));
				continue;
			}
			List<CUiNode> tree = Expand(roots).ToList();
			foreach (CUiPatchOp op in patch.Ops)
			{
				switch (op.Op)
				{
					case EUiPatchOp.Replace:
					case EUiPatchOp.Add:
						if (!tree.Any(node => node.BlockName.Equals(op.Block, StringComparison.OrdinalIgnoreCase)))
						{
							Report(patch.File, op.Line, $"{what} {patch.Name} has no block `{op.Block}`" +
								CUiNearest.Suggest(op.Block, tree.Select(n => n.BlockName).Where(n => n.Length > 0)));
						}
						else if (op.Op == EUiPatchOp.Replace && !patch.OnTemplate
							&& roots.Any(root => root.BlockName.Equals(op.Block, StringComparison.OrdinalIgnoreCase)))
						{
							Report(patch.File, op.Line, $"a patch replaces the root of window {patch.Name}; it may replace a named block " +
								"inside it, never the whole window");
						}
						foreach (string beside in new[] { op.Before, op.After }.Where(name => name.Length > 0))
						{
							NodeThere(beside);
						}
						break;
					case EUiPatchOp.Set:
						if (NodeThere(op.Node) is { } target)
						{
							foreach (CUiProp key in op.Keys.All)
							{
								if (target.Kind.Schema.Find(key.Key) is null)
								{
									Report(patch.File, key.Line, $"`{key.Key}` is no key of {target.Kind.Name}, which {op.Node} is" +
										CUiNearest.Suggest(key.Key, target.Kind.Schema.Keys.Select(k => k.Name)));
								}
							}
						}
						break;
					case EUiPatchOp.Hide:
						foreach (string name in op.Names)
						{
							NodeThere(name);
						}
						break;
				}

				CUiNode? NodeThere(string name)
				{
					CUiNode? found = tree.FirstOrDefault(node => node.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
						|| node.BlockName.Equals(name, StringComparison.OrdinalIgnoreCase));
					if (found is null)
					{
						Report(patch.File, op.Line, $"{what} {patch.Name} has no node `{name}`" +
							CUiNearest.Suggest(name, tree.Select(n => n.Name).Concat(tree.Select(n => n.BlockName)).Where(n => n.Length > 0)));
					}
					return found;
				}
			}
		}
	}

	/// <summary>Every node of a tree and of the templates its uses name, each template once.</summary>
	private IEnumerable<CUiNode> Expand(IReadOnlyList<CUiNode> roots)
	{
		var opened = new HashSet<CUiTemplate>();
		var pending = new Queue<IReadOnlyList<CUiNode>>();
		pending.Enqueue(roots);
		while (pending.Count > 0)
		{
			foreach (CUiNode node in CUiNode.WalkAll(pending.Dequeue()))
			{
				yield return node;
				if (IsUse(node) && _set.Templates.TryGetValue(node.Template, out CUiTemplate? template) && opened.Add(template))
				{
					pending.Enqueue(template.Content);
				}
			}
		}
	}
}
