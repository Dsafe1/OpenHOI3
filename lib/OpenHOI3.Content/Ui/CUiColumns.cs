using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A set of columns a list's head and its every row share (<c>docs/mechanics/uilanguage.md</c>, section 10.1), declared
/// once; its widths worked out by the node that owns it, from its own width.
/// </summary>
public sealed class CUiColumns : CUiDeclaration
{
	public CUiColumns(string name, CUiProps props, IReadOnlyList<CUiColumn> columns, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
		Columns = columns;
	}

	public override string Keyword => "columns";

	public IReadOnlyList<CUiColumn> Columns { get; }
}
