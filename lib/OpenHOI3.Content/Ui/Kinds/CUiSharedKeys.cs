using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// The keys many kinds share (<c>docs/mechanics/uilanguage.md</c>, sections 9.4, 10, 13, 14.1 and 16): every node's, a
/// child's own (read by its parent), a container's, a text's and an element's. A kind's schema is made of these and its
/// own; a key added here is added to every kind that takes the set.
/// </summary>
public static class CUiSharedKeys
{
	/// <summary>The seven points of the original's <c>orientation</c>, by which a child of a <c>free</c> is placed (section 10.1).</summary>
	public static readonly string[] Points =
		{ "upper_left", "upper_right", "lower_left", "lower_right", "centre_up", "centre_down", "centre" };

	/// <summary>
	/// <c>align</c>: across a container's direction for its children, for a child against its parent, and for a text
	/// its words' (sections 9.4 and 10.1) - one key, all their words.
	/// </summary>
	public static readonly CUiKey Align = CUiKeys.Word("align", "start", "centre", "end", "stretch", "left", "right");

	public static readonly CUiSchema HitBlock = new("a hit area", new[] { CUiKeys.Length("grow") });

	public static readonly CUiKey Hit = CUiKeys.Either(
		CUiKeys.Word("hit", "none", "parent"),
		CUiKeys.Block("hit", _ => HitBlock)) with { Doc = "`none`, `parent`, or `{ grow = 4 }` (section 16)" };

	/// <summary>An action, or several (section 13.5): <c>press = "cancel_button"</c> or <c>press = { set = { tab = goals } }</c>.</summary>
	/// <para>A <c>key</c>'s and a veil's are done by the surface that draws them; any other node's <c>on_press</c> - an
	/// element's, passing its press on - is not built, and waits at a later version.</para>
	public static CUiKey Press(string name, bool done = false) => CUiKeys.Either(
		CUiKeys.Name(name),
		CUiKeys.Block(name, r => r.ActionsSchema)) with
		{
			Doc = "an element's name to press, or a block of actions", Since = done ? CUiVersion.First : CUiVersion.Later,
		};

	/// <summary>Every node's.</summary>
	public static IReadOnlyList<CUiKey> NodeKeys { get; } = new[]
	{
		CUiKeys.Name("name"),
		CUiKeys.Name("style"),
		CUiKeys.Name("stands_on") with { Doc = "the theme's ground it and all that is in it stand on; `none` the theme's own", Capability = "ground" },
		CUiKeys.Block("layers", r => r.LayersSchema) with { Doc = "keys of its own laid over its style's layers, by their names" },
		new CUiKey("when") { Types = new[] { CUiValueTypes.Block }, Block = r => r.ConditionsSchema, IsWhen = true, Repeats = true },
		CUiKeys.Block("animate", r => r.AnimationSchema) with { Repeats = true },
		CUiKeys.Integer("order"),
		Hit,
		CUiKeys.Bool("over"),
		CUiKeys.Name("states_of") with { Doc = "an element of the window's, or a named container, whose states its face follows" },
		CUiKeys.Number("opacity", 0, 1) with { Default = "1", Bindable = true },
		CUiKeys.Text("tooltip") with { Bindable = true, Doc = "words of the mod's for the engine's tooltip while the pointer is over it; it takes no pointer for them", Capability = "part_tooltip" },
		CUiKeys.Word("snap", "pixel", "unit", "none") with { Default = "pixel" },
		CUiKeys.Word("moving", "snapped", "unsnapped") with { Default = "unsnapped" },
		Press("on_press"),
	};

	/// <summary>Where a part of a marker stands in its second view, the one from far off (section 11.7).</summary>
	public static readonly CUiSchema FarBlock = new("a far view", new[]
	{
		CUiKeys.Point("at") with { Doc = "from the upper left corner of what holds it; its middle where it is where not given" },
		CUiKeys.Point("size") with { Doc = "its size there: a plate is narrowed, its corners and its lines as they are; anything else is scaled" },
		CUiKeys.Number("opacity", 0, 1) with { Default = "1" },
	});

	/// <summary>A child's own, read by its parent (section 10.1), and where a <c>free</c> or a <c>grid</c> places it.</summary>
	public static IReadOnlyList<CUiKey> ChildKeys { get; } = new[]
	{
		CUiKeys.Length("width"),
		CUiKeys.Length("height"),
		CUiKeys.Length("least_width"),
		CUiKeys.Length("most_width"),
		CUiKeys.Length("least_height"),
		CUiKeys.Length("most_height"),
		CUiKeys.Number("grow", least: 0) with { Default = "1" },
		CUiKeys.Bool("yields") with { Default = "no", Doc = "it gives way before its neighbours where there is too little room for them all", Capability = "yields" },
		CUiKeys.Edges("margin"),
		Align,
		CUiKeys.Either(CUiKeys.Bool("shown"), CUiKeys.Integer("shown", least: 0)) with { Bindable = true },
		CUiKeys.Point("at"),
		CUiKeys.Word("from", Points),
		CUiKeys.Point("size"),
		CUiKeys.Length("left"),
		CUiKeys.Length("right"),
		CUiKeys.Length("top"),
		CUiKeys.Length("bottom"),
		CUiKeys.Number("turn") with { Bindable = true, Doc = "turned about its middle, in degrees clockwise" },
		CUiKeys.Integer("span", least: 1) with { Default = "1" },
		CUiKeys.Name("col"),
		CUiKeys.Block("far", _ => FarBlock) with { Doc = "in a marker of two `views`: where it stands in the one from far off", Capability = "marker_views" },
		CUiKeys.Word("seen_from", "both", "near", "far") with { Default = "both", Doc = "in a marker of two `views`: the one it is seen in, gone in the other", Capability = "marker_views" },
	};

