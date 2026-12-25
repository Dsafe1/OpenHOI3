using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using OpenHOI3.Content;

namespace OpenHOI3.UiCheck;

/// <summary>
/// What a run found (<c>docs/uicheck.md</c>, section 5): what reading the files reported, and the findings grouped by
/// window, each with the looks it was found under. Its exit code: 2 where reading or resolving the files reported anything,
/// else 1 where any finding but a note was made, else nought.
/// </summary>
internal sealed partial class CUiCheckReport
{
	private readonly Dictionary<(string, string, string, int, string), CUiCheckEntry> _byKey = new();

	/// <summary>What the <c>.ui</c> files' reading and checking at load reported (20.1), each a line.</summary>
	public List<string> LoadProblems { get; } = new();

	/// <summary>What else was said along the way that is not the mod's fault: a typeface missing, a texture unread.</summary>
	public List<string> Remarks { get; } = new();

	public List<CUiCheckEntry> Entries { get; } = new();

	/// <summary>The windows opened, in order, with the file and line each is declared at.</summary>
	public List<(string Window, string File, int Line)> Windows { get; } = new();

	/// <summary>Every look tried.</summary>
	public List<CUiCheckContext> Looks { get; } = new();

	/// <summary>Each typeface measured with, by what it was chosen for.</summary>
	public List<string> Typefaces { get; } = new();

	/// <summary>Why nothing was checked, where nothing was: a faithful game, or no file.</summary>
	public string Nothing { get; set; } = "";

	public int Gating => Entries.Count(entry => !entry.Note && !entry.Accepted);

	public int ExitCode => LoadProblems.Count > 0 || Entries.Any(entry => entry.Kind == "report") ? 2 : Gating > 0 ? 1 : 0;

	/// <summary>
	/// A finding under a look: one already made that says the same but for its figures - a room of 60 at one shape and of
	/// 42 at another - is the same finding, its first look's words kept and marked as varying.
	/// </summary>
	public void Add(string kind, string window, string file, int line, string message, bool note, CUiCheckContext context)
	{
		var key = (kind, window, file, line, WithoutFigures(message));
		if (!_byKey.TryGetValue(key, out CUiCheckEntry? entry))
		{
			entry = new CUiCheckEntry(kind, window, file, line, message, note);
			_byKey[key] = entry;
			Entries.Add(entry);
		}
		entry.Varies |= entry.Message != message;
		if (!entry.Contexts.Contains(context))
		{
			entry.Contexts.Add(context);
		}
	}

	/// <param name="every">Every look of each finding listed, not the first three, and the findings accepted with them.</param>
	public void Print(TextWriter output, bool every = false)
	{
		foreach (string problem in LoadProblems)
		{
			output.WriteLine("load: " + Short(problem));
		}
		if (Nothing.Length > 0)
		{
			output.WriteLine(Nothing);
		}
		// What resolving a look reported - a token no layer gives - belongs to no one window.
		foreach (CUiCheckEntry entry in Entries.Where(entry => entry.Window.Length == 0))
		{
			output.WriteLine($"look: {Short(entry.Message)} [{Under(entry, every)}]");
		}
		foreach ((string window, string file, int line) in Windows)
		{
			List<CUiCheckEntry> found = Entries.Where(entry => entry.Window.Equals(window, StringComparison.OrdinalIgnoreCase) && (every || !entry.Accepted)).ToList();
			output.WriteLine(Short(CDiagnostics.Located(file, line, $"window {window}: " + (found.Count == 0 ? "clean" : $"{found.Count} found"))));
			foreach (CUiCheckEntry entry in found)
			{
				string at = entry.File.Length > 0 ? CDiagnostics.Located(entry.File, entry.Line, "") : "";
				output.WriteLine($"  {Short(at)}{(entry.Accepted ? "accepted: " : "")}{entry.Kind}: {Short(entry.Message)}{(entry.Varies ? " (the figures vary by look)" : "")} [{Under(entry, every)}]");
			}
		}
		foreach (string remark in Remarks)
		{
			output.WriteLine("note: " + remark);
		}
		int accepted = Entries.Count(entry => entry.Accepted), notes = Entries.Count - Gating - accepted;
		output.WriteLine($"{Windows.Count} windows under {Looks.Count} looks: {Gating} found, {(accepted > 0 ? $"{accepted} accepted, " : "")}{notes} notes, "
			+ $"{LoadProblems.Count} reports at load - exit {ExitCode}");
	}

	[GeneratedRegex(@"-?\d+(\.\d+)?")]
	private static partial Regex Figures();

	/// <summary>A finding's words with <c>#</c> for every figure: what tells it from another whatever the look.</summary>
	public static string WithoutFigures(string message) => Figures().Replace(message, "#");

	/// <summary>
	/// A file outside the install, as a mod's checkout is, is written by the reader relative to the install - a run of
	/// <c>../</c> - and is written here from its <c>interface/</c> on, which is where it stands in its layer.
	/// </summary>
	public static string Short(string text)
	{
		if (!text.StartsWith("../", StringComparison.Ordinal) && !text.StartsWith("..\\", StringComparison.Ordinal))
		{
			return text;
		}
		int at = text.Replace('\\', '/').IndexOf("/interface/", StringComparison.Ordinal);
		return at < 0 ? text : text[(at + 1)..];
	}

	private string Under(CUiCheckEntry entry, bool every)
	{
		if (entry.Contexts.Count == Looks.Count && Looks.Count > 1)
		{
			return "every look";
		}
		IEnumerable<string> shown = entry.Contexts.Select(context => context.ToString());
		if (every || entry.Contexts.Count <= 3)
		{
			return string.Join("; ", shown);
		}
		return string.Join("; ", shown.Take(3)) + $"; and {entry.Contexts.Count - 3} more of {Looks.Count}";
	}

	public void WriteJson(string path)
	{
		var document = new
		{
			exit = ExitCode,
			load = LoadProblems.Select(Short),
			windows = Windows.Select(window => new { name = window.Window, file = Short(window.File), line = window.Line }),
			looks = Looks.Select(look => look.ToString()),
			findings = Entries.Select(entry => new
			{
				kind = entry.Kind,
				window = entry.Window,
				file = Short(entry.File),
				line = entry.Line,
				message = entry.Message,
				note = entry.Note,
				accepted = entry.Accepted,
				looks = entry.Contexts.Select(context => context.ToString()),
			}),
		};
		File.WriteAllText(path, JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }));
	}
}
