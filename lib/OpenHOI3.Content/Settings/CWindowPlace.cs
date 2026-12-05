namespace OpenHOI3.Content.Settings;

/// <summary>
/// Where a window of this engine's own stood and how large it was, in the pixels of the screen it was drawn on: its top
/// left corner, its width and its height (<see cref="CEnhancedSettings.WikiWindow"/>).
/// </summary>
public sealed record CWindowPlace(int X, int Y, int Width, int Height);
