using OpenHOI3.Content.Ui;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>
/// Every report of the check at load (<c>docs/mechanics/uilanguage.md</c>, section 20.1), by its text and its line. An
/// unknown key is passed over and the window still drawn; an unknown kind of node, an element with no name, a template
/// missing or failed make the window fail, reported once with every fault.
/// </summary>
public class UiValidationTests
{
	[Fact]
	public void An_unknown_top_level_key_is_reported_with_the_nearest_and_passed_over()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("\n\nwindw = { name = w }\nstyle = { name = s }");
		Assert.StartsWith("layer0.ui:3: `windw` is no top-level key of an interface file; the keys are requires, theme",
			fixture.Single("windw"));
		Assert.Contains("did you mean `window`?; passed over", fixture.Single("windw"));
		Assert.Single(set.Styles);
	}

	[Fact]
	public void An_unknown_key_is_reported_with_the_nearest_and_the_window_still_drawn()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("window = { name = w\n\trow = { gapp = 4 }\n}");
		Assert.Equal("layer0.ui:2: `gapp` is no key of row; did you mean `gap`?; passed over", fixture.Single("gapp"));
		Assert.NotNull(set.FindWindow("w"));
	}

	[Fact]
	public void A_value_of_the_wrong_type_is_reported_and_the_key_passed_over()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("window = { name = w\n\trow = { reverse = maybe gap = { 1 } }\n}");
		fixture.Single("layer0.ui:2: `reverse` is yes or no, not `maybe`; passed over");
		fixture.Single("layer0.ui:2: `gap` wants a length, not a block; passed over");
		Assert.Equal(0, set.Windows["w"].Content[0].Props.Count);
	}

	[Fact]
	public void A_key_given_twice_keeps_the_first_and_a_bare_value_among_keys_is_passed_over()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("window = { name = w\n\trow = { gap = 4\n\t\tgap = 8 } }\nstyle = { name = s\n\toops }");
		Assert.Equal(4, set.Windows["w"].Content[0].Props.Get("gap")!.Number);
		fixture.Single("layer0.ui:3: `gap` is given twice in row; the first is taken");
		fixture.Single("layer0.ui:5: `oops` stands alone in a style, where keys are wanted; passed over");
	}

	[Fact]
	public void A_window_with_unknown_kinds_of_node_or_a_nameless_element_fails_reported_once_with_every_fault()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("""
			window = {
				name = w
				column = {
					buton = { name = "ok" }
					text = { as = @text.body }
				}
			}
			""");
		Assert.Null(set.FindWindow("w"));
		Assert.Equal("layer0.ui:1: window w fails, and is built from its .gui declaration: line 4: no kind of node is called " +
			"`buton`; did you mean `button`?; line 5: a text needs the name of its element of the .gui files", fixture.Single("fails"));
	}

	[Fact]
	public void A_window_using_a_template_missing_or_failed_fails()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("""
			template = { name = broken row = { lable = { } } }
			window = { name = a use = { template = broken } }
			window = { name = b use = { template = sektion } }
			template = { name = section column = { } }
			""");
		Assert.Null(set.FindWindow("a"));
		Assert.Null(set.FindWindow("b"));
		fixture.Single("layer0.ui:1: template broken fails; every window that uses it is built from its .gui declaration: line 1: " +
			"no kind of node is called `lable`; did you mean `label` or `table`?");
		fixture.Single("layer0.ui:2: window a fails, and is built from its .gui declaration: line 2: it uses template broken, which fails");
		fixture.Single("layer0.ui:3: window b fails, and is built from its .gui declaration: line 3: it uses template `sektion`, " +
			"which no layer declares; did you mean `section`?");
	}

	[Fact]
	public void A_uses_parameters_and_fillings_are_the_templates()
	{
		var fixture = new UiFixture();
		fixture.Load("""
			template = { name = section params = { index title } defaults = { note = "" } column = { block = { name = body } } }
			window = { name = w
				use = { template = section index = "01" titel = "X"
					boddy = { label = { text = "x" } } }
			}
			""");
		fixture.Single("layer0.ui:3: template section has no parameter `titel`; its parameters are index, title, note; did you mean `title`?");
		fixture.Single("layer0.ui:3: template section is used without its parameter `title`");
		fixture.Single("layer0.ui:4: template section has no block `boddy` to fill; its blocks are body; did you mean `body`?");
	}

	[Fact]
	public void A_template_that_reaches_itself_is_reported_and_the_use_that_closes_the_circle_cut()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("""
			template = { name = a column = { use = { template = b } } }
			template = { name = b column = { use = { template = a } } }
			""");
		Assert.Contains("template b reaches itself: a -> b -> a; this use is cut", fixture.Single("reaches itself"));
		Assert.Single(set.Templates["b"].CutUses);
		Assert.Empty(set.Templates["a"].CutUses);
	}

	[Fact]
	public void A_chain_of_themes_or_of_styles_that_reaches_itself_is_reported_and_cut()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("""
			theme = { name = a parent = b }
			theme = { name = b parent = a }
			theme = { name = c parent = missing }
			style = { name = x parent = y }
			style = { name = y parent = x }
			""");
		fixture.Single("layer0.ui:1: the chain of themes reaches itself: a -> b -> a; cut at b");
		Assert.True(set.Themes["b"].ParentCut);
		fixture.Single("layer0.ui:3: theme c's parent `missing` is declared by no layer");
		fixture.Single("layer0.ui:4: the chain of styles reaches itself: x -> y -> x; cut at y");
	}

	[Fact]
	public void A_reference_to_a_style_a_columns_set_a_material_an_effect_or_an_animation_nobody_declares_is_reported()
	{
		var fixture = new UiFixture();
		// On an engine that plays a window's `enter` and a node's `animate`.
		fixture.Load(null, CUiRegistry.Standard.WithVersion(OpenHOI3.Content.Ui.Schema.CUiVersion.Later), """
			style = { name = plate }
			window = { name = w
				enter = sael
				column = {
					style = plat
					grid = { columns = natons }
					picture = { sprite = GFX_x material = brushd }
					effect = { use = winter }
					rule = { animate = { use = sweep_in } }
				}
			}
			""");
		fixture.Single("layer0.ui:5: no style is called `plat`; did you mean `plate`?");
		fixture.Single("layer0.ui:6: no columns set is called `natons`");
		fixture.Single("layer0.ui:7: no material is called `brushd`; did you mean `brushed`?");
		fixture.Single("layer0.ui:8: no effect is called `winter`");
		fixture.Single("layer0.ui:3: no animation is called `sael`");
		fixture.Single("layer0.ui:9: no animation is called `sweep_in`");
	}

	[Fact]
	public void A_token_no_theme_or_density_gives_is_reported_once_where_first_used()
	{
		var fixture = new UiFixture();
		fixture.Load("""
			theme = { name = t tokens = { size = { gap = 4 } text = { body = { font = mono } } } }
			window = { name = w
				row = { gap = @size.gapp }
				row = { gap = @size.gapp pad = "@size.gap * 2" }
				text = { name = n colour = "[element:n.plain|ramp:threat]" }
			}
			""");
		fixture.Single("layer0.ui:3: no theme or density gives the token `@size.gapp`; a stand-in is drawn for it; did you mean `gap`?");
		fixture.Single("layer0.ui:5: no theme gives the ramp `threat`");
		fixture.Single("layer0.ui:1: the text token `@text.body` names a font `mono` no theme or density gives");
	}

	[Fact]
	public void A_state_changing_a_layer_its_style_lacks_or_a_key_no_kind_has_is_reported()
	{
		var fixture = new UiFixture();
		fixture.Load("""
			style = { name = base layers = { body = { kind = fill colour = "#000000" } plate = { kind = fill material = brushed } } }
			style = { name = key parent = base
				hover = { bdy = { colour = "#FFFFFF" } body = { amount = 2 } plate = { grain = 0.9 } }
			}
			""");
		Assert.Contains("layer0.ui:3: style key: its hover changes a layer `bdy` it does not have; its layers are body, plate; did " +
			"you mean `body`?", fixture.Problems);
		fixture.Single("layer0.ui:3: `amount` is no key of a fill layer, and layer body has no material whose parameter it could be");
	}

	[Fact]
	public void A_layer_needs_a_kind_of_the_registrys()
	{
		var fixture = new UiFixture();
		fixture.Load("style = { name = s layers = {\n\tbody = { colour = \"#000000\" }\n\tfoot = { kind = lin }\n} }");
		fixture.Single("layer0.ui:2: style s: layer body needs a kind - fill, line, shadow, glow, bar, picture, none - as no style it " +
			"inherits has a layer of its name");
		fixture.Single("layer0.ui:3: no kind of layer is called `lin`; the kinds are fill, line, shadow, glow, bar, picture, none; " +
			"did you mean `line`?");
	}

	[Fact]
	public void A_layer_of_a_style_that_inherits_may_leave_its_kind_to_the_layer_of_its_name_it_inherits()
	{
		var fixture = new UiFixture();
		fixture.Load("""
			style = { name = key layers = { body = { kind = fill colour = "#000000" } } }
			style = { name = key_lit parent = key layers = { body = { colour = "#FF0000" } } }
			""");
		Assert.Empty(fixture.Problems);
	}

	[Fact]
	public void A_patch_on_a_window_block_or_node_that_is_not_there_or_on_a_windows_root_is_reported()
	{
		var fixture = new UiFixture();
		fixture.Load("""
			window = { name = w column = { block = page row = { block = actions button = { name = "ok" } } } }
			patch = { window = v hide = { ok } }
			patch = { window = w
				replace = { block = figurs row = { } }
				replace = { block = page row = { } }
				add = { block = actions after = "cancel" label = { text = "x" } }
				set = { node = "ok" widht = 4 }
				hide = { gone }
			}
			patch = { hide = { ok } }
			""");
		fixture.Single("layer0.ui:2: a patch on window v, which no layer declares; did you mean `w`?");
		fixture.Single("layer0.ui:4: window w has no block `figurs`");
		fixture.Single("layer0.ui:5: a patch replaces the root of window w; it may replace a named block inside it, never the whole window");
		fixture.Single("layer0.ui:6: window w has no node `cancel`");
		fixture.Single("layer0.ui:7: `widht` is no key of button, which ok is; did you mean `width`?");
		fixture.Single("layer0.ui:8: window w has no node `gone`");
		fixture.Single("layer0.ui:10: a patch names a window or a template, one of the two; left out");
	}

	[Fact]
	public void A_when_naming_a_theme_a_density_or_a_state_nobody_declares_is_reported()
	{
		var fixture = new UiFixture();
		fixture.Load("""
			density = { name = compact }
			style = { name = s state = { name = pinned } }
			window = { name = w
				row = { when = { density = compakt } }
				row = { when = { theme = dark state = pined } }
				row = { when = { density = default state = hover } when = { state = pinned } }
			}
			""");
		fixture.Single("layer0.ui:4: a when asks for density `compakt`, which no layer declares; did you mean `compact`?");
		fixture.Single("layer0.ui:5: a when asks for theme `dark`, which no layer declares");
		fixture.Single("layer0.ui:5: a when asks for state `pined`, which is neither the engine's nor any style's own; did you mean `pinned`?");
	}

	[Fact]
	public void A_when_on_a_node_sets_its_keys_while_its_conditions_hold()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("""
			window = { name = w free = {
				button = { name = "faction_symbol_button" when = { of = "faction_symbol_button" frame = 1 turn = -90 colur = 1 } }
			} }
			""");
		fixture.Single("layer0.ui:2: `colur` is no key of a when of button; did you mean `colour`?; passed over");
		CUiWhen when = CUiWhen.Of(set.Windows["w"].Content[0].Children[0].Props.Get("when")!, set.Registry);
		Assert.Equal(1, when.Conditions.Get("frame")!.Number);
		Assert.Equal(-90, when.Sets.Get("turn")!.Number);
	}

	[Fact]
	public void A_tint_on_a_picture_that_is_no_mask_and_a_material_reading_the_screen_inside_a_group_are_reported()
	{
		var fixture = new UiFixture();
		fixture.Load(null, CUiRegistry.Standard.WithVersion(OpenHOI3.Content.Ui.Schema.CUiVersion.Later), """
			masks = { GFX_sign }
			window = { name = w column = {
				picture = { sprite = GFX_sign tint = "#FF0000" }
				picture = { sprite = GFX_photo tint = "#FF0000" }
				group = { effect = tilt picture = { sprite = GFX_photo material = glass } }
				group = { effect = sway picture = { sprite = GFX_photo material = glass } }
			} }
			""");
		fixture.Single("layer0.ui:4: `tint` on `GFX_photo`, which no layer lists as a mask: a picture that is no mask is never tinted");
		fixture.Single("layer0.ui:5: `glass` reads the screen, and inside the tilt group at line 5 it would read the group's own buffer");
	}

	[Fact]
	public void Two_elements_of_one_name_in_one_declaration_report_the_second()
	{
		var fixture = new UiFixture();
		fixture.Load("window = { name = w column = {\n\tbutton = { name = ok }\n\tbutton = { name = OK }\n} }");
		fixture.Single("layer0.ui:3: window w places OK twice; the first, at line 2, is built");
	}

	[Fact]
	public void The_engines_own_window_needs_no_gui_declaration_and_may_hold_no_element()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("""window = { name = "openhoi_loading" row = { label = { text = "[fact.line]" } } }""");
		CUiElementCheck.Check(set, OpenHOI3.Content.Gui.CGuiTypes.Parse(""), _ => { });
		Assert.NotNull(set.FindWindow("openhoi_loading"));
		set = new UiFixture().Load("""window = { name = "openhoi_loading" row = { icon = { name = "x" } } }""");
		CUiElementCheck.Check(set, OpenHOI3.Content.Gui.CGuiTypes.Parse(""), _ => { });
		Assert.Contains("holds no element", Assert.Single(set.Windows["openhoi_loading"].Faults));
	}

	[Fact]
	public void A_marker_reading_what_it_is_not_handed_is_reported()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("""marker = { name = openhoi_battle_marker row = { label = { text = "[data.percent]%" } label = { text = "[data.sharee]" } } }""");
		Assert.Single(set.Markers);
		Assert.Contains("`openhoi_battle_marker` is handed no `sharee`", fixture.Single("is handed no"));
		Assert.True(set.FindMarker("openhoi_battle_marker")!.IsMarker);
	}

	[Fact]
	public void A_marker_of_something_the_engine_does_not_mark_is_left_out()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("marker = { name = openhoi_port_marker row = { } }");
		Assert.Empty(set.Markers);
		Assert.Contains("the engine marks nothing called `openhoi_port_marker`; it marks openhoi_battle_marker", fixture.Single("marks nothing"));
	}
}
