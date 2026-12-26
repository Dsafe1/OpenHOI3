namespace OpenHOI3.Interface.Ui.Tables;

/// <summary>
/// A column of a <see cref="CUiTableData"/>: what its head says, or the picture it shows with it or in its place, and whether
/// it holds figures, which are written to the right in the figures' style.
/// </summary>
/// <param name="Sprite">A sprite's name, as the <c>.gfx</c> files give it; empty for none.</param>
/// <param name="Frame">The frame of it, counted from one.</param>
/// <param name="Name">What its head says in a tooltip: its name in full, where the head is a picture or an abbreviation.</param>
public sealed record CUiTableColumn(string Head, bool Figures, string Sprite = "", int Frame = 1, string Name = "");
