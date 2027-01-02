using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The functions an expression may call (<c>docs/mechanics/uilanguage.md</c>, section 7): <c>min</c>, <c>max</c>,
/// <c>clamp</c> and <c>round</c> as CSS's <c>calc()</c> means them; <c>mix</c> as CSS's <c>color-mix(in srgb)</c>,
/// premultiplied; <c>alpha</c>, <c>lighten</c> and <c>darken</c> ours.
/// </summary>
public static class CUiFunctions
{
	private const EUiExprType N = EUiExprType.Number;
	private const EUiExprType C = EUiExprType.Colour;

	public static IReadOnlyList<CUiFunction> All { get; } = new[]
	{
		new CUiFunction("min", new[] { N, N }, N) { MoreOfLast = true, Doc = "the least of its arguments" },
		new CUiFunction("max", new[] { N, N }, N) { MoreOfLast = true, Doc = "the greatest of its arguments" },
		new CUiFunction("clamp", new[] { N, N, N }, N) { Doc = "`clamp(x, low, high)`" },
		new CUiFunction("round", new[] { N }, N) { Doc = "to the nearest whole number, a half going up" },
		new CUiFunction("mix", new[] { C, C, N }, C) { Doc = "`mix(a, b, share)`: CSS's color-mix in srgb, premultiplied" },
		new CUiFunction("alpha", new[] { C, N }, C) { Doc = "a colour's own alpha times the share" },
		new CUiFunction("lighten", new[] { C, N }, C) { Doc = "red, green and blue the share of the way to white, the alpha kept" },
		new CUiFunction("darken", new[] { C, N }, C) { Doc = "red, green and blue the share of the way to black, the alpha kept" },
	};
}
