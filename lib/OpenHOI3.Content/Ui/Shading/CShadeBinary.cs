namespace OpenHOI3.Content.Ui.Shading;

/// <summary>Two operands and an operator between them; the line and column are the operator's.</summary>
public sealed class CShadeBinary : CShadeExpression
{
	public CShadeBinary(int line, int column, string op, CShadeExpression left, CShadeExpression right) : base(line, column)
	{
		Operator = op;
		Left = left;
		Right = right;
	}

	public string Operator { get; }

	public CShadeExpression Left { get; }

	public CShadeExpression Right { get; }
}
