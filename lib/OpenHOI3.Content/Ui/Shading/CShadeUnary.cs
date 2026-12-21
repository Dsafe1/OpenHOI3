namespace OpenHOI3.Content.Ui.Shading;

/// <summary>An operator on one operand: <c>-x</c>, <c>!b</c>, <c>++i</c>, or with <see cref="Postfix"/> <c>i++</c>.</summary>
public sealed class CShadeUnary : CShadeExpression
{
	public CShadeUnary(int line, int column, string op, CShadeExpression operand, bool postfix) : base(line, column)
	{
		Operator = op;
		Operand = operand;
		Postfix = postfix;
	}

	public string Operator { get; }

	public CShadeExpression Operand { get; }

	public bool Postfix { get; }
}
