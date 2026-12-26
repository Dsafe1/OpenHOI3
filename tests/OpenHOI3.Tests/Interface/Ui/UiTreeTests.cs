using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// Templates instantiated, blocks filled, patches applied in their order, variants as the union of elements, whens as
/// data (<c>docs/mechanics/uilanguage.md</c>, sections 11.5, 12 and 13.2).
/// </summary>
public class UiTreeTests
{
	private const string Section = """
		theme = { name = "t" tokens = { size = { head = 34 gap = 16 } } }
		template = {
			name = "section"
			params = { index title }
			defaults = { note = "OPENHOI_NONE" }
			column = {
				row = {
					height = @size.head
					label = { name = "index" text = "$index$" }
					label = { name = "title" text = "$title$" }
					label = { name = "note" text = "$note$" }
					block = { name = head_more }
				}
				block = { name = body label = { name = "empty" text = "OPENHOI_EMPTY" } }
			}
		}
		""";

	private static CUiTree Build(UiFiles files, string window, CUiConditionSet? conditions = null) =>
		CUiTreeBuilder.Build(files.Set, files.Set.Windows[window], conditions ?? new CUiConditionSet(files.Look()), files.Problems.Add, files.Look());

	private static string Shape(CUiTreeNode node) =>
		node.Kind.Name + (node.Name.Length > 0 ? ":" + node.Name : "") +
		(node.Children.Count > 0 ? "(" + string.Join(" ", node.Children.Select(Shape)) + ")" : "");

	[Fact]
	public void A_use_is_its_templates_nodes_with_its_parameters_and_defaults_and_its_blocks_filled()
	{
		var files = new UiFiles(Section + """
			window = {
				name = "w"
				use = { template = section index = "01" title = "OPENHOI_DIP_NATIONS" height = fill
					body = { text = { name = "country_name" } }
				}
			}
			""");
		CUiTree tree = Build(files, "w");
		files.NoProblems();
		Assert.Equal("window:w(column(row(label:index label:title label:note block:head_more) block:body(text:country_name)))", Shape(tree.Root));
		Assert.Equal("01", tree.Find("index")!.Props.Text("text"));
		Assert.Equal("OPENHOI_NONE", tree.Find("note")!.Props.Text("text"));
		// The use's own keys are set on the template's root.
		Assert.Equal(EUiValueForm.Fill, tree.Root.Children[0].Props.Get("height")!.Form);
		Assert.Equal("section", tree.Find("title")!.Template);
		Assert.Equal(new[] { "country_name" }, tree.Elements);
	}

	[Fact]
	public void A_block_left_unfilled_holds_its_default_and_layout_splices_a_holes_children_in()
	{
		var files = new UiFiles(Section + """
			window = { name = "w" use = { template = section index = "02" title = "T" } }
			""");
		CUiTree tree = Build(files, "w");
		CUiTreeNode column = tree.Root.Children[0];
		Assert.Equal(new[] { "row", "label" }, column.Laid().Select(node => node.Kind.Name));
		Assert.Equal("empty", column.Laid().Last().Name);
	}

