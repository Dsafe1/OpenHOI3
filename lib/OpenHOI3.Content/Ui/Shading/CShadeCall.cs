using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>A call by name: a constructor (<c>vec2(...)</c>), a built-in function, or one of the file's own.</summary>
public sealed class CShadeCall : CShadeExpression
{
	public CShadeCall(int line, int column, string name, IReadOnlyList<CShadeExpression> arguments) : base(line, column)
	{
		Name = name;
		Arguments = arguments;
	}

	public string Name { get; }

	public IReadOnlyList<CShadeExpression> Arguments { get; }
}
