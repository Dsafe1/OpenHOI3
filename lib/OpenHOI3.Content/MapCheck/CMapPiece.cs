namespace OpenHOI3.Content.MapCheck;

/// <summary>One connected piece of a province: its pixels, and one of them, y counting north.</summary>
public readonly record struct CMapPiece(int Pixels, int X, int Y);
