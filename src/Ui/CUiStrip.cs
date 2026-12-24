using System;

namespace OpenHOI3.Ui;

/// <summary>
/// The strip a rail stands in, kept free of what the rail moves <b>only while that is longer than it shows</b>
/// (<c>docs/mechanics/uilanguage.md</c>, section 16): a list that all shows runs to its right edge as it does to its left.
/// What has no rows keeps what it had, so that one emptied and filled again is laid out once.
/// </summary>
public sealed class CUiStrip
{
	private readonly Func<bool> _holds;
	private readonly Func<bool> _scrolls;
	private readonly Action<bool> _lay;
	private bool _needed;

	/// <param name="kept">Whether it is kept to begin with.</param>
	/// <param name="holds">Whether what it stands beside holds anything.</param>
	/// <param name="scrolls">Whether that is more than shows.</param>
	/// <param name="lay">It laid out with the strip kept, or without.</param>
	public CUiStrip(bool kept, Func<bool> holds, Func<bool> scrolls, Action<bool> lay)
	{
		Kept = kept;
		_holds = holds;
		_scrolls = scrolls;
		_lay = lay;
	}

	public bool Kept { get; private set; }

	/// <summary>Laid out as it is kept now, and once more where that shows it should be the other way.</summary>
	public void Lay()
	{
		_lay(Kept);
		Settle();
	}

	/// <summary>Kept or let go by what is held now; whether that changed.</summary>
	public bool Settle()
	{
		if (!_holds())
		{
			return false;
		}
		bool scrolls = _scrolls();
		_needed &= !scrolls;
		if (scrolls == Kept || _needed)
		{
			return false;
		}
		Kept = !Kept;
		_lay(Kept);
		if (Kept || !_scrolls())
		{
			return true;
		}
		// What all shows beside the strip and does not without it keeps it, and is not tried again until it is longer.
		Kept = _needed = true;
		_lay(true);
		return false;
	}
}
