using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>
/// What the pointer is over, found again as the density is switched under it (<see cref="CUiTree.Again"/>): the tree is another,
/// and the number of a node in the one names another node in the other, or none.
/// </summary>
public class UiTreeAgainTests
{
	private const string Page = """
		density = { name = compact }
		template = { name = "step" params = { of } key = { name = "$of$" press = { deck = front } } }
		window = {
			name = "w"
			column = {
				column = { block = band
					label = { text = "A" } label = { text = "B" } label = { text = "C" }
					key = { name = "gone" press = { deck = front } }
				}
				use = { template = step of = "less" }
				use = { template = step of = "more" }
				key = { press = { deck = front } }
			}
		}
		patch = { window = "w" when = { density = compact } replace = { block = band label = { text = "A" } } }
		""";

	private static CUiTree Build(UiFiles files, string density)
	{
		var look = files.Look(density: density);
		CUiTree tree = CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"], new CUiConditionSet(look), files.Problems.Add, look);
		return tree;
	}

	[Fact]
	public void A_key_the_pointer_is_over_is_the_same_key_under_another_density_and_not_the_same_number()
	{
		var files = new UiFiles(Page);
		CUiTree roomy = Build(files, "default"), compact = Build(files, "compact");
		files.NoProblems();
		CUiTreeNode last = roomy.Nodes[^1], more = roomy.Find("more")!;
		Assert.True(last.Id >= compact.Nodes.Count);        // what was asked for by its old number, and is not there

		Assert.Equal(compact.Nodes.Count - 1, compact.Again(roomy, last.Id));
		Assert.Equal(compact.Find("more")!.Id, compact.Again(roomy, more.Id));
		Assert.NotEqual(more.Id, compact.Again(roomy, more.Id));
		Assert.Equal(more.Id, roomy.Again(compact, compact.Find("more")!.Id));
	}

	[Fact]
	public void One_the_other_density_has_not_is_none_and_so_is_no_node_at_all()
	{
		var files = new UiFiles(Page);
		CUiTree roomy = Build(files, "default"), compact = Build(files, "compact");
		Assert.Equal(-1, compact.Again(roomy, roomy.Find("gone")!.Id));
		Assert.Equal(-1, compact.Again(roomy, -1));
		Assert.Equal(-1, compact.Again(roomy, roomy.Nodes.Count));
		Assert.All(roomy.Nodes, node => Assert.Equal(node.Id, roomy.Again(roomy, node.Id)));
	}
}
