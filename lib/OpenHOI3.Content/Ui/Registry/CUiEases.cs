using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The eases, the standard set taken whole and once (<c>docs/mechanics/uilanguage.md</c>, section 14), so that no one
/// ease ever needs a row of its own: <c>linear</c>, and the ten families usually called Penner's, each in, out and in
/// and out. <c>cubic_bezier</c> and <c>steps</c> are written in a block (<see cref="Block"/>).
/// </summary>
public static class CUiEases
{
	public static readonly string[] Families =
		{ "sine", "quad", "cubic", "quart", "quint", "expo", "circ", "back", "elastic", "bounce" };

	public static IReadOnlyList<string> Names { get; } = new[] { "linear" }
		.Concat(Families.SelectMany(family => new[] { "in_" + family, "out_" + family, "in_out_" + family }))
		.ToArray();

	public static readonly CUiSchema Block = new("an ease", new[]
	{
		CUiKeys.List("cubic_bezier", CUiValueTypes.Number) with { Doc = "CSS's four numbers: `{ x1 y1 x2 y2 }`" },
		CUiKeys.Integer("steps", least: 1),
	});
}
