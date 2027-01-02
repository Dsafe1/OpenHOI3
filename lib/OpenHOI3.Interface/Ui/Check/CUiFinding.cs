using OpenHOI3.Content;

namespace OpenHOI3.Interface.Ui.Check;

/// <summary>
/// One finding of the check (<c>docs/mechanics/uilanguage.md</c>, section 20.2): what it is, the window, the node's name
/// where it has one, the file and line it was written on, and the finding in words - one line each, as the tool writes them.
/// </summary>
public sealed record CUiFinding(EUiFinding Kind, string Window, string Name, string Message)
{
	public string File { get; init; } = "";

	public int Line { get; init; }

	/// <summary>Whether it alone gates nothing: <c>close</c>, <c>not themeable</c> and <c>no sample</c> (the tool's exit ignores them).</summary>
	public bool IsNote => Kind is EUiFinding.Close or EUiFinding.NotThemeable or EUiFinding.NoSample or EUiFinding.HardToRead;

	public override string ToString() =>
		(File.Length > 0 ? CDiagnostics.Located(File, Line, "") : "") + $"{Kind.ToString().ToLowerInvariant()}: window {Window}: {Message}";
}
