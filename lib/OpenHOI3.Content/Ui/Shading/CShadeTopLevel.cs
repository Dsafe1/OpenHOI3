namespace OpenHOI3.Content.Ui.Shading;

/// <summary>What stands at a file's level after its head: a parameter, constants, or a function.</summary>
public abstract class CShadeTopLevel : CShadeNode
{
	protected CShadeTopLevel(int line, int column) : base(line, column)
	{
	}
}
