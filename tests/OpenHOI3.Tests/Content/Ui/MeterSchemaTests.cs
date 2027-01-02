using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>
/// Section 21.3's worked example followed through section 21.2's steps against the registry as built: a <c>meter</c>
/// that knows only <c>bar</c> and <c>ring</c> is given <c>form = blocks</c> by adding its rows - nothing else - and the
/// reader validates them, a file's <c>requires</c> finds them, and the reference lists them.
/// </summary>
public class MeterSchemaTests
{
	private const string File = """
		requires = { meter_blocks }
		window = { name = "intelligence"
			meter = { name = spy_bar form = blocks count = 80 gaps = 2 partial = yes }
		}
		""";

	private static readonly CUiVersion Next = new(1, 2, 0);

	/// <summary>
	/// A kind as section 21.3 supposes the meter: <c>form</c> only <c>bar</c> and <c>ring</c>, none of the blocks' keys.
	/// The icon drawn <c>as = meter</c> takes the meter's keys (<c>CUiMeterKind.Own</c>), so it is supposed so too: step
	/// 7 writes <c>form = blocks</c> on an icon.
	/// </summary>
	private static CUiKind Before(CUiKind kind)
	{
		CUiKey form = kind.Schema.Find("form")! with { Words = new[] { "bar", "ring" }, WordCapabilities = new Dictionary<string, string>() };
		return kind with { Schema = kind.Schema.Without("count", "gap", "partial").With(form) };
	}

	/// <summary>Step 2: the rows added - <c>blocks</c> to <c>form</c>'s words, three keys with their ranges and defaults - as of the next version.</summary>
	private static CUiKind After(CUiKind kind)
	{
		CUiKind before = Before(kind);
		CUiKey form = before.Schema.Find("form")! with
		{
			Words = new[] { "bar", "blocks", "ring" },
			WordCapabilities = new Dictionary<string, string> { ["blocks"] = "meter_blocks" },
			WordSince = new Dictionary<string, CUiVersion> { ["blocks"] = Next },
		};
		return before with
		{
			Schema = before.Schema.With(form,
				CUiKeys.Integer("count", 1, 64) with { Default = "10", Capability = "meter_blocks", Since = Next },
				CUiKeys.Length("gap") with { Default = "2", Capability = "meter_blocks", Since = Next },
				CUiKeys.Bool("partial") with { Default = "no", Capability = "meter_blocks", Since = Next }),
		};
	}

	private static CUiRegistry Supposed() =>
		CUiRegistry.Standard.WithKind(Before(CUiMeterKind.Kind)).WithKind(Before(CUiIconKind.Kind));

	private static CUiRegistry Registered() =>
		CUiRegistry.Standard.WithKind(After(CUiMeterKind.Kind)).WithKind(After(CUiIconKind.Kind));

	[Fact]
	public void Before_the_rows_the_capability_is_unknown_and_the_file_left_out()
	{
		CUiRegistry registry = Supposed();
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(null, registry, File);
		Assert.Contains("`meter_blocks` is no capability of this engine (1.1.0)", fixture.Single("meter_blocks"));
		Assert.Empty(set.Windows);
		fixture.Single("`blocks` is not a word of `form`; the words are bar, ring");
		fixture.Single("`count` is no key of meter");
	}

	[Fact]
	public void Registered_for_a_later_engine_the_file_is_left_out_with_the_version_that_has_it()
	{
		CUiRegistry registry = Registered();
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(null, registry, File);
		Assert.Contains("the capability `meter_blocks` came in OpenHOI3 1.2.0; this engine is 1.1.0", fixture.Single("meter_blocks"));
		Assert.Empty(set.Windows);
	}

	[Fact]
	public void Registered_in_this_engine_the_reader_validates_the_new_keys_by_their_rows_alone()
	{
		CUiRegistry registry = Registered().WithVersion(Next);
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(null, registry, File);
		Assert.Equal(2, fixture.Problems.Count);
		fixture.Single("layer0.ui:3: `count = 80` is out of its range, 1 to 64; held to 64");
		fixture.Single("layer0.ui:3: `gaps` is no key of meter; did you mean `gap`?; passed over");
		CUiNode meter = Assert.Single(set.Windows["intelligence"].Content);
		Assert.Equal("blocks", meter.Props.Text("form"));
		Assert.Equal(64, meter.Props.Get("count")!.Number);
		Assert.True(meter.Props.Get("partial")!.IsTrue);
	}

	[Fact]
	public void The_reference_lists_the_new_keys_under_meter_with_their_capability_and_version()
	{
		CUiRegistry registry = Registered().WithVersion(Next);
		List<CUiKey> added = registry.Kinds["meter"].Schema.Keys.Where(key => key.Capability == "meter_blocks").ToList();
		Assert.Equal(new[] { "count", "gap", "partial" }, added.Select(key => key.Name).OrderBy(name => name));
		Assert.All(added, key => Assert.Equal(Next, key.Since));
		Assert.Equal(Next, registry.Capabilities["meter_blocks"]);
		Assert.Contains(registry.Entries(), entry => entry is CUiKey { Name: "count", Capability: "meter_blocks" });
	}

	[Fact]
	public void The_engines_own_meter_already_has_blocks_as_section_10_2_lists_them()
	{
		var fixture = new UiFixture();
		fixture.Load("requires = { meter_blocks }\nwindow = { name = w meter = { form = blocks count = 10 gap = 2 partial = no } }");
		fixture.NoProblems();
	}
}
