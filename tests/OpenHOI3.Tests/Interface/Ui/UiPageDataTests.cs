using OpenHOI3.Interface.Ui.Bindings;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>What a native page gathered, read by a path (<c>docs/mechanics/uilanguage.md</c>, section 13.3).</summary>
public class UiPageDataTests
{
	private const string Json = """
		{ "focus": { "key": "navy", "days": 120, "tier": 0, "active": true, "off": false, "note": "" }, "rows": [ { "name": "one" }, { "name": "two" } ], "none": [] }
		""";

	[Fact]
	public void A_path_leads_through_tables_and_lists_counted_from_one()
	{
		CUiPageData data = CUiPageData.Read(Json)!;
		Assert.Equal("navy", data.Value("focus.key"));
		Assert.Equal("120", data.Value("focus.days"));
		Assert.Equal("yes", data.Value("focus.active"));
		Assert.Equal("two", data.Value("rows.2.name"));
		Assert.Null(data.Value("rows.3.name"));
		Assert.Null(data.Value("rows.0.name"));
		Assert.Null(data.Value("focus"));
		Assert.Null(data.Value("war.now"));
	}

	[Fact]
	public void It_holds_what_is_not_false_empty_or_nought()
	{
		CUiPageData data = CUiPageData.Read(Json)!;
		foreach (string path in new[] { "focus", "focus.key", "focus.days", "focus.active", "rows", "rows.1.name" })
		{
			Assert.True(data.Holds(path), path);
		}
		foreach (string path in new[] { "focus.tier", "focus.off", "focus.note", "none", "war", "rows.9" })
		{
			Assert.False(data.Holds(path), path);
		}
		Assert.Null(CUiPageData.Read("not json"));
	}
}
