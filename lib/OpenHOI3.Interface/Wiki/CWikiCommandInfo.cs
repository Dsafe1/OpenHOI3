using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A URL command as the registry holds it (<see cref="CWikiCommands.All"/>): its name after <c>wiki://export/</c>, what it
/// saves - in English, under its key for a translation - its parameters and an address that runs it.
/// </summary>
public sealed record CWikiCommandInfo(string Name, string Key, string Meaning, IReadOnlyList<CWikiCommandParameter> Parameters, string Example);
