using System.Collections.Generic;
using System.IO;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A kind of file the Wiki saves (<c>docs/mechanics/wiki.md</c>, section 5, <i>Saving a page</i>), as the system's save
/// dialog lists it: its extension, its description - under its key, for a translation - and its MIME type; and the path a
/// dialog answered made whole: its own extension kept where it is one the dialog listed, else the one of the type chosen in
/// the dialog put after it.
/// </summary>
public sealed record CWikiFileType(string Extension, string Key, string Description, string Mime)
{
	public static readonly CWikiFileType Html = new(".html", "WIKI_FILE_HTML", "Web page", "text/html");
	public static readonly CWikiFileType Png = new(".png", "WIKI_FILE_PNG", "PNG picture", "image/png");
	public static readonly CWikiFileType Csv = new(".csv", "WIKI_FILE_CSV", "CSV table", "text/csv");
	public static readonly CWikiFileType Webm = new(".webm", "WIKI_FILE_WEBM", "WebM video", "video/webm");
	public static readonly CWikiFileType Mp4 = new(".mp4", "WIKI_FILE_MP4", "MP4 video", "video/mp4");

	/// <summary>The dialog's filter: <c>*.png;PNG picture;image/png</c>.</summary>
	public string Filter(CWikiWords w) => "*" + Extension + ";" + w.Text(Key, Description) + ";" + Mime;

	/// <summary>
	/// The path a save dialog answered: as chosen where it ends in one of the extensions <paramref name="types"/> lists, case
	/// aside - the chosen one wins over the one picked - else with the extension of the type picked in the dialog's list
	/// (<paramref name="picked"/>, from 0; the first where it is out of the list) put after it. Only a listed extension is one:
	/// a name with a dot of its own - "3. Panzer-Division", "Barbarossa v1.2", "war.mkv" for a picture - keeps it and gains
	/// the type's, where a dialog that does not add the filter's extension would have left the file with none it can be read by.
	/// </summary>
	public static string Chosen(string path, IReadOnlyList<CWikiFileType> types, int picked)
	{
		if (types.Count == 0)
		{
			return path;
		}
		string extension = Path.GetExtension(path);
		foreach (CWikiFileType listed in types)
		{
			if (string.Equals(extension, listed.Extension, System.StringComparison.OrdinalIgnoreCase))
			{
				return path;
			}
		}
		CWikiFileType type = picked >= 0 && picked < types.Count ? types[picked] : types[0];
		return path.TrimEnd('.') + type.Extension;
	}
}
