using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// Reads one <c>.ui</c> file (<c>docs/mechanics/uilanguage.md</c>, section 6) by the original's syntax and the registry's
/// schemas: its top level holds only the registry's top-level keys, any number of each in any order; any other is
/// reported and passed over. Each declaration is validated as it is read, every report with the file and the line
/// (section 20.1). A window, a template or a marker gathers the faults that make it fail, to be reported once.
/// </summary>
public static class CUiReader
{
	/// <summary>A file of a layer, read from disk as the other readers read theirs, its bytes Latin-1.</summary>
	public static CUiFile ReadFile(string path, string shownAs, int layer, CUiRegistry registry, Action<string> problem)
	{
		string text;
		try
		{
			text = File.ReadAllText(path, Encoding.Latin1);
		}
		catch (IOException e)
		{
			problem(CDiagnostics.Located(shownAs, 0, $"could not be read: {e.Message}"));
			return new CUiFile(shownAs, layer);
		}
		return Read(text, shownAs, layer, registry, problem);
	}

	/// <summary>A file's text: what the tests read, the reports given as <c>file:line: message</c>.</summary>
	public static CUiFile Read(string text, string file, int layer, CUiRegistry registry, Action<string> problem)
	{
		var read = new CUiRead(file, registry, problem);
		using var tokens = new ClausewitzTokenizer(text);
		ClausewitzNode root = ClausewitzParser.Parse(tokens, (line, message) => read.Report(line, message));
		var result = new CUiFile(file, layer);
		foreach (ClausewitzNode entry in root.Children)
		{
			if (entry.Key is null)
			{
				read.Report(entry.Line, $"`{entry.Value ?? "{ ... }"}` stands alone at the top level; passed over");
				continue;
			}
			string keyword = CUiSpelling.Key(entry.Key);
			if (!registry.TopLevel.TryGetValue(keyword, out CUiKey? key))
			{
				read.Report(entry.Line, $"`{entry.Key}` is no top-level key of an interface file; the keys are " +
					string.Join(", ", registry.TopLevel.Keys) + CUiNearest.Suggest(entry.Key, registry.TopLevel.Keys) + "; passed over");
				continue;
			}
			if (key.TakesBlock != entry.IsBlock)
			{
				read.Report(entry.Line, $"`{keyword}` is a block in braces; passed over");
				continue;
			}
			switch (keyword)
			{
				case "requires":
					Requires(entry, key, read, result);
					break;
				case "masks":
					if (CUiValueReader.Read(entry, key, read, out string fault) is { } masks)
					{
						result.Masks.AddRange(masks.Items.Select(item => item.Text));
					}
					else
					{
						read.Report(entry.Line, fault + "; passed over");
					}
					break;
				case "theme":
					if (Theme(entry, read, layer) is { } theme)
					{
						result.Themes.Add(theme);
					}
					break;
				case "density":
					if (Density(Block(entry, registry.DensitySchema, read), "", entry.Line, read, layer) is { } density)
					{
						result.Densities.Add(density);
					}
					break;
				case "style":
					if (Style(Block(entry, registry.StyleSchema, read), "", entry.Line, read, layer) is { } style)
					{
						result.Styles.Add(style);
					}
					break;
				case "columns":
					if (Columns(entry, read, layer) is { } columns)
					{
						result.Columns.Add(columns);
					}
					break;
				case "template":
					if (Template(entry, read, layer) is { } template)
					{
						result.Templates.Add(template);
					}
					break;
				case "window":
					if (Window(entry, read, layer) is { } window)
					{
						result.Windows.Add(window);
					}
					break;
				case "patch":
					if (Patch(entry, read, layer) is { } patch)
					{
						result.Patches.Add(patch);
					}
					break;
				case "material":
					if (Material(Block(entry, registry.MaterialSchema, read), entry.Line, read, layer) is { } material)
					{
						result.Materials.Add(material);
					}
					break;
				case "effect":
					if (Effect(Block(entry, registry.EffectSchema, read), entry.Line, read, layer) is { } effect)
					{
						result.Effects.Add(effect);
					}
					break;
				case "animation":
					if (Animation(Block(entry, registry.NamedAnimationSchema, read), entry.Line, read, layer) is { } animation)
					{
						result.Animations.Add(animation);
					}
					break;
				case "canvas":
					result.Canvases.Add(new CUiCanvas(Block(entry, registry.CanvasSchema, read), file, entry.Line, layer));
					break;
				case "marker":
					if (Marker(entry, read, layer) is { } marker)
					{
						result.Markers.Add(marker);
					}
					break;
			}
		}
		return result;
	}

