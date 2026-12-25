// The interface language's check, with no window (docs/uicheck.md; docs/mechanics/uilanguage.md, section 20.2).
//
//   dotnet run --project tools/OpenHOI3.UiCheck -- [<install>] mod=<name> [window=...] [theme=...] [shapes=...]
//
// Loads the install and the mod as the client does, opens every window the mod's .ui files declare under every theme,
// density, screen and language, lays each out and runs every rule of the check on it. Reads the install and writes
// nothing but the json=, faces= and accept= files. Exit: 0 clean or all accepted, 1 findings, 2 reports at load or the run could not start.
using System;
using System.IO;
using OpenHOI3.Content;
using OpenHOI3.UiCheck;

CUiCheckOptions? options = CUiCheckOptions.Parse(args, Console.Error);
if (options is null)
{
	return 2;
}
string repository = CUiCheckDirectories.Repository(AppContext.BaseDirectory) ?? CUiCheckDirectories.Repository(Directory.GetCurrentDirectory())
	?? Directory.GetCurrentDirectory();
string fonts = options.Fonts is not null ? Path.GetFullPath(options.Fonts) : Path.Combine(repository, "fonts");
if (!File.Exists(Path.Combine(fonts, "LiberationSans-Regular.ttf")))
{
	Console.Error.WriteLine($"{fonts} holds no LiberationSans-Regular.ttf: fonts= names the repository's fonts folder");
	return 2;
}
CDirectorySettings? directories = CUiCheckDirectories.Open(options.Install, options.Mod, options.UserDir, repository, Console.Error);
if (directories is null)
{
	return 2;
}

var report = new CUiCheckReport();
// What a reader says through the shared sink is not the mod's .ui files' fault, but is said.
CDiagnostics.ProblemSink = report.Remarks.Add;
CDiagnostics.WarnSink = report.Remarks.Add;
Console.Error.WriteLine($"install:  {directories.GameRoot}");
Console.Error.WriteLine($"layers:   {string.Join(", ", directories.Layers)}");
var started = System.Diagnostics.Stopwatch.StartNew();
CUiCheckInputs inputs = CUiCheckInputs.Load(directories, fonts, options.Languages, report);
Console.Error.WriteLine($"read:     {inputs.Set.Windows.Count} windows declared, {inputs.Words.Count} languages, in {started.ElapsedMilliseconds} ms");
new CUiCheckRun(inputs, options, report).Run();
if (options.Accepted is not null)
{
	foreach (string gone in CUiCheckAccepted.Read(options.Accepted).Take(report.Entries))
	{
		report.Remarks.Add("no longer found, take it out of the accepted: " + gone);
	}
}
report.Print(Console.Out, options.Every);
foreach (string typeface in report.Typefaces)
{
	Console.Error.WriteLine("typeface: " + typeface);
}
Console.Error.WriteLine($"checked in {started.ElapsedMilliseconds} ms");
if (options.Accept is not null)
{
	CUiCheckAccepted.Read(options.Accept).Write(options.Accept, report.Entries);
}
if (options.Json is not null)
{
	report.WriteJson(options.Json);
}
return report.ExitCode;
