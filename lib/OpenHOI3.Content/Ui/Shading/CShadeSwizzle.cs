namespace OpenHOI3.Content.Ui.Shading;

/// <summary>A vector's components picked by letters, <c>v.xy</c> or <c>c.rgb</c>; the line and column are the dot's.</summary>
public sealed class CShadeSwizzle : CShadeExpression
{
	public CShadeSwizzle(int line, int column, CShadeExpression target, string fields) : base(line, column)
	{
		Target = target;
		Fields = fields;
	}

	public CShadeExpression Target { get; }

	public string Fields { get; }
}
