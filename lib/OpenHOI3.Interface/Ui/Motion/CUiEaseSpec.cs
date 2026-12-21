using System.Linq;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// An ease as written (<c>docs/mechanics/uilanguage.md</c>, section 14): a word of the standard set - <c>linear</c>, and
/// the ten families each <c>in_</c>, <c>out_</c> and <c>in_out_</c> - or <c>{ cubic_bezier = { x1 y1 x2 y2 } }</c>, or
/// <c>{ steps = n }</c>. Evaluated by <see cref="CUiEase"/>.
/// </summary>
public sealed record CUiEaseSpec(string Name)
{
	public static readonly CUiEaseSpec Linear = new("linear");

	/// <summary>CSS's four numbers, for <c>cubic_bezier</c>.</summary>
	public (double X1, double Y1, double X2, double Y2)? Bezier { get; init; }

	/// <summary>The count, for <c>steps</c>.</summary>
	public int Steps { get; init; }

	public static CUiEaseSpec Of(CUiValue? value)
	{
		if (value is null)
		{
			return Linear;
		}
		if (value.Form == EUiValueForm.Word || value.Form == EUiValueForm.Text)
		{
			return new CUiEaseSpec(value.Text.ToLowerInvariant());
		}
		if (value.Block is { } block)
		{
			if (block.Get("cubic_bezier") is { Items.Count: 4 } bezier)
			{
				double[] n = bezier.Items.Select(item => item.Number).ToArray();
				return new CUiEaseSpec("cubic_bezier") { Bezier = (n[0], n[1], n[2], n[3]) };
			}
			if (block.Get("steps") is { } steps)
			{
				return new CUiEaseSpec("steps") { Steps = (int)steps.Number };
			}
		}
		return Linear;
	}
}