	/// <summary>A panel made as large as the room it stands in (section 10.4): what a container, and a <c>use</c> of a template of one, says of it.</summary>
	public static IReadOnlyList<CUiKey> WideKeys { get; } = new[]
	{
		CUiKeys.Either(CUiKeys.Bool("widens"), CUiWindowKind.Animation("widens")) with
			{ Doc = "the action `widen` of its name makes it as large as the `wide_area` it stands in, and back: by a `grow`, or at once with `yes`", Capability = "widens" },
		CUiKeys.Name("wide_style") with { Doc = "the plate laid under it while it is on its way, over what it passes", Capability = "widens" },
	};

	/// <summary>Every container's (section 10.1), with <c>each</c> and its <c>key</c> (13.3) and <c>walk</c> (16).</summary>
	public static IReadOnlyList<CUiKey> ContainerKeys { get; } = new[]
	{
		CUiKeys.Edges("pad"),
		CUiKeys.Length("gap"),
		CUiKeys.Either(CUiKeys.Bool("clip"), CUiKeys.Word("clip", "shape"))
			with
			{
				WordCapabilities = new Dictionary<string, string> { ["shape"] = "clip_shape" },
				// Cut at the bounding rectangle: a mask's buffer is not built (src/Ui).
				WordSince = new Dictionary<string, CUiVersion> { ["shape"] = CUiVersion.Later },
			},
		CUiKeys.Name("block"),
		CUiKeys.Bool("walk") with { Doc = "the arrows move a choice among what is pressed in it, Enter and Space press it" },
		CUiKeys.Text("each") with { Doc = "a list in the page's data, `\"data.focuses\"`: what it holds is made once for every entry, `item`" },
		CUiKeys.Text("key") with { Doc = "what tells one entry of an `each` from another, `\"item.key\"`; its place where not given" },
		CUiKeys.Integer("samples", 0, 64) with { Default = "2", Doc = "how many entries the check makes of an `each`" },
		CUiKeys.Bool("wide_area") with { Doc = "the room a panel in it that `widens` is made as large as; the window's own where none says it is", Capability = "widens" },
	}.Concat(WideKeys).ToList();

	/// <summary>A text's (section 9.4), and how it shows a change (14.1).</summary>
	/// <summary>Words that are no key of the localisation though the mod has one of that name: a country's tag.</summary>
	public static CUiKey Verbatim => CUiKeys.Bool("verbatim") with
	{
		Default = "no", Doc = "the words shown as they come, not looked up in the localisation: a country's tag is a key of it too", Capability = "text_verbatim",
	};

	public static IReadOnlyList<CUiKey> TextKeys { get; } = new[]
	{
		CUiKeys.TextStyle("as"),
		CUiKeys.Colour("colour") with { Bindable = true },
		CUiKeys.Either(CUiKeys.Number("size", least: 0), CUiKeys.Point("size")),
		Align,
		CUiKeys.Word("valign", "top", "centre", "bottom"),
		CUiKeys.Number("spacing"),
		CUiKeys.Number("leading", least: 0) with { Doc = "units from line to line at its full size; the typeface's own where not given" },
		CUiKeys.Word("case", "upper", "as_written"),
		CUiKeys.Integer("lines", least: 1),
		CUiKeys.Integer("text_columns", least: 1) with { Default = "1", Doc = "its lines set in so many columns, each `lines` deep before the next is begun, or all alike" },
		CUiKeys.Number("text_gap", least: 0) with { Default = "12", Doc = "the room between two of them" },
		CUiKeys.Text("text_pairs") with { Doc = "a sign each of its lines is parted at, what follows it set at the line's right: ` : `" },
		CUiKeys.Number("text_pictures", least: 0) with { Doc = "the size of a text whose pictures - counters, flags - its own are as large as; its own size where not given" },
		CUiKeys.Word("fit", "shrink", "ellipsis", "wrap", "clip", "overflow"),
		CUiKeys.Number("least", least: 0),
		CUiKeys.Number("step", least: 0) with { Default = "1" },
		CUiKeys.Word("codes", "keep", "strip", "theme") with { Default = "keep" },
		CUiKeys.Word("figures", "tabular", "as_drawn"),
		CUiKeys.Integer("number", least: 1) with { Default = "1" },
		CUiKeys.Block("change", r => r.ChangeSchema),
		CUiKeys.Text("sample"),
		Verbatim,
	};

	/// <summary>Every element's (section 10.3).</summary>
	public static IReadOnlyList<CUiKey> ElementKeys { get; } = new[]
	{
		CUiKeys.Word("draw", "face", "own", "both"),
		CUiKeys.Word("fit", "stretch", "contain", "cover", "none", "scale_down", "as_declared"),
		CUiKeys.Bool("keeps_room") with { Doc = "its place kept in the layout while its screen hides it" },
		CUiKeys.Name("material"),
		CUiKeys.Text("tooltip") with { Bindable = true, Doc = "words of the mod's for the engine's tooltip, where its screen says nothing of it" },
		CUiKeys.Text("off_tooltip") with { Bindable = true, Doc = "why it is off, in the mod's words: under what is said of it while it is", Capability = "off_tooltip" },
	};

	/// <summary>A schema of these sets, in order: a later key of one name stands before an earlier.</summary>
	public static CUiSchema Of(string name, bool takesNodes, params IEnumerable<CUiKey>[] sets)
	{
		return new CUiSchema(name, sets.SelectMany(set => set)) { TakesNodes = takesNodes };
	}
}