	/// <summary>
	/// <c>requires = { ... }</c>: each a capability of the registry's. One this engine lacks is reported with the version
	/// that has it, where that is known, and the file's windows, styles and templates are left out (section 6).
	/// </summary>
	private static void Requires(ClausewitzNode entry, CUiKey key, CUiRead read, CUiFile file)
	{
		if (CUiValueReader.Read(entry, key, read, out string fault) is not { } list)
		{
			read.Report(entry.Line, fault + "; passed over");
			return;
		}
		CUiRegistry registry = read.Registry;
		foreach (CUiValue item in list.Items)
		{
			string capability = item.Text;
			file.Requires.Add((capability, item.Line));
			if (registry.Has(capability))
			{
				continue;
			}
			file.Lacking.Add(capability);
			string why = registry.Capabilities.TryGetValue(capability, out CUiVersion since)
				? $"the capability `{capability}` came in OpenHOI3 {since}; this engine is {registry.Version}"
				: $"`{capability}` is no capability of this engine ({registry.Version}); a later one may have it" +
					CUiNearest.Suggest(capability, registry.Capabilities.Keys);
			read.Report(item.Line, why + " - the file's windows, styles and templates are left out, and its windows keep " +
				"their .gui declarations");
		}
	}

	/// <summary>A block read by a schema, its <c>name</c> said to be needed where it is missing.</summary>
	private static (string Name, CUiProps Props) Named(ClausewitzNode entry, CUiSchema schema, CUiRead read, List<CUiNode>? nodes = null)
	{
		CUiProps props = CUiBlockReader.Read(entry, schema, read, nodes);
		string name = props.Text("name");
		if (name.Length == 0)
		{
			read.Report(entry.Line, $"{schema.Name} needs a name; left out");
		}
		return (name, props);
	}

	private static CUiProps Block(ClausewitzNode entry, CUiSchema schema, CUiRead read) =>
		CUiBlockReader.Read(entry, schema, read, null);

	/// <summary>A block's name, said to be needed where it is missing.</summary>
	private static bool HasName(CUiProps props, CUiSchema schema, int line, CUiRead read)
	{
		if (props.Text("name").Length > 0)
		{
			return true;
		}
		read.Report(line, $"{schema.Name} needs a name; left out");
		return false;
	}

	/// <param name="themed">Inside a theme one may name no shader: the next of its name behind it, or the engine's, has it.</param>
	private static CUiMaterial? Material(CUiProps props, int line, CUiRead read, int layer, bool themed = false)
	{
		if (!HasName(props, read.Registry.MaterialSchema, line, read))
		{
			return null;
		}
		if (!props.Has("shader") && !themed && !read.Registry.Materials.ContainsKey(props.Text("name")))
		{
			read.Report(line, $"material {props.Text("name")} names no shader; it is drawn in its fallback");
		}
		return new CUiMaterial(props.Text("name"), props, read.File, line, layer);
	}

	private static CUiEffect? Effect(CUiProps props, int line, CUiRead read, int layer) =>
		HasName(props, read.Registry.EffectSchema, line, read) ? new CUiEffect(props.Text("name"), props, read.File, line, layer) : null;

	private static CUiAnimation? Animation(CUiProps props, int line, CUiRead read, int layer) =>
		HasName(props, read.Registry.NamedAnimationSchema, line, read) ? new CUiAnimation(props.Text("name"), props, read.File, line, layer) : null;

