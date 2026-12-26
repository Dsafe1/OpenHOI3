using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// A name as the checker found it declared: what it is, its type, where, and for a constant its value where it could be
/// worked out. A picture param stands under its own name and under its blurred read's, <see cref="Blurred"/> marking
/// the second.
/// </summary>
public sealed class CShadeSymbol
{
	public CShadeSymbol(string name, EShadeSymbolKind kind, EShadeType type, int line, int column)
	{
		Name = name;
		Kind = kind;
		Type = type;
		Line = line;
		Column = column;
	}

	public string Name { get; }

	public EShadeSymbolKind Kind { get; }

	public EShadeType Type { get; }

	public int Line { get; }

	public int Column { get; }

	public CShadeParam? Param { get; init; }

	public CShadeFunction? Function { get; init; }

	public CShadeBuiltIn? BuiltIn { get; init; }

	public bool Blurred { get; init; }

	/// <summary>A constant's value, its components in order, where the checker could work it out.</summary>
	public IReadOnlyList<double>? Value { get; set; }

	public bool Used { get; set; }
}
