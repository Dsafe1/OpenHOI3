using System.Collections.Generic;

namespace OpenHOI3.Interface.Pedia;

/// <summary>A chart on a page: what its values are, its lines' labels and colours (0 a side's, 1 the other's), and its points by date.</summary>
public sealed class CPediaChart
{
	public string Unit { get; init; } = "";

	public List<(string Label, int Colour)> Lines { get; } = new();

	/// <summary>Each point: its date, a day number, and a value for each line.</summary>
	public List<(int Day, long[] Values)> Points { get; } = new();
}
