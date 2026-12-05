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

	/// <summary>
	/// A main page's box of the featured kind - the featured battle, "Did you know…" - which the Light and Dark looks draw
	/// in an encyclopedia's green, as its main page draws its featured article and its new articles; every other box is
	/// of the blue kind, its news's (<c>wiki.md</c>, section 5, <i>Themes</i>).
	/// </summary>
	public bool Featured { get; init; }

	/// <summary>
	/// The rule behind the whole section, behind a "[?]" beside its heading (<c>wiki.md</c>, section 4, <i>Notes and
	/// hints</i>); null for none. Set through <see cref="Explain"/>, which joins a second to the first.
	/// </summary>
	public string? Hint { get; set; }

	/// <summary>A rule added to the section's hint, a paragraph after any it has: two builders may share a section.</summary>
	public CWikiSection Explain(string? hint)
	{
		if (hint is { Length: > 0 })
		{
			Hint = Hint is null ? hint : Hint + "\n\n" + hint;
		}
		return this;
	}

	public CWikiSection Text(List<CWikiRun> runs)
	{
		Blocks.Add(new CWikiBlock { Paragraph = runs });
		return this;
	}
}
