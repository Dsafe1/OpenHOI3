using System;

namespace OpenHOI3.Content.Logs;

/// <summary>
/// One line of the log as <see cref="CLogLines"/> keeps it: its number - one more than the line before, from one at the
/// program's start - when it was logged, what it is, and its text, which may run over several lines.
/// </summary>
public sealed record CLogLine(long Number, DateTime Time, ELogKind Kind, string Text);
