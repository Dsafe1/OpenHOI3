namespace OpenHOI3.Content.Ui.Shading;

/// <summary>A number or <c>true</c> or <c>false</c>, as written; its type is <c>int</c>, <c>float</c> or <c>bool</c>.</summary>
public sealed class CShadeLiteral : CShadeExpression
{
	public CShadeLiteral(int line, int column, string text, EShadeType type) : base(line, column)
	{
		Text = text;
		Type = type;
	}

	public string Text { get; }

	public EShadeType Type { get; }
}
