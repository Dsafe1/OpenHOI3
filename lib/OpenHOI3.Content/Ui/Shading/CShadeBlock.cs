using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary><c>{ ... }</c>: statements in a scope of their own.</summary>
public sealed class CShadeBlock : CShadeStatement
{
	public CShadeBlock(int line, int column, IReadOnlyList<CShadeStatement> statements, int endLine) : base(line, column)
	{
		Statements = statements;
		EndLine = endLine;
	}

	public IReadOnlyList<CShadeStatement> Statements { get; }

	/// <summary>The line of the closing brace.</summary>
	public int EndLine { get; }
}
