using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// How a text or a figure shows that it changed (<c>docs/mechanics/uilanguage.md</c>, section 14.1): the kinds, each
/// with <see cref="Common"/> and its own. A <c>change</c> block says its kind with <c>kind = roll</c>, or holds kinds
/// each under its own name (<c>flash = { ... }</c>, <c>together = { ... }</c>), and changes for a direction in
/// <c>up</c>, <c>down</c> and <c>same</c>.
/// </summary>
public static class CUiChangeKinds
{
	public static IReadOnlyList<CUiKey> Common { get; } = new[]
	{
		CUiKeys.Name("kind"),
		CUiKeys.Time("time"),
		CUiKeys.Ease("ease"),
		CUiKeys.Time("delay"),
		CUiKeys.Motion("as"),
		CUiKeys.Number("calm", least: 0) with { Default = "0.5", Doc = "changes closer than this are shown at once" },
		CUiKeys.Bool("first") with { Doc = "the first value a node has comes so too, from nothing" },
		CUiKeys.Integer("number", least: 1) with { Doc = "which figure of the text directs it, from one" },
		CUiKeys.Block("up", r => r.ChangeSchema) with { Doc = "for a larger number" },
		CUiKeys.Block("down", r => r.ChangeSchema) with { Doc = "for a smaller number" },
		CUiKeys.Block("same", r => r.ChangeSchema) with { Doc = "for the same number, or none" },
	};

	public static IReadOnlyList<CUiVariant> All { get; } = new[]
	{
		new CUiVariant("none", new CUiSchema("none", System.Array.Empty<CUiKey>())) { Doc = "at once" },
		new CUiVariant("roll", new CUiSchema("roll", new[]
		{
			CUiKeys.Time("stagger"), CUiKeys.Word("from", "right", "left") with { Default = "right" },
			CUiKeys.Colour("light") with { Doc = "what a new character is lit towards as it lands" },
		})) { Doc = "each character that changed rolls over as a counter's wheel" },
		new CUiVariant("count", new CUiSchema("count", System.Array.Empty<CUiKey>())) { Doc = "a number runs through the figures between" },
		new CUiVariant("fade", new CUiSchema("fade", System.Array.Empty<CUiKey>())) { Doc = "the old words fade out as the new fade in" },
		new CUiVariant("slide", new CUiSchema("slide", new[]
		{
			CUiKeys.Word("from", "top", "bottom", "left", "right"),
			CUiKeys.Number("by", least: 0) with { Default = "1", Doc = "how far, as a share of a line down or of the words across" },
			CUiKeys.Bool("fading") with { Doc = "the old fading as they leave and the new coming in" },
		}))
			{ Doc = "the old words leave and the new arrive" },
		new CUiVariant("type", new CUiSchema("type", new[]
		{
			CUiKeys.Number("rate", least: 1) with { Default = "60", Doc = "letters a second" },
			CUiKeys.Colour("cursor") with { Doc = "a block standing after the last letter while they come; none where not given" },
			CUiKeys.Text("wait") with { Doc = "what ticks after the words once they are in, a letter at a time and over again, until others come: `...`" },
			CUiKeys.Number("wait_rate", least: 0.1) with { Default = "2.6", Doc = "its letters a second" },
		})) { Doc = "the new words typed in, a letter after another" },
		new CUiVariant("pulse", new CUiSchema("pulse", new[] { CUiKeys.Word("of", "words", "node"), CUiKeys.Number("scale", least: 0) }))
			{ Doc = "the words, or the node, grow and settle" },
		new CUiVariant("lift", new CUiSchema("lift", new[] { CUiKeys.Word("of", "words", "node"), CUiKeys.Number("by") }))
			{ Doc = "the node rises and settles" },
		new CUiVariant("flash", new CUiSchema("flash", new[]
		{
			CUiKeys.Colour("colour"), CUiKeys.Name("of") with { Doc = "a layer's name, where not the words" },
		})) { Doc = "the words' colour, or a layer's, goes to a colour and back" },
		new CUiVariant("sequence", new CUiSchema("sequence", System.Array.Empty<CUiKey>())) { Doc = "several, one after another" },
		new CUiVariant("together", new CUiSchema("together", System.Array.Empty<CUiKey>())) { Doc = "several at once" },
	};
}
