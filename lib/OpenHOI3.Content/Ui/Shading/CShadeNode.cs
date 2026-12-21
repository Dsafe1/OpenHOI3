namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// A piece of a <c>.shade</c> file's tree, with the line and the column it starts at. Compared by reference: the
/// checker keeps what it found of each piece - its type, the name it means - against the piece itself.
/// </summary>
public abstract class CShadeNode
{
	protected CShadeNode(int line, int column)
	{
		Line = line;
		Column = column;
	}

	public int Line { get; }

	public int Column { get; }
}
