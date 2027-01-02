using System.Collections.Generic;

namespace OpenHOI3.Interface.Ui.Tables;

/// <summary>A table's columns laid (<see cref="CUiTableColumns"/>): each one's left and right, and whether the smaller type is used.</summary>
public sealed record CUiTableLaid(IReadOnlyList<(double Left, double Right)> Spans, bool Dense)
{
	/// <summary>How wide they are together: less than their room where none may be widened further, more where they are moved across.</summary>
	public double Width => Spans.Count == 0 ? 0 : Spans[^1].Right;
}
