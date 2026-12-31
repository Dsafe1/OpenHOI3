using System.Collections.Generic;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>meter</c>: a share shown, as a bar, as blocks or as a ring (<c>docs/mechanics/uilanguage.md</c>, section 10.2).
/// <c>form = blocks</c> and its keys are the capability <c>meter_blocks</c>, the worked example of section 21.3:
/// <c>count</c> blocks (1 to 64; 10) with <c>gap</c> between, each lit where its index is under the value times the
/// count, rounded to the nearest, in its style's shape; with <c>partial</c> the block the value ends in lit in part.
/// </summary>
public static class CUiMeterKind
{
	public const string BlocksCapability = "meter_blocks";

	/// <summary>How blocks come to be lit: hot, cooling, a light round them, the next one swelling.</summary>
	public const string HeatCapability = "meter_heat";

	/// <summary>The keys a <c>meter</c> and an <c>icon</c> drawn <c>as = meter</c> share.</summary>
	internal static CUiKey[] Own => new[]
	{
		CUiKeys.Number("value", 0, 1) with { Bindable = true, Doc = "the share shown, nought to one" },
		CUiKeys.Word("form", "bar", "blocks", "ring") with
		{
			Default = "bar", WordCapabilities = new Dictionary<string, string> { ["blocks"] = BlocksCapability },
		},
		CUiKeys.Integer("count", 1, 64) with { Default = "10", Bindable = true, Doc = "how many blocks: a figure, or what one is bound to", Capability = BlocksCapability },
		CUiKeys.Length("gap") with { Default = "2", Capability = BlocksCapability },
		CUiKeys.Colour("hot") with { Capability = HeatCapability, Doc = "a block just lit comes in this colour and cools to its own, over `cool` seconds" },
		CUiKeys.Time("cool") with { Default = "0.5", Capability = HeatCapability },
		CUiKeys.Colour("glow") with { Capability = HeatCapability, Doc = "a light two units round each lit block, stronger while it is hot" },
		CUiKeys.Colour("next") with { Capability = HeatCapability, Doc = "the block after the last lit swells in this colour while there is one" },
		CUiKeys.Bool("partial") with { Default = "no", Capability = BlocksCapability },
		CUiKeys.Number("hole", 0, 0.95) with { Default = "0.67", Doc = "a ring's hole, as a share of its breadth" },
		CUiKeys.Bool("sweep") with { Doc = "drawn out as its window arrives, as a rule's is" },
		CUiKeys.Word("axis", "across", "up") with { Default = "across", Doc = "which way a bar is filled: from its left, or from its foot" },
		CUiKeys.Colour("tip") with { Doc = "a line across a bar's end of what is lit, standing a little past either side: where two sides' shares meet" },
		CUiKeys.Number("tip_past", least: 0) with { Default = "3", Doc = "how far the `tip` stands past either side" },
		CUiKeys.List("colours", CUiValueTypes.Colour) with { Bindable = true, Doc = "`{ lit unlit edge }`: the last a line round each unlit block" },
		CUiKeys.Block("change", r => r.ChangeSchema),
	};

	public static readonly CUiKind Kind = new("meter", EUiKindFamily.Part, CUiSharedKeys.Of("meter", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, Own))
	{
		Doc = "a share shown: a bar, blocks, a ring",
	};
}
