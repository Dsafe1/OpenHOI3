namespace OpenHOI3.Ui;

/// <summary>
/// One of what is drawn once before a player first has it (<see cref="CUiClient.ShowUnseen"/>): a declared window of the files'
/// top level, or a marker of the map's.
/// </summary>
/// <param name="Name">The window's or the marker's name.</param>
/// <param name="IsMarker">Whether it is a marker.</param>
internal sealed record CUiUnseen(string Name, bool IsMarker);
