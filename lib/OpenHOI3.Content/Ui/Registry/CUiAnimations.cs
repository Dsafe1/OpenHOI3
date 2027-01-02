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
		CUiKeys.Length("from"));

	private static readonly CUiKey About = CUiKeys.Name("about") with
		{ Doc = "the level it closes on: a node's name, or a state - the element in it; its middle where not given" };

	private static readonly CUiKey OfLayer = CUiKeys.Name("layer") with { Doc = "on a node's own: the layer of its style it is of, not the whole" };

	/// <summary>Every animation's.</summary>
	public static IReadOnlyList<CUiKey> Common { get; } = new[]
	{
		CUiKeys.Name("kind"),
		CUiKeys.Name("use") with { Doc = "a named animation" },
		CUiKeys.Time("time"),
		CUiKeys.Ease("ease") with { Default = "linear" },
		CUiKeys.Time("delay"),
		CUiKeys.Time("each_row") with { Doc = "a row's window's own: how much later it begins for each row over it in its list, a dozen of them at most" },
		CUiKeys.Motion("as") with { Doc = "a theme's time and ease: `@motion.drop`" },
		CUiKeys.Text("on") with { Doc = "what starts a node's own: `shown`, `hidden`, a state's name, a fact" },
		CUiKeys.Either(CUiKeys.Bool("loop"), CUiKeys.Integer("loop", least: 1)),
		CUiKeys.Sound("sound") with { Doc = "played as it begins: a name of the game's, or a file of the mod's" },
		CUiKeys.Number("volume", 0, 1) with { Default = "1", Doc = "how loud a file of the mod's is, beside the player's volume" },
		CUiKeys.Bool("wakes") with { Doc = "as it begins it starts the clock the materials read as `woken_for`: a page's light coming on, drawn by the shaders alone", Capability = "animation_wakes" },
		CUiKeys.Bool("stay") with { Doc = "a node's own: what it ended at stays until another plays - what has gone is gone", Capability = "animation_stay" },
		CUiKeys.Bool("back") with { Doc = "a node's own: played out while what it is `on` holds - a fact that is `yes`, a state - and back as it holds no longer, from where it stands", Capability = "animation_back" },
		CUiKeys.Block("then", r => r.AnimationSchema) with { Doc = "what plays after it, each under its kind's name" },
	};

	public static IReadOnlyList<CUiVariant> All { get; } = new[]
	{
		new CUiVariant("fade", new CUiSchema("fade", new[] { CUiKeys.Number("from", 0, 1), CUiKeys.Number("to", 0, 1), OfLayer }))
			{ Doc = "opacity, from and to; on a node's own, with `layer`, that layer's alpha" },
		new CUiVariant("slide", Moved("slide")) { Doc = "moved from or to an offset or an edge" },
		new CUiVariant("drop", Moved("drop")) { Doc = "moved from or to an offset or an edge" },
		new CUiVariant("rise", Moved("rise")) { Doc = "moved from or to an offset or an edge" },
		new CUiVariant("scale", new CUiSchema("scale", new[]
		{
			CUiKeys.Number("from"), CUiKeys.Number("to"), About,
		})) { Doc = "about its middle or a named point" },
		new CUiVariant("turn", new CUiSchema("turn", new[] { CUiKeys.Number("from"), CUiKeys.Number("to") })) { Doc = "degrees" },
		new CUiVariant("lean", new CUiSchema("lean", new[] { CUiKeys.Number("from", -85, 85), CUiKeys.Number("to", -85, 85) }))
			{ Doc = "a `lean` group's own: degrees leant further, from and to" },
		new CUiVariant("reveal", new CUiSchema("reveal", new[]
		{
			CUiKeys.Word("from", "top", "bottom", "left", "right", "strip") with { Doc = "a side, or the strip its deck last showed of it" },
			CUiKeys.Colour("colour") with { Doc = "what lies over what is uncovered, thinning as it ends" },
		})) { Doc = "uncovered from one side, or grown from the strip it was in its deck" },
		new CUiVariant("shade", new CUiSchema("shade", new[] { CUiKeys.Number("from", 0, 1), CUiKeys.Number("to", 0, 1) }))
			{ Doc = "darkened, by how much from and to" },
		new CUiVariant("shut", new CUiSchema("shut", new[]
		{
			About, CUiKeys.Length("width") with { Doc = "how high the line it is shut into is drawn" },
			CUiKeys.Length("glow") with { Doc = "how high the light round the line" },
			CUiKeys.Colour("colour"), CUiKeys.Colour("light") with { Doc = "the light's colour; the line's own, faint, where not given" },
			CUiKeys.Number("to_point", 0, 1) with { Doc = "the last share of its time, in which the line draws together to a point in its middle, as the picture of a tube switched off", Capability = "shut_point" },
		})) { Doc = "closed onto a line across it, which stands as it shuts" },
		new CUiVariant("sweep", new CUiSchema("sweep", new[] { CUiKeys.Name("rules"),
			CUiKeys.Name("layer") with { Doc = "on a node's own: the line of its style drawn out; with none its rule, its meter filled, or its number run up from nought" } }))
			{ Doc = "every rule with `sweep = yes` drawn out, or a node's own line" },
		new CUiVariant("stagger", new CUiSchema("stagger", new[]
		{
			CUiKeys.Time("step"), CUiKeys.Block("each", r => r.AnimationSchema),
		})) { Doc = "the window's children one after another, each with an animation given" },
		new CUiVariant("pulse", new CUiSchema("pulse", new[]
		{
			CUiKeys.Number("from", 0, 1), CUiKeys.Number("to", 0, 1), OfLayer,
		})) { Doc = "a node's opacity, or a layer's, between two and back each `time`, looping; run by the renderer, nothing drawn again" },
		new CUiVariant("flash", new CUiSchema("flash", new[] { CUiKeys.Colour("colour") })) { Doc = "a colour laid over and let go" },
		new CUiVariant("grow", new CUiSchema("grow", System.Array.Empty<CUiKey>()))
			{ Capability = "widens", Doc = "a panel's own way from its place to the room it takes as it is made wide (`widens`), and back" },
		new CUiVariant("sequence", new CUiSchema("sequence", System.Array.Empty<CUiKey>()))
			{ Doc = "others, one after another" },
		new CUiVariant("together", new CUiSchema("together", System.Array.Empty<CUiKey>()))
			{ Doc = "others, at once" },
	};

	private static CUiSchema Moved(string name) => new(name, new[]
	{
		Edge,
		CUiKeys.Either(CUiKeys.Word("to", "top", "bottom", "left", "right"), CUiKeys.Pair("to"), CUiKeys.Length("to")),
	});
}
