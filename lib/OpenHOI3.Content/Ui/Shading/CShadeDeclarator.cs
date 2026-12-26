namespace OpenHOI3.Content.Ui.Shading;

/// <summary>One name a declaration makes, with its initial value where it has one.</summary>
public sealed class CShadeDeclarator : CShadeNode
{
	public CShadeDeclarator(int line, int column, string name, CShadeExpression? initialiser) : base(line, column)
	{
		Name = name;
		Initialiser = initialiser;
	}

	public string Name { get; }

	public CShadeExpression? Initialiser { get; }
}
