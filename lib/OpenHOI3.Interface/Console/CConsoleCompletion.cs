using System.Collections.Generic;

namespace OpenHOI3.Interface.Console;

/// <summary>What Tab makes of the word before the caret.</summary>
/// <param name="From">Where the word begins in the line; it ends at the caret.</param>
/// <param name="Word">What goes in its place.</param>
/// <param name="Choices">The words to list where several fit and nothing more could be filled in; otherwise empty.</param>
public sealed record CConsoleCompletion(int From, string Word, IReadOnlyList<string> Choices);
