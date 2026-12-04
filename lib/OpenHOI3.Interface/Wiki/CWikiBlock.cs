using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>What a section holds, in order: paragraphs, subheadings, tables, charts, notes, timelines, lists, blocks that fold, and strips of maps.</summary>
public sealed class CWikiBlock
{
	public string? Subheading { get; init; }

	public List<CWikiRun>? Paragraph { get; init; }

	/// <summary>
	/// A small grey line under the block, printed: what a reader must see to read it right - a "Not recorded" explained, a
	/// list cut short, a battle still being fought, a caption. A rule for its figures is a <see cref="Hint"/>.
	/// </summary>
	public string? Note { get; init; }

	/// <summary>
	/// The rule behind this block's figures, behind a "[?]" (<c>wiki.md</c>, section 4, <i>Notes and hints</i>): after its
	/// subheading where it has one, else at its top right; its text on hover, printed where it is pinned. Paragraphs apart
	/// by a line break.
	/// </summary>
	public string? Hint { get; init; }

	public CWikiTable? Table { get; init; }

	public CWikiChart? Chart { get; init; }
	public CWikiTimeline? Timeline { get; init; }
	public CWikiList? List { get; init; }
	public CWikiFold? Fold { get; init; }

	/// <summary>Small maps of one place side by side, with their legend: an encirclement's.</summary>
	public CWikiMapStrip? MapStrip { get; init; }

	/// <summary>
	/// One map stepped through by a slider (<c>docs/mechanics/wiki.md</c>, section 5a): a scene whose moments are drawn one at
	/// a time, the slider choosing which, its caption over it - a unit's service, a step at each change of its province.
	/// What is keyed by time in it is cut at the moment's hour by <see cref="Maps.CWikiMapScene.LayersOf"/>.
	/// </summary>
	public Maps.CWikiMapScene? MapSlider { get; init; }

	/// <summary>A newspaper story's headline, drawn larger than the body: a country's paper (section 4.2).</summary>
	public CWikiHeadline? Headline { get; init; }

	/// <summary>A rule across the page: a page of the player's notes, <c>----</c> (section 8.1).</summary>
	public bool Rule { get; init; }

	/// <summary>
	/// A page's card as a picture in another page (section 8.1, <c>{{card|…}}</c>): its kind, infobox and the lead's first
	/// sentence, under <see cref="CardFooter"/>, as <see cref="CWikiCard"/> has a card.
	/// </summary>
	public CWikiPage? Card { get; init; }

	/// <summary>The card's footer: its page's address and the day it is of.</summary>
	public string? CardFooter { get; init; }
}
