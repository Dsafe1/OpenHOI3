using System.Numerics;

namespace OpenHOI3.Interface.Ledger;

/// <summary>
/// Where a ledger pie and what stands about it go, from the positions of <c>hoi3ledger.gui</c> as the original reads
/// them (<c>docs/mechanics/statistics.md</c>, section 4). Everything is measured from one point, the screen's middle
/// less the pie's own offset; a position the file lacks has a figure of the original's code in its place.
/// </summary>
public static class CLedgerPiePlacement
{
	/// <summary>How wide the line of a slice's colour beside its label is drawn: a block, not a stroke.</summary>
	public const float BarWidth = 10f;

	/// <summary>The pie's point: the screen's middle less its <c>pie_..._offset</c>, so that a larger offset is further up and left.</summary>
	public static Vector2 Point(Vector2 screenMiddle, Vector2 offset) => screenMiddle - offset;

	/// <summary>The circle's middle: under the point by the pie's size down, its radii the size.</summary>
	public static Vector2 Middle(Vector2 point, Vector2 size) => new(point.X, point.Y + size.Y);

	/// <summary>The heading's corner, by <c>pie_header_offset</c>.</summary>
	public static Vector2 Heading(Vector2 point, Vector2? headerOffset) => point + (headerOffset ?? new Vector2(-70f, -170f));

	/// <summary>
	/// A label's corner, by <c>pie_text_offset</c>, back by the pie's size across and down by the labels before it.
	/// </summary>
	/// <param name="run">The heights of the labels before this one, added.</param>
	public static Vector2 Label(Vector2 point, Vector2 size, Vector2? textOffset, float run) => textOffset is { } offset
		? new Vector2(point.X + offset.X - size.X, point.Y + offset.Y + run)
		: new Vector2(point.X - size.X + 30f, point.Y + run - 140f);

	/// <summary>
	/// The two ends of the line in a slice's colour beside its label, by <c>pie_line_offset</c> and
	/// <c>pie_line_offset_two</c>: both at the second's height - the first's is not used, in the original as here.
	/// </summary>
	public static (Vector2 From, Vector2 To) Bar(Vector2 point, Vector2 size, Vector2? lineOffset, Vector2? lineOffsetTwo, float run)
	{
		Vector2 from = lineOffset is { } first && lineOffsetTwo is { } height
			? new Vector2(point.X + first.X - size.X, point.Y + height.Y + run)
			: new Vector2(point.X - size.X + 10f, point.Y + run - 132f);
		Vector2 to = lineOffsetTwo is { } second
			? new Vector2(point.X + second.X - size.X, point.Y + second.Y + run)
			: new Vector2(point.X - size.X + 15f, point.Y + run - 132f);
		return (from, to);
	}
}
