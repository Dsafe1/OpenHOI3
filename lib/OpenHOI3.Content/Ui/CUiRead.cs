using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// What the reading of one file carries (<c>docs/mechanics/uilanguage.md</c>, section 20.1): the file, the registry, where
/// a report goes, and - while a window or a template is read - its faults, gathered to be reported once with the
/// declaration, and the template's parameters as they are met.
/// </summary>
internal sealed class CUiRead
{
	public CUiRead(string file, CUiRegistry registry, Action<string> problem)
	{
		File = file;
		Registry = registry;
		Problem = problem;
	}

	public string File { get; }

	public CUiRegistry Registry { get; }

	public Action<string> Problem { get; }

	/// <summary>The faults of the window or template being read, each that makes it fail; null outside one.</summary>
	public List<string>? Faults { get; set; }

	/// <summary>Whether a template is being read, where <c>$name$</c> is a parameter.</summary>
	public bool InTemplate { get; set; }

	/// <summary>Each parameter a template's values name, and the line, for the check that the template declares it.</summary>
	public List<(string Name, int Line)> ParamUses { get; } = new();

	/// <summary>A fault that is passed over: an unknown key, a value of the wrong type. Reported at once.</summary>
	public void Report(int line, string message)
	{
		Problem(CDiagnostics.Located(File, line, message));
	}

	/// <summary>
	/// A fault that makes the window or template being read fail - an unknown kind of node, an element with no name.
	/// Gathered while one is read, to be reported once with every other; reported at once elsewhere.
	/// </summary>
	public void Fault(int line, string message)
	{
		if (Faults is not null)
		{
			Faults.Add(line > 0 ? $"line {line}: {message}" : message);
			return;
		}
		Report(line, message);
	}
}
