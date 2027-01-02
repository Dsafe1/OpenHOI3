namespace OpenHOI3.Interface.Ui.Tables;

/// <summary>
/// The room a table's columns are laid in (<see cref="CUiTableColumns"/>) and how far each may go: the width, and the least a column of
/// words is kept to, the first - the names - and any other.
/// </summary>
public sealed record CUiTableRoom(double Width, double LeastNames, double LeastWords)
{
	/// <summary>The most the names, another column of words and one of figures are widened to by room to spare: figures by none, and the words by all of it, where not given.</summary>
	public double MostNames { get; init; } = double.PositiveInfinity;

	public double MostWords { get; init; } = double.PositiveInfinity;

	public double MostFigures { get; init; }

	/// <summary>The room kept after a column of figures that one of words follows: the one ends where the other begins.</summary>
	public double After { get; init; }

	/// <summary>Whether what cannot be read in the width runs past it, to be moved across, rather than being narrowed.</summary>
	public bool Across { get; init; }

	/// <summary>Whether room that no column takes stands between them, so that the last ends where the table does; past the last where not.</summary>
	public bool Between { get; init; }
}
