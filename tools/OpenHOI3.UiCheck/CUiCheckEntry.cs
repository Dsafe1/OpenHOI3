using System.Collections.Generic;

namespace OpenHOI3.UiCheck;

/// <summary>
/// One finding of the tool, as it is printed (<c>docs/uicheck.md</c>, section 5): its kind in words, the window, where it
/// was written, the finding, and every look it was found under - the same finding under several looks is one entry.
/// </summary>
internal sealed class CUiCheckEntry
{
	public CUiCheckEntry(string kind, string window, string file, int line, string message, bool note)
	{
		Kind = kind;
		Window = window;
		File = file;
		Line = line;
		Message = message;
		Note = note;
	}

	/// <summary>The check's kind in words - <c>does not fit</c> - or the tool's own: <c>picture</c>, <c>report</c>.</summary>
	public string Kind { get; }

	public string Window { get; }

	public string File { get; }

	public int Line { get; }

	public string Message { get; }

	/// <summary>Whether it gates nothing: <c>close</c> and <c>not themeable</c> (20.2).</summary>
	public bool Note { get; }

	/// <summary>Whether the mod's file of accepted findings has it: it gates nothing then (<see cref="CUiCheckAccepted"/>).</summary>
	public bool Accepted { get; set; }

	/// <summary>Whether a later look said it with other figures than <see cref="Message"/>'s.</summary>
	public bool Varies { get; set; }

	public List<CUiCheckContext> Contexts { get; } = new();
}
