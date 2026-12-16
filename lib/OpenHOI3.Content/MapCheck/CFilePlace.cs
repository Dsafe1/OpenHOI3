namespace OpenHOI3.Content.MapCheck;

/// <summary>
/// Where in a mod's files something is said: the file, and its line or, in a picture, its pixel. A picture's pixel is
/// counted as a paint program counts it, from the top left: the map pictures are stored with the south at the top, so a
/// pixel's row there is how far north it lies.
/// </summary>
/// <param name="Path">The file's whole path.</param>
/// <param name="Line">The line, from 1; nought where the file as a whole is meant, or a picture.</param>
/// <param name="Pixel">The pixel of a picture, or null.</param>
public readonly record struct CFilePlace(string Path, int Line = 0, (int X, int Y)? Pixel = null)
{
	/// <summary>As the window and the command line write it: the file's name with its line, or its pixel.</summary>
	public string Short(string? relative = null)
	{
		string name = relative ?? System.IO.Path.GetFileName(Path);
		return Pixel is { } at ? $"{name}, pixel {at.X}, {at.Y}" : Line > 0 ? $"{name}, line {Line}" : name;
	}

	/// <summary>As an editor opens it: the whole path, and the line after a colon.</summary>
	public override string ToString() => Line > 0 ? $"{Path}:{Line}" : Path;
}
