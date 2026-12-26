namespace OpenHOI3.Content.Ui.Shading;

/// <summary><c>condition ? then : otherwise</c>; the line and column are the question mark's.</summary>
public sealed class CShadeConditional : CShadeExpression
{
	public CShadeConditional(int line, int column, CShadeExpression condition, CShadeExpression then, CShadeExpression otherwise)
		: base(line, column)
	{
		Condition = condition;
		Then = then;
		Otherwise = otherwise;
	}

	public CShadeExpression Condition { get; }

	public CShadeExpression Then { get; }

	public CShadeExpression Otherwise { get; }
}
