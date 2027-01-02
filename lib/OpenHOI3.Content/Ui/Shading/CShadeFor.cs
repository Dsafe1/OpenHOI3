namespace OpenHOI3.Content.Ui.Shading;

/// <summary><c>for (init; condition; step) body</c>, each part as written; the checker holds it to the loop rule.</summary>
public sealed class CShadeFor : CShadeStatement
{
	public CShadeFor(int line, int column, CShadeStatement? init, CShadeExpression? condition, CShadeExpression? step,
		CShadeStatement body) : base(line, column)
	{
		Init = init;
		Condition = condition;
		Step = step;
		Body = body;
	}

	public CShadeStatement? Init { get; }

	public CShadeExpression? Condition { get; }

	public CShadeExpression? Step { get; }

	public CShadeStatement Body { get; }
}
