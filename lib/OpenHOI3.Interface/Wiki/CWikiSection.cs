using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>A section of a page under its heading.</summary>
public sealed class CWikiSection
{
	public CWikiSection(string heading)
	{
		Heading = heading;
	}

	public string Heading { get; }

	public List<CWikiBlock> Blocks { get; } = new();

	public CWikiSection Text(List<CWikiRun> runs)
	{
		Blocks.Add(new CWikiBlock { Paragraph = runs });
		return this;
	}
}
