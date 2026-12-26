namespace OpenHOI3.Content.Ui.Shading;

/// <summary>An assignment, <c>=</c> or an operator's (<c>+=</c>...); the line and column are the operator's.</summary>
public sealed class CShadeAssign : CShadeExpression
{
	public CShadeAssign(int line, int column, string op, CShadeExpression target, CShadeExpression value) : base(line, column)
	{
		Operator = op;
		Target = target;
		Value = value;
	}

	public string Operator { get; }

	public CShadeExpression Target { get; }

	public CShadeExpression Value { get; }
}
