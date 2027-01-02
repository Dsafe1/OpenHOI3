namespace OpenHOI3.Content.Ui.Shading;

/// <summary><c>a[i]</c>, read so that the checker can say it is not in the language.</summary>
public sealed class CShadeIndex : CShadeExpression
{
	public CShadeIndex(int line, int column, CShadeExpression target, CShadeExpression index) : base(line, column)
	{
		Target = target;
		Index = index;
	}

	public CShadeExpression Target { get; }

	public CShadeExpression Index { get; }
}
