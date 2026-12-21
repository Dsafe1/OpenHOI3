namespace OpenHOI3.Content.Ui.Shading;

/// <summary>An expression of a <c>.shade</c> file.</summary>
public abstract class CShadeExpression : CShadeNode
{
	protected CShadeExpression(int line, int column) : base(line, column)
	{
	}
}
