using System.Collections.Generic;
using System.IO;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A kind of file the Wiki saves (<c>docs/mechanics/wiki.md</c>, section 5, <i>Saving a page</i>), as the system's save
/// dialog lists it: its extension, its description - under its key, for a translation - and its MIME type; and the path a
/// dialog answered made whole: its own extension kept where it has one, else the one of the type chosen in the dialog.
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
	/// The path a save dialog answered: as chosen where it ends in an extension - the chosen one wins, whatever the list
	/// offered - else with the extension of the type picked in the dialog's list (<paramref name="picked"/>, from 0; the
	/// first where it is out of the list).
	/// </summary>
	public static string Chosen(string path, IReadOnlyList<CWikiFileType> types, int picked)
	{
		if (Path.GetExtension(path).Length > 1 || types.Count == 0)
		{
			return path;
		}
		CWikiFileType type = picked >= 0 && picked < types.Count ? types[picked] : types[0];
		return path.TrimEnd('.') + type.Extension;
	}
}
