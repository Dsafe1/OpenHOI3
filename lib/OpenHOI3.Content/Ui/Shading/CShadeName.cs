namespace OpenHOI3.Content.Ui.Shading;

/// <summary>A name read as a value: a local, a parameter, a constant or a built-in input.</summary>
public sealed class CShadeName : CShadeExpression
{
	public CShadeName(int line, int column, string name) : base(line, column)
	{
		Name = name;
	}

	public string Name { get; }
}