	[Fact]
	public void A_parameter_is_read_again_as_its_keys_type()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { size = { gap = 16 } } }
			template = { name = "gapped" params = { g w } row = { gap = $g$ width = $w$ spacer = { } } }
			window = { name = "w" use = { template = gapped g = @size.gap w = fill } }
			""");
		CUiTree tree = Build(files, "w");
		files.NoProblems();
		CUiTreeNode row = tree.Root.Children[0];
		Assert.Equal(EUiValueForm.Token, row.Props.Get("gap")!.Form);
		Assert.Equal(EUiValueForm.Fill, row.Props.Get("width")!.Form);
	}

	[Fact]
	public void A_parameter_may_stand_for_a_key_a_facts_name()
	{
		var files = new UiFiles("""
			template = { name = "box" params = { of } rule = { name = "mark" when = { fact = { $of$ = on } width = 7 } } }
			window = { name = "w" use = { template = box of = edge } }
			""");
		CUiTree tree = Build(files, "w");
		files.NoProblems();
		CUiProps fact = tree.Find("mark")!.Whens.Single().Conditions.Get("fact")!.Block!;
		Assert.Equal("on", fact.Text("edge"));
	}

	[Fact]
	public void Patches_replace_add_set_and_hide_the_rearmost_layers_first()
	{
		string window = """
			window = {
				name = "w"
				column = {
					row = { block = actions button = { name = "a" } button = { name = "b" } }
					row = { block = figures text = { name = "f1" } }
					text = { name = "blurb" }
				}
			}
			""";
		var files = new UiFiles(
			// The frontmost layer: its patch applies after the one behind it, so its `set` wins.
			"""
			patch = { window = "w" set = { node = "blurb" height = 30 } add = { block = actions after = "a" button = { name = "c" } } }
			""",
			window + """
			patch = { window = "w" set = { node = "blurb" height = 20 } add = { block = actions at = start button = { name = "z" } }
					  replace = { block = figures grid = { columns = 2 text = { name = "f2" } } } hide = { blurb } }
			""");
		CUiTree tree = Build(files, "w");
		files.NoProblems();
		Assert.Equal("window:w(column(row(button:z button:a button:c button:b) grid(text:f2) text:blurb))", Shape(tree.Root));
		Assert.Equal(30, tree.Find("blurb")!.Props.Get("height")!.Number);
		Assert.True(tree.Find("blurb")!.Hidden);
		// The grid took the replaced block's name, so a later patch may name it still.
		Assert.Equal("grid", tree.Find("figures")!.Kind.Name);
		Assert.Empty(tree.Unapplied);
	}

	[Fact]
	public void The_elements_are_the_union_of_every_variant_and_a_variant_hides_what_it_does_not_place()
	{
		var files = new UiFiles("""
			theme = { name = "t" }
			density = { name = "compact" }
			window = {
				name = "w"
				column = { row = { block = figures text = { name = "relation" } text = { name = "threat" } } }
			}
			patch = { window = "w" when = { density = compact }
				replace = { block = figures grid = { columns = 3 text = { name = "relation" } text = { name = "neutrality" } } } }
			""");
		CUiTree roomy = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], new CUiConditionSet(files.Look()), files.Problems.Add);
		var compactConditions = new CUiConditionSet(files.Look(density: "compact"));
		CUiTree compact = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], compactConditions, files.Problems.Add);
		files.NoProblems();
		var all = new[] { "relation", "threat", "neutrality" };
		Assert.Equal(all.OrderBy(n => n), roomy.Elements.OrderBy(n => n));
		Assert.Equal(all.OrderBy(n => n), compact.Elements.OrderBy(n => n));
		Assert.Equal(new[] { "neutrality" }, roomy.Hidden(new CUiConditionSet(files.Look())));
		Assert.Equal(new[] { "threat" }, compact.Hidden(compactConditions));
	}

	[Fact]
	public void A_window_inside_another_is_patched_by_the_name_it_is_declared_by()
	{
		var files = new UiFiles("""
			window = { name = "w" column = { window = { name = "info" } } }
			window = { name = "w/info" column = { row = { block = figures text = { name = "f1" } } } }
			patch = { window = "w/info" replace = { block = figures row = { text = { name = "f2" } } } }
			""");
		CUiTree tree = Build(files, "w");
		files.NoProblems();
		Assert.Equal("window:w(column(window:info(column(row(text:f2)))))", Shape(tree.Root));
		Assert.Empty(tree.Unapplied);
	}

	[Fact]
	public void What_stands_in_a_container_a_when_puts_away_is_not_placed()
	{
		var files = new UiFiles("""
			window = {
				name = "w"
				column = { when = { not = { fact = { battle = land } } shown = no }  text = { name = "combat_width" } }
			}
			""");
		var conditions = new CUiConditionSet();
		CUiTree tree = Build(files, "w", conditions);
		conditions.Facts["battle"] = "air";
		Assert.Empty(tree.Placed(conditions));
		conditions.Facts["battle"] = "land";
		Assert.Equal(new HashSet<string> { "combat_width" }, tree.Placed(conditions));
	}

	[Fact]
	public void A_when_of_conditions_alone_gates_the_node_and_one_with_keys_sets_them_and_leaves_it()
	{
		var files = new UiFiles(UiFiles.Later, """
			window = {
				name = "w"
				free = {
					button = { name = "badge" when = { of = "faction_symbol_button" frame = 1 turn = -90 } }
					button = { name = "only_on_goals" when = { fact = { tab = goals } } }
				}
			}
			""");
		var conditions = new CUiConditionSet();
		CUiTree tree = Build(files, "w", conditions);
		CUiTreeNode badge = tree.Find("badge")!;
		CUiTreeNode goals = tree.Find("only_on_goals")!;
		Assert.True(badge.IsPresent(conditions));
		Assert.False(goals.IsPresent(conditions));
		Assert.Null(badge.EffectiveProps(conditions).Get("turn"));
		conditions.Frames["faction_symbol_button"] = 1;
		conditions.Facts["tab"] = "goals";
		Assert.Equal(-90, badge.EffectiveProps(conditions).Get("turn")!.Number);
		Assert.True(goals.IsPresent(conditions));
		Assert.Equal(new HashSet<string> { "badge", "only_on_goals" }, tree.Placed(conditions));
	}

	[Fact]
	public void A_window_inside_a_window_is_made_from_its_own_declaration_its_placements_keys_first()
	{
		var files = new UiFiles("""
			window = { name = "outer" column = { window = { name = "country_info" height = 200 } } }
			window = { name = "country_info" height = 100 style = "card" column = { text = { name = "inner_text" } } }
			window = { name = "outer/country_info" height = 50 row = { text = { name = "only_in_outer" } } }
			style = { name = "card" }
			""");
		CUiTree tree = Build(files, "outer");
		CUiTreeNode inner = tree.Find("country_info")!;
		Assert.Equal(200, inner.Props.Get("height")!.Number);
		// The declaration for this parent alone stands before the bare name's.
		Assert.Equal("only_in_outer", inner.Children[0].Children[0].Name);
		Assert.Equal("country_info", tree.Find("only_in_outer")!.Window);
	}
}