	private static CUiTheme? Theme(ClausewitzNode entry, CUiRead read, int layer)
	{
		(string name, CUiProps props) = Named(entry, read.Registry.ThemeSchema, read);
		if (name.Length == 0)
		{
			return null;
		}
		var styles = new List<CUiStyle>();
		var densities = new List<CUiDensity>();
		var ramps = new List<CUiRamp>();
		var materials = new List<CUiMaterial>();
		var grounds = new List<CUiGround>();
		var effects = new List<CUiEffect>();
		var animations = new List<CUiAnimation>();
		foreach (CUiProp prop in props.All)
		{
			switch (prop.Key)
			{
				case "material":
					if (Material(prop.Value.Block!, prop.Line, read, layer, themed: true) is { } material)
					{
						materials.Add(material);
					}
					break;
				case "effect":
					if (Effect(prop.Value.Block!, prop.Line, read, layer) is { } effect)
					{
						effects.Add(effect);
					}
					break;
				case "animation":
					if (Animation(prop.Value.Block!, prop.Line, read, layer) is { } animation)
					{
						animations.Add(animation);
					}
					break;
				case "ground":
					if (HasName(prop.Value.Block!, read.Registry.GroundSchema, prop.Line, read))
					{
						grounds.Add(new CUiGround(prop.Value.Block!.Text("name"), prop.Value.Block!, Tokens(prop.Value.Block!, read), read.File, prop.Line, layer));
					}
					break;
				case "picture":
				case "sound":
					if (prop.Value.Block is not { } given || given.Text("name").Length == 0 || given.Text("file").Length == 0)
					{
						read.Report(prop.Line, $"a {prop.Key} of a theme's says what it stands for and what stands for it, `{prop.Key} = {{ name = ... file = ... }}`; passed over");
					}
					break;
				case "style":
					if (Style(prop.Value.Block!, name, prop.Line, read, layer) is { } style)
					{
						styles.Add(style);
					}
					break;
				case "density":
					if (Density(prop.Value.Block!, name, prop.Line, read, layer) is { } density)
					{
						densities.Add(density);
					}
					break;
				case "ramp":
					if (Ramp(prop.Value.Block!, prop.Line, read) is { } ramp)
					{
						ramps.Add(ramp);
					}
					break;
			}
		}
		return new CUiTheme(name, props, Tokens(props, read), styles, densities, ramps, read.File, entry.Line, layer)
		{
			Materials = materials, Grounds = grounds, Effects = effects, Animations = animations,
		};
	}

	private static CUiDensity? Density(CUiProps props, string theme, int line, CUiRead read, int layer)
	{
		string name = props.Text("name");
		if (name.Length == 0)
		{
			read.Report(line, "a density needs a name; left out");
			return null;
		}
		return new CUiDensity(name, props, Tokens(props, read), theme, read.File, line, layer);
	}

	/// <summary>A <c>tokens</c> block's groups and names; a token given twice in one block keeps the first.</summary>
	private static CUiTokens Tokens(CUiProps owner, CUiRead read)
	{
		if (owner.Get("tokens")?.Block is not { } groups)
		{
			return CUiTokens.Empty;
		}
		var tokens = new CUiTokens();
		foreach (CUiProp group in groups.All)
		{
			foreach (CUiProp token in group.Value.Block?.All ?? CUiProps.Empty.All)
			{
				if (!tokens.Add(group.Key, token.Key, token.Value, token.Line))
				{
					read.Report(token.Line, $"the token `@{group.Key}.{token.Key}` is given twice; the first is taken");
				}
			}
		}
		return tokens;
	}

	private static CUiRamp? Ramp(CUiProps props, int line, CUiRead read)
	{
		string name = props.Text("name");
		if (name.Length == 0)
		{
			read.Report(line, "a ramp needs a name; left out");
			return null;
		}
		var stops = new List<(CUiValue, CUiValue)>();
		foreach (CUiValue at in props.Every("at"))
		{
			bool figure = at.Items.Count == 2 && at.Items[0].Form is EUiValueForm.Number
				|| at.Items.Count == 2 && at.Items[0].Token?.Group == "number";
			bool colour = at.Items.Count == 2 && (at.Items[1].Form == EUiValueForm.Colour || at.Items[1].Token?.Group == "colour");
			if (!figure || !colour)
			{
				read.Report(at.Line, $"a stop of ramp {name} is a figure and a colour, `at = {{ 0 @colour.dim }}`; passed over");
				continue;
			}
			stops.Add((at.Items[0], at.Items[1]));
		}
		return new CUiRamp(name, stops, line);
	}

