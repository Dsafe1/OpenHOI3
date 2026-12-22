using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Tree;
using Xunit;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary><c>each</c> (docs/mechanics/uilanguage.md, section 13.3): a container's content made once for every entry of a list of a page's data.</summary>
public class UiEachTests
{
	private const string Json = """
		{ "topic": "2", "none": {}, "rows": [
			{ "tag": "GER", "name": "Germany", "on": true, "tiers": [ "a", "b" ] },
			{ "tag": "ITA", "name": "Italy", "on": false, "tiers": [ "c" ] } ],
		  "topics": [ { "body": [ { "text": "one" } ] }, { "body": [ { "text": "two" }, { "text": "three" } ] } ] }
		""";

	private sealed class Data : IUiSources
	{
		private readonly CUiPageData _data;
		public string Topic { get; set; } = "2";
		public Data(CUiPageData data) => _data = data;
		public string? Value(string source, string path) => source == "data" ? _data.Value(path) : source == "fact" && path == "topic" ? Topic : null;
	}

	private static CUiTree Build(UiFiles files, CUiEntries? entries) => CUiTreeBuilder.Build(files.Set, files.Set.Windows["w"],
		new CUiConditionSet(files.Look()), files.Problems.Add, files.Look(), entries: entries);

	private static CUiEntries Entries(UiFiles files, string json, string topic = "2")
	{
		CUiPageData data = CUiPageData.Read(json)!;
		return new CUiEntries(data, new Data(data) { Topic = topic }, files.Look());
	}

	private static List<string> Texts(CUiTree tree) => tree.Nodes.Where(node => node.Kind.Name == "label").Select(node => node.Props.Text("text")).ToList();

	[Fact]
	public void The_content_is_made_for_each_entry_its_item_the_entrys_own_path()
	{
		var files = new UiFiles("""
			window = { name = "w" column = { each = "data.rows" key = "item.tag"
				label = { text = "[item.name|upper] [item.at]" when = { data = "item.on" } }
				row = { each = "item.tiers"  label = { text = "[item]" } }
				key = { press = { act = pick value = "[item.tag]:[item.at]" set = { row = "[item.at]" } } }
			} }
			""");
		CUiTree tree = Build(files, Entries(files, Json));
		files.NoProblems();
		Assert.Equal(new[] { "[data.rows.1.name|upper] 1", "[data.rows.1.tiers.1]", "[data.rows.1.tiers.2]", "[data.rows.2.name|upper] 2", "[data.rows.2.tiers.1]" }, Texts(tree));
		Assert.Equal("rows.1.on", tree.Nodes.First(node => node.Whens.Count > 0).Whens[0].Conditions.Text("data"));
		CUiTreeNode key = tree.Nodes.Last(node => node.Kind.Name == "key");
		Assert.Equal("[data.rows.2.tag]:2", key.Props.Get("press")!.Block!.Text("value"));
		Assert.StartsWith("rows#ITA/", key.Entry);
	}

	[Fact]
	public void A_list_changed_is_known_by_its_entries_keys_and_an_empty_table_is_no_entry()
	{
		var files = new UiFiles("""
			window = { name = "w" column = { column = { each = "data.rows" key = "item.tag" label = { text = "[item.name]" } } column = { each = "data.none" label = { text = "x" } } } }
			""");
		CUiEntries before = Entries(files, Json);
		CUiTree tree = Build(files, before);
		Assert.Equal(2, Texts(tree).Count);
		Assert.False(tree.IsPast(before));
		Assert.False(tree.IsPast(Entries(files, Json.Replace("Italy", "Italia"))));      // another name: the same entries, bound
		Assert.True(tree.IsPast(Entries(files, Json.Replace("\"ITA\"", "\"FRA\""))));
		Assert.Empty(Texts(Build(files, CUiEntries.None)));
	}

	[Fact]
	public void A_path_may_hold_a_fact_and_a_template_takes_the_item()
	{
		var files = new UiFiles("""
			template = { name = "line" params = { words } label = { text = "$words$" } }
			window = { name = "w" column = { each = "data.topics.[fact.topic].body" use = { template = line words = "[item.text]" } } }
			""");
		CUiEntries second = Entries(files, Json);
		CUiTree tree = Build(files, second);
		files.NoProblems();
		Assert.Equal(new[] { "[data.topics.2.body.1.text]", "[data.topics.2.body.2.text]" }, Texts(tree));
		Assert.True(tree.IsPast(Entries(files, Json, "1")));
	}

	[Fact]
	public void The_check_makes_as_many_as_the_samples_say()
	{
		var files = new UiFiles("""window = { name = "w" row = { each = "data.rows" samples = 5 label = { text = "[item.name]" } } }""");
		Assert.Equal(5, Texts(Build(files, null)).Count);
	}

	[Fact]
	public void A_fact_nobody_published_is_none()
	{
		var files = new UiFiles("""window = { name = "w" label = { text = "x" when = { fact = { shown = none } } } }""");
		CUiTree tree = Build(files, null);
		var conditions = new CUiConditionSet(files.Look());
		CUiTreeNode label = tree.Nodes.Single(node => node.Kind.Name == "label");
		Assert.True(label.IsPresent(conditions));
		conditions.Facts["shown"] = "3";
		Assert.False(label.IsPresent(conditions));
	}
}
