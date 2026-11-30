namespace OpenHOI3.Content.Cursors;

/// <summary>
/// One picture of a cursor: its size, the point of it that is the pointer's (its hotspot), and its pixels as red,
/// green, blue and alpha, a byte each, row by row from the top - or, for a picture stored as a PNG, that file whole in
/// <see cref="Png"/> and no pixels, for the client to decode.
/// </summary>
public sealed record CCursorFrame(int Width, int Height, int HotX, int HotY, byte[] Rgba, byte[]? Png = null);
