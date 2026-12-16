namespace OpenHOI3.Content.MapEdit;

/// <summary>A palette number of terrain.bmp given another terrain or another look in terrain.txt.</summary>
/// <param name="Was">The terrain's place in terrain.txt's categories.</param>
/// <param name="PriorityWas">Which picture of the texture sheet it was drawn with.</param>
public sealed record CColourChange(string Title, byte Index, int Was, int PriorityWas, int Now, int PriorityNow) : CMapChange(Title);
