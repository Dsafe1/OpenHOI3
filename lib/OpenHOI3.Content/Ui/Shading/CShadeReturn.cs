namespace OpenHOI3.Content.Ui.Shading;

/// <summary><c>return value;</c></summary>
public sealed class CShadeReturn : CShadeStatement
{
	public CShadeReturn(int line, int column, CShadeExpression? value) : base(line, column)
	{
		Value = value;
	}

	public CShadeExpression? Value { get; }
}
