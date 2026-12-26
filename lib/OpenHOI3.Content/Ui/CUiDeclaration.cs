using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A named definition of a file's top level (<c>docs/mechanics/uilanguage.md</c>, section 6): a theme, a style, a
/// template, a window... taken from the frontmost layer that has one of its kind and name, names compared without
/// regard to case. Its keys are kept as read, beside what its class makes of them.
/// </summary>
public abstract class CUiDeclaration
{
	protected CUiDeclaration(string name, CUiProps props, string file, int line, int layer)
	{
		Name = name;
		Props = props;
		File = file;
		Line = line;
		Layer = layer;
	}

	public string Name { get; }

	public CUiProps Props { get; }

	public string File { get; }

	public int Line { get; }

	/// <summary>The layer it came from, nought the frontmost.</summary>
	public int Layer { get; }

	/// <summary>The top-level key it is declared by: <c>window</c>, <c>style</c>...</summary>
	public abstract string Keyword { get; }

	public override string ToString() => $"{Keyword} {Name}";
}
