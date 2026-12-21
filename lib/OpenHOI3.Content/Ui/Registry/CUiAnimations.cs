using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The kinds of animation (<c>docs/mechanics/uilanguage.md</c>, section 14): a window's coming, going and change, and a
/// node's own <c>animate</c>. Each takes <see cref="Common"/> and its own; <c>sequence</c>, <c>together</c> and
/// <c>then</c> hold others, each written under its kind's name.
/// </summary>
public static class CUiAnimations
{
	private static readonly CUiKey Edge = CUiKeys.Either(
		CUiKeys.Word("from", "top", "bottom", "left", "right"),
		CUiKeys.Pair("from"),
		CUiKeys.Number("from"));

	/// <summary>Every animation's.</summary>
	public static IReadOnlyList<CUiKey> Common { get; } = new[]
	{
		CUiKeys.Name("kind"),
		CUiKeys.Name("use") with { Doc = "a named animation" },
		CUiKeys.Time("time"),
		CUiKeys.Ease("ease") with { Default = "linear" },
		CUiKeys.Time("delay"),
		CUiKeys.Motion("as") with { Doc = "a theme's time and ease: `@motion.drop`" },
		CUiKeys.Text("on") with { Doc = "what starts a node's own: `shown`, `hidden`, a state's name, a fact" },
		CUiKeys.Either(CUiKeys.Bool("loop"), CUiKeys.Integer("loop", least: 1)),
		CUiKeys.Block("then", r => r.AnimationSchema) with { Doc = "what plays after it, each under its kind's name" },
	};

	public static IReadOnlyList<CUiVariant> All { get; } = new[]
	{
		new CUiVariant("fade", new CUiSchema("fade", new[] { CUiKeys.Number("from", 0, 1), CUiKeys.Number("to", 0, 1) }))
			{ Doc = "opacity, from and to" },
		new CUiVariant("slide", Moved("slide")) { Doc = "moved from or to an offset or an edge" },
		new CUiVariant("drop", Moved("drop")) { Doc = "moved from or to an offset or an edge" },
		new CUiVariant("rise", Moved("rise")) { Doc = "moved from or to an offset or an edge" },
		new CUiVariant("scale", new CUiSchema("scale", new[]
		{
			CUiKeys.Number("from"), CUiKeys.Number("to"), CUiKeys.Name("about") with { Doc = "a named point; its middle where not given" },
		})) { Doc = "about its middle or a named point" },
		new CUiVariant("turn", new CUiSchema("turn", new[] { CUiKeys.Number("from"), CUiKeys.Number("to") })) { Doc = "degrees" },
		new CUiVariant("reveal", new CUiSchema("reveal", new[]
		{
			CUiKeys.Either(CUiKeys.Word("from", "top", "bottom", "left", "right"), CUiKeys.Name("from")),
		})) { Doc = "uncovered from one side or from a rectangle" },
		new CUiVariant("sweep", new CUiSchema("sweep", new[] { CUiKeys.Name("rules") })) { Doc = "every rule with `sweep = yes` drawn out" },
		new CUiVariant("stagger", new CUiSchema("stagger", new[]
		{
			CUiKeys.Time("step"), CUiKeys.Block("each", r => r.AnimationSchema),
		})) { Doc = "the window's children one after another, each with an animation given" },
		new CUiVariant("pulse", new CUiSchema("pulse", new[]
		{
			CUiKeys.Name("key") with { Doc = "the key whose value goes between two" }, CUiKeys.Any("from"), CUiKeys.Any("to"),
		})) { Doc = "a key's value between two, looping" },
		new CUiVariant("flash", new CUiSchema("flash", new[] { CUiKeys.Colour("colour") })) { Doc = "a colour laid over and let go" },
		new CUiVariant("sequence", new CUiSchema("sequence", System.Array.Empty<CUiKey>()))
			{ Doc = "others, one after another" },
		new CUiVariant("together", new CUiSchema("together", System.Array.Empty<CUiKey>()))
			{ Doc = "others, at once" },
	};

	private static CUiSchema Moved(string name) => new(name, new[]
	{
		Edge,
		CUiKeys.Either(CUiKeys.Word("to", "top", "bottom", "left", "right"), CUiKeys.Pair("to"), CUiKeys.Number("to")),
	});
}
