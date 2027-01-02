namespace OpenHOI3.Content.Ui.Shading;

/// <summary>A parameter of one of the file's functions: always <c>in</c>, a copy the function may change.</summary>
public sealed class CShadeParameter : CShadeNode
{
	public CShadeParameter(int line, int column, EShadeType type, string name) : base(line, column)
	{
		Type = type;
		Name = name;
	}

	public EShadeType Type { get; }

	public string Name { get; }
}
