namespace OpenHOI3.Content.Ui.Shading;

/// <summary>An expression standing as a statement: an assignment, <c>i++</c>.</summary>
public sealed class CShadeExpressionStatement : CShadeStatement
{
	public CShadeExpressionStatement(int line, int column, CShadeExpression expression) : base(line, column)
	{
		Expression = expression;
	}

	public CShadeExpression Expression { get; }
}
