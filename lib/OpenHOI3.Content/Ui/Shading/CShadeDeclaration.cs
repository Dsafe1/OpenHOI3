using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary><c>float a = 1.0, b;</c> or <c>const float A = 1.0;</c>, in a function or at the file's level.</summary>
public sealed class CShadeDeclaration : CShadeStatement
{
	public CShadeDeclaration(int line, int column, bool isConst, EShadeType type, IReadOnlyList<CShadeDeclarator> declarators)
		: base(line, column)
	{
		IsConst = isConst;
		Type = type;
		Declarators = declarators;
	}

	public bool IsConst { get; }

	public EShadeType Type { get; }

	public IReadOnlyList<CShadeDeclarator> Declarators { get; }
}
