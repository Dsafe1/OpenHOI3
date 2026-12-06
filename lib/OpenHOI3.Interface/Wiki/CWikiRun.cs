namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A piece of a page's text: words, a link to another page, a country's flag before its name, words in bold, or an
/// entry that opens to a longer text (an event's). <see cref="FlagOnly"/>: a country as its flag alone, its name on hover -
/// for a narrow column; <see cref="Muted"/>: greyed words, an aside ("7 times, until 8 January").
/// </summary>
public sealed record CWikiRun(string Text, CWikiAddress? Link = null, string? Flag = null, bool Bold = false, string? Detail = null,
	bool FlagOnly = false, bool Muted = false)
{
	public static CWikiRun Plain(string text) => new(text);

	/// <summary>
	/// A sparkline drawn in the text where this run stands, after its words (none, as a rule): the figure beside it over
	/// time (<c>wiki.md</c>, section 5b). Text that reads the page - find, a cell's sort, the text dump - reads its words alone.
	/// </summary>
	public Charts.CWikiSpark? Spark { get; init; }

	/// <summary>A sparkline alone, set after the figure it draws.</summary>
	public static CWikiRun Sparkline(Charts.CWikiSpark spark) => new("") { Spark = spark };

	/// <summary>
	/// A line a comparison of two days shows as changed (section 9): -1 one the earlier page had and the later has not, drawn
	/// on red; +1 one the later has that the earlier had not, drawn on green; 0 every other run.
	/// </summary>
	public int Change { get; init; }

	/// <summary>
	/// A link a mod's text gave (<see cref="CWikiMarkup"/>): an article's, a section it adds to the Wiki's own pages, a
	/// story's. A URL command it names is the mod's, saved only where the system's save dialog asks the player where
	/// (<see cref="CWikiCommands.Saving"/>).
	/// </summary>
	public bool ByMod { get; init; }

	/// <summary>Words in italic: a page of the player's notes, <c>''like this''</c> (<c>wiki.md</c>, section 8.1).</summary>
	public bool Italic { get; init; }

	/// <summary>
	/// Markup of the player's notes that could not be read - a template unknown, an address that names nothing - shown as it
	/// was typed, in red, and why on hover (section 8.1); null for every other run.
	/// </summary>
	public string? Broken { get; init; }

	/// <summary>The markup as typed, shown in red, and why.</summary>
	public static CWikiRun Raw(string typed, string why) => new(typed) { Broken = why };

	/// <summary>
	/// A rule or an aside behind a "[?]" drawn after this run's words (<c>wiki.md</c>, section 4, <i>Notes and hints</i>):
	/// on hover, printed under the paragraph where it is pinned. Find in page reads it; a cell's sort and a card's sentence
	/// do not.
	/// </summary>
	public string? Hint { get; init; }

	/// <summary>A "[?]" alone, set after the words it explains: the player's <c>{{note|…}}</c>.</summary>
	public static CWikiRun HintMark(string hint) => new("") { Hint = hint };

	/// <summary>
	/// A web address outside the Wiki these words link to, opened in the system's browser and shown on hover; only an
	/// <c>http</c> or <c>https</c> one is (<see cref="IsWebAddress"/>). Null for every other run.
	/// </summary>
	public string? Url { get; init; }

	/// <summary>Words that link to a web address outside the Wiki.</summary>
	public static CWikiRun WebLink(string text, string url) => new(text) { Url = url };

	/// <summary>Whether an address is one the Wiki opens in the browser: absolute, <c>http</c> or <c>https</c>, nothing else.</summary>
	public static bool IsWebAddress(string? url) => System.Uri.TryCreate(url, System.UriKind.Absolute, out System.Uri? uri)
		&& (uri.Scheme == System.Uri.UriSchemeHttp || uri.Scheme == System.Uri.UriSchemeHttps);
}
