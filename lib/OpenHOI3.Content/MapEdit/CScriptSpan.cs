using System.Collections.Generic;

namespace OpenHOI3.Content.MapEdit;

/// <summary>An entry of a script file by the bytes it stands at, so that a value can be changed and every other byte kept.</summary>
/// <param name="Key">The word before the equals sign, or the word itself where there is none.</param>
/// <param name="Start">The first byte of the key.</param>
/// <param name="End">The byte past the entry: past its value, or past its closing brace.</param>
/// <param name="ValueStart">The first byte of the value, or the byte past the opening brace of a block.</param>
/// <param name="ValueEnd">The byte past the value, or the closing brace of a block.</param>
/// <param name="Children">What a block holds; null for a plain value.</param>
public sealed record CScriptSpan(string Key, string Value, int Start, int End, int ValueStart, int ValueEnd, IReadOnlyList<CScriptSpan>? Children);
