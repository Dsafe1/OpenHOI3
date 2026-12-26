using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Shading;

/// <summary>
/// A <c>.shade</c> file as read: its head - the language's version, its <c>blend</c>, whether it <c>reads screen</c> -
/// and its parameters, constants and functions in the order written, with what the reader found wrong. A file with any
/// error among <see cref="Problems"/> goes no further (section 15.4).
/// </summary>
public sealed class CShadeFile
{
	public CShadeFile(string path, int version, EShadeBlend blend, bool readsScreen, IReadOnlyList<CShadeTopLevel> items,
		IReadOnlyList<CShadeProblem> problems)
	{
		Path = path;
		Version = version;
		Blend = blend;
		ReadsScreen = readsScreen;
		Items = items;
		Problems = problems;
	}

	public string Path { get; }

	/// <summary>The number on the <c>shade</c> line; nought where there was none.</summary>
	public int Version { get; }

	public EShadeBlend Blend { get; }

	public bool ReadsScreen { get; }

	public IReadOnlyList<CShadeTopLevel> Items { get; }

	public IReadOnlyList<CShadeProblem> Problems { get; }
}
