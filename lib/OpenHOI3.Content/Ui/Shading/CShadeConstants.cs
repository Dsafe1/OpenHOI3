namespace OpenHOI3.Content.Ui.Shading;

/// <summary><c>const float FOOT = 0.25;</c> at the file's level.</summary>
public sealed class CShadeConstants : CShadeTopLevel
{
	public CShadeConstants(CShadeDeclaration declaration) : base(declaration.Line, declaration.Column)
	{
		Declaration = declaration;
	}

	public CShadeDeclaration Declaration { get; }
}