	/// <summary>A style: its layers parted, each its kind's; its states' blocks; its own states; its whens.</summary>
	private static CUiStyle? Style(CUiProps props, string theme, int line, CUiRead read, int layer)
	{
		string name = props.Text("name");
		if (name.Length == 0)
		{
			read.Report(line, "a style needs a name; left out");
			return null;
		}
		var layers = new List<CUiLayer>();
		foreach (CUiProp prop in props.Get("layers")?.Block?.All ?? CUiProps.Empty.All)
		{
			CUiProps layerProps = prop.Value.Block ?? CUiProps.Empty;
			layers.Add(new CUiLayer(prop.Key, layerProps.Text("kind"), layerProps, prop.Line));
		}
		var states = new List<CUiStateBlock>();
		var whens = new List<CUiWhen>();
		foreach (CUiProp prop in props.All)
		{
			if (read.Registry.States.ContainsKey(prop.Key))
			{
				states.Add(new CUiStateBlock(prop.Key, prop.Value.Block ?? CUiProps.Empty, prop.Line, IsOwn: false));
			}
			else if (prop.Key == "state")
			{
				CUiProps own = prop.Value.Block ?? CUiProps.Empty;
				string state = own.Text("name");
				if (state.Length == 0)
				{
					read.Report(prop.Line, $"a state of style {name}'s own needs a name; passed over");
					continue;
				}
				if (read.Registry.States.ContainsKey(state))
				{
					read.Report(prop.Line, $"`{state}` is a state of the engine's: write `{state} = {{ ... }}`; passed over");
					continue;
				}
				states.Add(new CUiStateBlock(state, own, prop.Line, IsOwn: true));
			}
			else if (prop.Key == "when")
			{
				whens.Add(CUiWhen.Of(prop.Value, read.Registry));
			}
		}
		return new CUiStyle(name, props, layers, states, whens, theme, read.File, line, layer);
	}

