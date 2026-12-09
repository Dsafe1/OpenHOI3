using System.Collections.Generic;
using OpenHOI3.Interface.Wiki;

namespace OpenHOI3.Screens;

/// <summary>
/// A tab of the Wiki (<see cref="CWikiWindow"/>; <c>docs/mechanics/wiki.md</c>, section 5): its page and where it was
/// reached from - back and forward, each with how far down it was read - what its reader opened, folded and sorted on
/// the pages it showed, and where its headings stood as last drawn.
/// </summary>
public sealed class CWikiTab
{
	public CWikiTab(int id, CWikiAddress address)
	{
		Id = id;
		Current = address;
	}

	/// <summary>The tab's own number, for the library's names of what is drawn in it.</summary>
	public int Id { get; }

	public CWikiAddress Current { get; set; }

	/// <summary>The pages read before, the last on top, each with how far down it stood when left.</summary>
	public Stack<(CWikiAddress Address, float Scroll)> Back { get; } = new();

	/// <summary>The pages stepped back from, the last on top.</summary>
	public Stack<(CWikiAddress Address, float Scroll)> Forward { get; } = new();

	/// <summary>The page drawn: the one at <see cref="Current"/>, or while that is still to be made, the one before.</summary>
	public CWikiPage? Page { get; set; }

	/// <summary>The game's day <see cref="Page"/> was made on: what it is of, and what a saved copy is dated by.</summary>
	public int Day { get; set; } = -1;

	/// <summary>Whether the page at <see cref="Current"/> is still to be made; since when it has been (<see cref="StaleSince"/>).</summary>
	public bool Stale
	{
		get => _stale;
		set
		{
			if (value && !_stale)
			{
				StaleSince = System.Environment.TickCount64;
			}
			_stale = value;
		}
	}

	private bool _stale = true;

	/// <summary>
	/// The page at <see cref="Current"/> wanted made from now: stale, its wait counted from this moment - not from when the
	/// tab was made or last went stale, which showed the spinner at once for a page made in one frame.
	/// </summary>
	public void Want()
	{
		_stale = true;
		StaleSince = System.Environment.TickCount64;
	}

	/// <summary>What the tab says where it has no page.</summary>
	public string Message { get; set; } = "";

	/// <summary>The words of the link the tab was opened by, its title until its page is made.</summary>
	public string Named { get; set; } = "";

	/// <summary>The tab's title: its page's, the link's words, or its address.</summary>
	public string Title => Page is { } page && !Stale ? page.Title : Named.Length > 0 ? Named : Current.ToString();

	/// <summary>The parts of pages flipped from how they open - folds, capped lists and tables, events' texts, the contents - by page and place.</summary>
	public HashSet<string> Expanded { get; } = new();

	/// <summary>A sortable table's order as its reader chose it, by page and place: the column, and whether down.</summary>
	public Dictionary<string, (int Column, bool Down)> Sorted { get; } = new();

	/// <summary>
	/// What is typed in a filter bar's search box and what it was typed over - the page itself, unfiltered, and what its
	/// address searched for (<see cref="CWikiWindow"/>'s <c>DrawFilters</c>): kept while another filter is chosen, the page
	/// is made again or another tab is shown, and set again from the address where that searches for something else.
	/// </summary>
	public (string Over, string Text) FilterTyped { get; set; } = ("", "");

	/// <summary>How far down the page stands, as last drawn.</summary>
	public float Scroll { get; set; }

	/// <summary>How far down the page is to stand once it has been drawn once: a page newly shown, one stepped back to, a heading of the contents.</summary>
	public float? ScrollWanted { get; set; }

	/// <summary>The frames the page has been drawn in since it was set: one has to be, for its height to be known.</summary>
	public int DrawnFrames { get; set; }

	/// <summary>Where each heading of the page stood as last drawn, from its top: the sections', then the statistics' chapter and its sections.</summary>
	public List<float> HeadingY { get; } = new();

	/// <summary>When the tab last came to want its page made (<see cref="Stale"/>), in the milliseconds of <c>Environment.TickCount64</c>.</summary>
	public long StaleSince { get; private set; } = System.Environment.TickCount64;

	/// <summary>Whether the tab has waited long enough for its page to say that it is being made (<see cref="CWikiMakingQueue.Spins"/>).</summary>
	public bool Spinning => Stale && CWikiMakingQueue.Spins(System.Environment.TickCount64 - StaleSince);
}
