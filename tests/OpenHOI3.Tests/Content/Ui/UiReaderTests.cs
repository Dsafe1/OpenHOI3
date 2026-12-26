using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>Each top-level key of an interface file (<c>docs/mechanics/uilanguage.md</c>, section 6) read into its declaration.</summary>
public class UiReaderTests
{
	/// <summary>The engine the specification's examples are written for, every row of the registry had.</summary>
	private static readonly CUiRegistry Later = CUiRegistry.Standard.WithVersion(CUiVersion.Later);

	[Fact]
	public void A_theme_holds_its_tokens_its_styles_its_densities_and_its_ramps()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read("""
			theme = {
				name = "dark" title = "OPENHOI_THEME_DARK" parent = "base" default = yes
				tokens = {
					colour = { accent = "#B81712" key_foot = @colour.lit lit = { 237 41 31 } }
					size = { gap = 16 }
					font = { mono = { file = "gfx/fonts/bi_mono.ttf" } old = { gui = "Arial12" } }
					text = { label = { font = mono size = 11 case = upper colour = @colour.rest } }
					motion = { state = { approach = 12 } drop = { time = 0.24 ease = out_cubic } }
					sound = { press = "click" }
					number = { dim = 0.5 }
				}
				style = { name = key parent = key layers = { body = { kind = fill colour = @colour.accent } } }
				density = { name = compact tokens = { size = { gap = 8 } } }
				ramp = { name = threat at = { 0 @colour.dim } at = { 60 "#F55C47" } }
			}
			""");
		fixture.NoProblems();
		CUiTheme theme = Assert.Single(file.Themes);
		Assert.Equal("dark", theme.Name);
		Assert.Equal("base", theme.Parent);
		Assert.True(theme.IsDefault);
		Assert.Equal("OPENHOI_THEME_DARK", theme.Title);
		Assert.Equal(new CUiColour(0xB8, 0x17, 0x12, 255), theme.Tokens.Get("colour", "ACCENT")!.Colour);
		Assert.Equal("lit", theme.Tokens.Get("colour", "key_foot")!.Token!.Name);
		Assert.Equal(16, theme.Tokens.Get("size", "gap")!.Number);
		Assert.Equal("Arial12", theme.Tokens.Get("font", "old")!.Block!.Text("gui"));
		Assert.Equal("upper", theme.Tokens.Get("text", "label")!.Block!.Text("case"));
		Assert.Equal(12, theme.Tokens.Get("motion", "state")!.Block!.Get("approach")!.Number);
		Assert.Equal("click", theme.Tokens.Get("sound", "press")!.Text);
		Assert.Equal(0.5, theme.Tokens.Get("number", "dim")!.Number);
		Assert.Equal("dark", Assert.Single(theme.Styles).Theme);
		Assert.Equal("dark", Assert.Single(theme.Densities).Theme);
		CUiRamp ramp = Assert.Single(theme.Ramps);
		Assert.Equal(2, ramp.Stops.Count);
		Assert.Equal(60, ramp.Stops[1].At.Number);
	}

	[Fact]
	public void A_density_holds_its_tokens_and_where_auto_takes_it()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read("density = { name = compact title = T below = 1600 tokens = { text = { body = { size = 15 } } } }");
		fixture.NoProblems();
		CUiDensity density = Assert.Single(file.Densities);
		Assert.Equal(1600, density.Below!.Number);
		Assert.Equal(15, density.Tokens.Get("text", "body")!.Block!.Get("size")!.Number);
		Assert.Equal("", density.Theme);
	}

	[Fact]
	public void A_style_parts_its_layers_its_states_its_own_states_and_its_whens()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read(registry: Later, text: """
			style = {
				name = chip
				shape = { cut = 4 round = { upper_left = 2 } }
				layers = {
					body = { kind = fill gradient = { from = "#000000" to = "#FFFFFF00" angle = 90 } blend = multiply }
					plate = { kind = fill material = brushed grain = 0.4 }
					sign = { kind = picture sprite = GFX_sign fit = scale_down at = { 0.5 0 } tint = @colour.lit }
				}
				text = { as = @text.label fit = wrap lines = 2 }
				hover = { body = { colour = "#FFFFFF" } plate = { grain = 0.9 } transition = { time = 0.1 } }
				state = { name = pinned body = { colour = "#FF0000" } }
				when = { frame = 2 body = { colour = "#00FF00" } opacity = 0.5 }
				sound = { hover = @sound.lift once = 0.2 }
				snap = none
			}
			""");
		fixture.NoProblems();
		CUiStyle style = Assert.Single(file.Styles);
		Assert.Equal(new[] { "fill", "fill", "picture" }, style.Layers.Select(layer => layer.Kind));
		Assert.Equal("multiply", style.Layers[0].Props.Text("blend"));
		Assert.True(style.Layers[1].Props.All.Single(prop => prop.Key == "grain").Unchecked);
		Assert.Equal(new[] { "hover", "pinned" }, style.States.Select(state => state.State));
		Assert.True(style.States[1].IsOwn);
		CUiWhen when = Assert.Single(style.Whens);
		Assert.Equal(2, when.Conditions.Get("frame")!.Number);
		Assert.Equal(0.5, when.Sets.Get("opacity")!.Number);
		Assert.NotNull(when.Sets.Get("body"));
	}

	[Fact]
	public void A_columns_set_holds_its_columns_in_order()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read("columns = { name = nations col = { name = flag width = 34 } col = { name = name width = fill least = 110 } }");
		fixture.NoProblems();
		CUiColumns columns = Assert.Single(file.Columns);
		Assert.Equal(new[] { "flag", "name" }, columns.Columns.Select(column => column.Name));
		Assert.Equal(110, columns.Columns[1].Props.Get("least")!.Number);
	}

	[Fact]
	public void A_template_holds_its_parameters_its_defaults_its_holes_and_its_tree()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read("""
			template = {
				name = section
				params = { index title }
				defaults = { note = "" }
				column = {
					label = { text = "$index$" }
					label = { text = "$title$ $note$" width = "$width$" }
					block = { name = body label = { text = "nothing yet" } }
				}
			}
			""");
		CUiTemplate template = Assert.Single(file.Templates);
		Assert.Equal(new[] { "index", "title", "note" }, template.Parameters.Select(param => param.Name));
		Assert.Null(template.Parameters[0].Default);
		Assert.Equal("", template.Parameters[2].Default!.Text);
		CUiNode column = Assert.Single(template.Content);
		Assert.Equal(EUiValueForm.Param, column.Children[0].Props.Get("text")!.Form);
		Assert.Equal("body", column.Children[2].BlockName);
		Assert.Single(column.Children[2].Children);
		// `$width$` is no parameter: the template fails, with the line.
		Assert.True(template.Failed);
		Assert.Equal("line 7: `$width$` is no parameter of template section; its parameters are index, title, note", Assert.Single(template.Faults));
	}

	[Fact]
	public void A_window_holds_its_own_keys_and_its_tree()
	{
		// Read by the engine its keys are written for: veils, tooltips and the rest are specified and not yet built.
		var fixture = new UiFixture();
		CUiFile file = fixture.Read(registry: Later, text: """
			window = {
				name = "country_espionage/country_info"
				style = page
				place = { left = "screen.left - 16" right = "minimap.left" top = host.top width = 400 }
				enter = { kind = drop from = top as = @motion.drop then = { sweep = rules } }
				leave = seal
				veil = { covers = screen dark = 0.45 blur = 12 press = "cancel_button" }
				tooltips = aside  prepare = at_load  layer = top  tilt = with_hud  grip = head  controller = spies
				omit = { bg old_frame }
				column = {
					row = { block = header text = { name = "headline" } button = { name = "close_button" style = key } }
					place = { name = "continent_offset" as = flow per_line = 3 gap = 6 item = chip }
					free = { icon = { name = "badge" at = { 10 4 } from = centre_up turn = -90 } }
				}
			}
			""");
		fixture.NoProblems();
		CUiWindow window = Assert.Single(file.Windows);
		Assert.Equal("country_info", window.Window);
		Assert.Equal("country_espionage", window.Within);
		Assert.Equal(new[] { "bg", "old_frame" }, window.Omit);
		Assert.Equal("seal", window.Props.Get("leave")!.Text);
		Assert.Equal("drop", window.Props.Get("enter")!.Block!.Text("kind"));
		CUiNode column = Assert.Single(window.Content);
		Assert.Equal(new[] { "row", "place", "free" }, column.Children.Select(child => child.Kind.Name));
		Assert.Equal("header", column.Children[0].BlockName);
		Assert.Equal("flow", column.Children[1].Props.Text("as"));
		Assert.Equal(new[] { "headline", "close_button", "continent_offset", "badge" },
			window.Nodes().Where(node => node.IsElement).Select(node => node.Name));
	}

	[Fact]
	public void A_patch_holds_its_target_its_condition_and_what_it_does_in_order()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read("""
			patch = {
				window = "country_info"
				when = { density = compact not = { screen_wider = 1900 } }
				replace = { block = figures grid = { columns = 3 } }
				add = { block = actions before = "close_button" key = { name = extra text = "X" } }
				set = { node = "diplostatus_list" row_height = 22 }
				hide = { faction_blurb old }
			}
			""");
		fixture.NoProblems();
		CUiPatch patch = Assert.Single(file.Patches);
		Assert.False(patch.OnTemplate);
		Assert.Equal("compact", patch.When!.Conditions.Get("density")!.Text);
		Assert.Equal(new[] { EUiPatchOp.Replace, EUiPatchOp.Add, EUiPatchOp.Set, EUiPatchOp.Hide }, patch.Ops.Select(op => op.Op));
		Assert.Equal("grid", Assert.Single(patch.Ops[0].Nodes).Kind.Name);
		Assert.Equal("close_button", patch.Ops[1].Before);
		Assert.Equal(22, patch.Ops[2].Keys.Get("row_height")!.Number);
		Assert.Equal(new[] { "faction_blurb", "old" }, patch.Ops[3].Names);
	}

	[Fact]
	public void Materials_effects_animations_markers_masks_and_requires_are_read()
	{
		var fixture = new UiFixture();
		CUiFile file = fixture.Read(registry: Later, text: """
			requires = { glide meter_blocks }
			material = { name = bi_rust shader = "interface/openhoi/ui/shaders/rust.shade" params = { amount = 0.35 tint = @colour.accent line = "alpha(@colour.accent, 0.9)" logo = "gfx/logo.png" } fallback = @colour.key }
			effect = { name = winter kind = snow amount = 0.4 from = 330 to = 60 }
			animation = { name = seal kind = sequence fade = { from = 0 to = 1 } turn = { from = -4 to = 0 } }
			marker = {
				name = "openhoi_battle_marker"  reach = 220
				row = { gap = 4 picture = { sprite = "[data.attacker_flag]" width = 27 height = 18 } }
			}
			masks = { GFX_bi_sign_gear GFX_bi_sign_flag }
			""");
		fixture.NoProblems();
		Assert.Equal(new[] { "glide", "meter_blocks" }, file.Requires.Select(r => r.Capability));
		Assert.False(file.LeftOut);
		Assert.Equal("interface/openhoi/ui/shaders/rust.shade", Assert.Single(file.Materials).Shader);
		Assert.Equal(0.35, file.Materials[0].Parameters.Get("amount")!.Number);
		Assert.Equal(EUiValueForm.Expression, file.Materials[0].Parameters.Get("line")!.Form);
		Assert.Equal(EUiValueForm.Text, file.Materials[0].Parameters.Get("logo")!.Form);
		Assert.Equal("snow", Assert.Single(file.Effects).Kind);
		Assert.Equal("sequence", Assert.Single(file.Animations).Kind);
		Assert.Equal(220, Assert.Single(file.Markers).Props.Get("reach")!.Number);
		Assert.Equal(new[] { "GFX_bi_sign_gear", "GFX_bi_sign_flag" }, file.Masks);
	}
}