	private static CUiColumns? Columns(ClausewitzNode entry, CUiRead read, int layer)
	{
		(string name, CUiProps props) = Named(entry, read.Registry.ColumnsSchema, read);
		if (name.Length == 0)
		{
			return null;
		}
		var columns = new List<CUiColumn>();
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiProp prop in props.All.Where(prop => prop.Key == "col"))
		{
			CUiProps col = prop.Value.Block ?? CUiProps.Empty;
			string colName = col.Text("name");
			if (colName.Length == 0)
			{
				read.Report(prop.Line, $"a column of {name} needs a name, which a child's `col` names it by; passed over");
				continue;
			}
			if (!seen.Add(colName))
			{
				read.Report(prop.Line, $"{name} has two columns called {colName}; the first is taken");
				continue;
			}
			columns.Add(new CUiColumn(colName, col, prop.Line));
		}
		return new CUiColumns(name, props, columns, read.File, entry.Line, layer);
	}

	/// <summary>
	/// A template: its parameters - <c>params</c> a use must give, <c>defaults</c> one may - and its tree, read with
	/// <c>$name$</c> as a parameter. A parameter its values name that it does not declare is a fault.
	/// </summary>
	private static CUiTemplate? Template(ClausewitzNode entry, CUiRead read, int layer)
	{
		var faults = new List<string>();
		var content = new List<CUiNode>();
		read.Faults = faults;
		read.InTemplate = true;
		read.ParamUses.Clear();
		CUiProps props;
		try
		{
			props = CUiBlockReader.Read(entry, read.Registry.TemplateSchema, read, content, read.Registry.TemplateSchema.WithNodes(false));
		}
		finally
		{
			read.Faults = null;
			read.InTemplate = false;
		}
		string name = props.Text("name");
		if (name.Length == 0)
		{
			read.Report(entry.Line, "a template needs a name; left out");
			return null;
		}
		var parameters = new List<CUiParam>();
		var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string param in props.Names("params"))
		{
			if (known.Add(param))
			{
				parameters.Add(new CUiParam(param, null));
			}
		}
		foreach (CUiProp given in props.Get("defaults")?.Block?.All ?? CUiProps.Empty.All)
		{
			if (!known.Add(given.Key))
			{
				read.Report(given.Line, $"template {name}'s parameter `{given.Key}` is both needed and given a default; the default is taken");
				parameters.RemoveAll(param => param.Name.Equals(given.Key, StringComparison.OrdinalIgnoreCase));
			}
			parameters.Add(new CUiParam(given.Key, given.Value));
		}
		foreach ((string param, int line) in read.ParamUses)
		{
			if (!known.Contains(param))
			{
				faults.Add($"line {line}: `${param}$` is no parameter of template {name}; its parameters are " +
					(parameters.Count == 0 ? "none" : string.Join(", ", parameters.Select(p => p.Name))) +
					CUiNearest.Suggest(param, known));
			}
		}
		read.ParamUses.Clear();
		if (content.Count == 0)
		{
			read.Report(entry.Line, $"template {name} holds no nodes");
		}
		return new CUiTemplate(name, props, parameters, content, faults, read.File, entry.Line, layer);
	}

	private static CUiWindow? Window(ClausewitzNode entry, CUiRead read, int layer)
	{
		var faults = new List<string>();
		var content = new List<CUiNode>();
		read.Faults = faults;
		CUiProps props;
		try
		{
			props = CUiBlockReader.Read(entry, read.Registry.WindowSchema, read, content, read.Registry.WindowSchema.WithNodes(false));
		}
		finally
		{
			read.Faults = null;
		}
		string name = props.Text("name");
		if (name.Length == 0)
		{
			read.Report(entry.Line, "a window needs the name of a window of the .gui files; left out");
			return null;
		}
		if (name.Count(c => c == '/') > 1 || name.StartsWith('/') || name.EndsWith('/'))
		{
			read.Report(entry.Line, $"`{name}`: a window is named `window` or `parent/window`; left out");
			return null;
		}
		return new CUiWindow(name, props, content, faults, read.File, entry.Line, layer);
	}

	private static CUiMarker? Marker(ClausewitzNode entry, CUiRead read, int layer)
	{
		var faults = new List<string>();
		var content = new List<CUiNode>();
		read.Faults = faults;
		CUiProps props;
		try
		{
			props = CUiBlockReader.Read(entry, read.Registry.MarkerSchema, read, content, read.Registry.MarkerSchema.WithNodes(false));
		}
		finally
		{
			read.Faults = null;
		}
		string name = props.Text("name");
		if (name.Length == 0)
		{
			read.Report(entry.Line, "a marker needs a name; left out");
			return null;
		}
		if (!read.Registry.MarkerKinds.ContainsKey(name))
		{
			read.Report(entry.Line, $"the engine marks nothing called `{name}`; it marks " +
				string.Join(", ", read.Registry.MarkerKinds.Keys) + CUiNearest.Suggest(name, read.Registry.MarkerKinds.Keys) + "; left out");
			return null;
		}
		return new CUiMarker(name, props, content, faults, read.File, entry.Line, layer);
	}

	/// <summary>A patch: its target, a window or a template; its condition; and what it does, in the order written.</summary>
	private static CUiPatch? Patch(ClausewitzNode entry, CUiRead read, int layer)
	{
		CUiProps props = CUiBlockReader.Read(entry, read.Registry.PatchSchema, read, null);
		string window = props.Text("window");
		string template = props.Text("template");
		if ((window.Length == 0) == (template.Length == 0))
		{
			read.Report(entry.Line, "a patch names a window or a template, one of the two; left out");
			return null;
		}
		var ops = new List<CUiPatchOp>();
		foreach (CUiProp prop in props.All)
		{
			CUiProps block = prop.Value.Block ?? CUiProps.Empty;
			switch (prop.Key)
			{
				case "replace":
				case "add":
					if (block.Text("block").Length == 0)
					{
						read.Report(prop.Line, $"a patch's {prop.Key} names the block it {(prop.Key == "add" ? "adds to" : "replaces")}; passed over");
						continue;
					}
					if (prop.Key == "add" && (block.Has("before") ? 1 : 0) + (block.Has("after") ? 1 : 0) + (block.Has("at") ? 1 : 0) > 1)
					{
						read.Report(prop.Line, "a patch's add goes `at` start or end, `before` a node or `after` one: one of them");
					}
					ops.Add(new CUiPatchOp
					{
						Op = prop.Key == "add" ? EUiPatchOp.Add : EUiPatchOp.Replace,
						Block = block.Text("block"), At = block.Text("at", "end"), Before = block.Text("before"),
						After = block.Text("after"), Nodes = prop.Value.Nodes, Line = prop.Line,
					});
					break;
				case "set":
					if (block.Text("node").Length == 0)
					{
						read.Report(prop.Line, "a patch's set names the node it sets keys on; passed over");
						continue;
					}
					ops.Add(new CUiPatchOp
					{
						Op = EUiPatchOp.Set, Node = block.Text("node"),
						Keys = new CUiProps(block.All.Where(key => key.Key != "node").ToList()), Line = prop.Line,
					});
					break;
				case "hide":
					ops.Add(new CUiPatchOp { Op = EUiPatchOp.Hide, Names = prop.Value.Items.Select(item => item.Text).ToList(), Line = prop.Line });
					break;
			}
		}
		if (ops.Count == 0)
		{
			read.Report(entry.Line, $"the patch on {window}{template} does nothing: it may replace, add, set or hide");
		}
		CUiWhen? when = props.Get("when") is { } condition ? CUiWhen.Of(condition, read.Registry) : null;
		return new CUiPatch(window.Length > 0 ? window : template, template.Length > 0, when, ops, props, read.File, entry.Line, layer);
	}
}
