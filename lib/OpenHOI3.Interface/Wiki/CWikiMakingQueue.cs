namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Which page the Wiki's window makes beside the frame next, and whether one made is still wanted
/// (<c>docs/mechanics/wiki.md</c>, section 5): one is made at a time, the game held for it; the page wanted most lately
/// waits for it - one asked for before that and no longer wanted is never begun - and a page made that is no longer the
/// one wanted is not shown.
/// </summary>
public sealed class CWikiMakingQueue
{
	/// <summary>How long a page is waited for before the window says it is being made: a quicker one shows no spinner.</summary>
	public const long SpinnerAfterMs = 150;

	/// <summary>Whether a page waited for so long is shown as being made.</summary>
	public static bool Spins(long waitedMs) => waitedMs >= SpinnerAfterMs;

	/// <summary>The page being made, null with none.</summary>
	public CWikiAddress? Making { get; private set; }

	/// <summary>The page wanted most lately, where it is not the one being made: begun once that one is done.</summary>
	public CWikiAddress? Waiting { get; private set; }

	/// <summary>The page wanted most lately, made or not; null where none is.</summary>
	private CWikiAddress? _newest;

	/// <summary>The page the window wants made now - its tab's, a link's preview - or null for none: it replaces any wanted before.</summary>
	public void Want(CWikiAddress? address)
	{
		_newest = address;
		Waiting = address is { } wanted && !wanted.Equals(Making) ? wanted : null;
	}

	/// <summary>The page to begin making, where none is being made and one waits; null where none is to begin.</summary>
	public CWikiAddress? Start()
	{
		if (Making is not null || Waiting is not { } next)
		{
			return null;
		}
		Making = next;
		Waiting = null;
		return next;
	}

	/// <summary>The page being made is done: whether it is still the one wanted, which is to be shown.</summary>
	public bool Done(CWikiAddress made)
	{
		Making = null;
		return made.Equals(_newest);
	}

	/// <summary>Nothing made or wanted: the window let go.</summary>
	public void Clear()
	{
		Making = null;
		Waiting = null;
		_newest = null;
	}
}
