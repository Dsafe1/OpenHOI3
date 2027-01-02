using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The registry's value types and the token groups a reference in each one's place may name
/// (<c>docs/mechanics/uilanguage.md</c>, sections 7 and 8.1). A new type is a row here and its reading in
/// <c>CUiValueReader</c>.
/// </summary>
public static class CUiValueTypes
{
	public static readonly CUiValueType Number = new("number", EUiType.Number)
	{
		TokenGroups = new[] { "number" }, Doc = "a figure: `0.62`, `@number.dim`, or a quoted expression",
	};

	public static readonly CUiValueType Integer = new("whole number", EUiType.Integer)
	{
		TokenGroups = new[] { "number" }, Doc = "a whole number",
	};

	public static readonly CUiValueType Time = new("time", EUiType.Time)
	{
		TokenGroups = new[] { "number" }, Doc = "seconds",
	};

	public static readonly CUiValueType Length = new("length", EUiType.Length)
	{
		TokenGroups = new[] { "size", "number" },
		Doc = "canvas units: `12`, `@size.gap`, `fill`, `fit`, `40%`, or a quoted expression",
	};

	public static readonly CUiValueType Colour = new("colour", EUiType.Colour)
	{
		TokenGroups = new[] { "colour" }, TakesBlock = true,
		Doc = "`\"#RRGGBBAA\"`, `\"#RRGGBB\"`, `{ r g b a }`, `{ r g b }`, `@colour.x`, or a quoted expression",
	};

	public static readonly CUiValueType Bool = new("yes or no", EUiType.Bool) { Doc = "`yes` or `no`" };

	public static readonly CUiValueType Word = new("word", EUiType.Word) { Doc = "one of the key's words" };

	public static readonly CUiValueType Name = new("name", EUiType.Name) { Doc = "an element's, a style's, a template's name" };

	public static readonly CUiValueType Text = new("text", EUiType.Text)
	{
		Doc = "a localisation key, or a quoted text with bindings",
	};

	public static readonly CUiValueType Sound = new("sound", EUiType.Sound)
	{
		TokenGroups = new[] { "sound" }, Doc = "`@sound.x`, a name of the game's `sound.sfx` or a file of the mod's",
	};

	public static readonly CUiValueType TextStyle = new("way of writing", EUiType.TextStyle)
	{
		TokenGroups = new[] { "text" }, Doc = "a `text` token: `@text.body`",
	};

	public static readonly CUiValueType Motion = new("motion", EUiType.Motion)
	{
		TokenGroups = new[] { "motion" }, TakesBlock = true,
		Doc = "`@motion.x`, `{ time = 0.24 ease = out_cubic }` or `{ approach = 12 }`",
	};

	public static readonly CUiValueType Ease = new("ease", EUiType.Ease)
	{
		TakesBlock = true, Doc = "an ease's name, `{ cubic_bezier = { x1 y1 x2 y2 } }` or `{ steps = n }`",
	};

	public static readonly CUiValueType Edges = new("edges", EUiType.Edges)
	{
		TokenGroups = new[] { "size", "number" }, TakesBlock = true,
		Doc = "`10`, `{ 10 12 }` (upper-and-lower, sides) or `{ 4 12 8 12 }` (upper, right, lower, left)",
	};

	public static readonly CUiValueType Pair = new("pair", EUiType.Pair)
	{
		TokenGroups = new[] { "size", "number" }, TakesBlock = true, TakesScalar = false, Doc = "`{ x y }`",
	};

	public static readonly CUiValueType List = new("list", EUiType.List)
	{
		TakesBlock = true, TakesScalar = false, Doc = "values in braces",
	};

	public static readonly CUiValueType Block = new("block", EUiType.Block)
	{
		TakesBlock = true, TakesScalar = false, Doc = "keys in braces",
	};

	public static readonly CUiValueType Nodes = new("block of nodes", EUiType.Nodes)
	{
		TakesBlock = true, TakesScalar = false, Doc = "nodes in braces",
	};

	public static readonly CUiValueType Any = new("value", EUiType.Any)
	{
		TakesBlock = true, Doc = "anything, checked where it is used",
	};

	/// <summary>Every row, for the registry.</summary>
	public static IReadOnlyList<CUiValueType> All { get; } = new[]
	{
		Number, Integer, Time, Length, Colour, Bool, Word, Name, Text, Sound, TextStyle, Motion, Ease, Edges, Pair, List,
		Block, Nodes, Any,
	};
}
