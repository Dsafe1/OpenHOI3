namespace OpenHOI3.Content.Ui.Shading;

/// <summary>A statement of a function's body.</summary>
public abstract class CShadeStatement : CShadeNode
{
	protected CShadeStatement(int line, int column) : base(line, column)
	{
	}
}
