using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>A function of the file's own, <c>vec4 surface()</c> among them.</summary>
public sealed class CShadeFunction : CShadeTopLevel
{
	public CShadeFunction(int line, int column, EShadeType returnType, string name, IReadOnlyList<CShadeParameter> parameters,
		CShadeBlock body) : base(line, column)
	{
		ReturnType = returnType;
		Name = name;
		Parameters = parameters;
		Body = body;
	}

	public EShadeType ReturnType { get; }

	public string Name { get; }

	public IReadOnlyList<CShadeParameter> Parameters { get; }

	public CShadeBlock Body { get; }
}
