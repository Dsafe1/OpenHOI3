using System;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Styles;

/// <summary>
/// How much of a picture's own edges is left out before it is fitted (<c>crop</c>, <c>docs/mechanics/uilanguage.md</c>,
/// section 9.2): each in the picture's pixels, or a share of it.
/// </summary>
public sealed record CUiCrop((double Figure, bool Share) Top, (double Figure, bool Share) Right, (double Figure, bool Share) Bottom,
	(double Figure, bool Share) Left)
{
	/// <summary>As written: one for every side, or two or four of them as edges are.</summary>
	public static CUiCrop? Of(CUiValue? value, CUiLook look)
	{
		if (value?.Edges() is not { } edges)
		{
			return null;
		}
		(double, bool) Side(CUiValue side) => side.Form == EUiValueForm.Percent ? (side.Number / 100, true) : (look.NumberOf(side), false);
		return new CUiCrop(Side(edges[0]), Side(edges[1]), Side(edges[2]), Side(edges[3]));
	}

	/// <summary>What is kept of a picture so large, in shares of it.</summary>
	public CUiRect Kept(double width, double height)
	{
		static double Of((double Figure, bool Share) side, double whole) =>
			Math.Clamp(side.Share ? side.Figure : whole <= 0 ? 0 : side.Figure / whole, 0, 1);
		double left = Of(Left, width), top = Of(Top, height);
		return new CUiRect(left, top, Math.Max(0, 1 - left - Of(Right, width)), Math.Max(0, 1 - top - Of(Bottom, height)));
	}
}
