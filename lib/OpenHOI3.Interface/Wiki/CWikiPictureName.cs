using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a chart or a map of a page is called when it is saved as a picture of its own (<c>docs/mechanics/wiki.md</c>,
/// section 5, <i>A chart or a map as a picture</i>): the heading it stands under, and the file's name - the page's, as a
/// page saved is named, with that heading after it.
/// </summary>
public static class CWikiPictureName
{
	/// <summary>
	/// The heading a part of the page stands under - a chart, a strip of maps or its scene, a slider's scene: the nearest
	/// subheading above it in its section, a fold's label where it is inside one, else its section's heading; empty where
	/// the page does not hold it or it stands under no heading (a page's foot).
	/// </summary>
	public static string HeadingOf(CWikiPage page, object part)
	{
		foreach (CWikiSection section in page.Sections.Concat(page.Statistics).Concat(page.Trivia))
		{
			if (Find(section.Blocks, part, section.Heading) is { } found)
			{
				return found;
			}
		}
		return Find(page.Footer, part, "") ?? "";
	}

	private static string? Find(List<CWikiBlock> blocks, object part, string heading)
	{
		foreach (CWikiBlock block in blocks)
		{
			if (block.Subheading is { Length: > 0 } subheading)
			{
				heading = subheading;
			}
			if (ReferenceEquals(block.Chart, part) || ReferenceEquals(block.MapStrip, part) || ReferenceEquals(block.MapStrip?.Scene, part)
				|| ReferenceEquals(block.MapSlider, part))
			{
				return heading;
			}
			if (block.Fold is { } fold && Find(fold.Blocks, part, fold.Label.Length > 0 ? fold.Label : heading) is { } inFold)
			{
				return inFold;
			}
		}
		return null;
	}

	/// <summary>
	/// The file's name, without its extension: the page's as <see cref="CWikiHtml.FileStem(string, CDate, CWikiAddress)"/>
	/// names it, then the picture's title made safe for a file after " - ", as a table's CSV is named
	/// (<see cref="CWikiTableCsv.FileStem"/>) - <c>Germany 1940-05-10 country-GER - Territory</c>.
	/// </summary>
	public static string Stem(CWikiPage page, CDate date, string title) =>
		CWikiTableCsv.FileStem(CWikiHtml.FileStem(page.Title, date, page.Address), title);
}
