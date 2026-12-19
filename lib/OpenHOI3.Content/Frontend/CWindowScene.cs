namespace OpenHOI3.Content.Frontend;

/// <summary>
/// One window a mod draws with a Godot scene of its own instead of its <c>.gui</c> declaration
/// (<c>docs/mechanics/frontendlook.md</c>, section 10): the window's name, the scene's path as the mod gives it, and the
/// file that path names on disk.
/// </summary>
public sealed record CWindowScene(string Window, string Scene, string Path);
