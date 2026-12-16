using System.Collections.Generic;

namespace OpenHOI3.Content.MapCheck;

/// <summary>A part of a province's sheet, under its heading.</summary>
public sealed record CSheetPart(string Title, IReadOnlyList<CSheetRow> Rows);
