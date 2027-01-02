namespace OpenHOI3.Content.Ui.Shading;

/// <summary><c>if (condition) then else otherwise</c>.</summary>
public sealed class CShadeIf : CShadeStatement
{
	public CShadeIf(int line, int column, CShadeExpression condition, CShadeStatement then, CShadeStatement? otherwise,
		int elseLine) : base(line, column)
	{
		Condition = condition;
		Then = then;
		Otherwise = otherwise;
		ElseLine = elseLine;
	}

	public CShadeExpression Condition { get; }

	public CShadeStatement Then { get; }

	public CShadeStatement? Otherwise { get; }

	/// <summary>The line of the <c>else</c>, nought where there is none.</summary>
	public int ElseLine { get; }
}
