using System;
using System.Linq;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// A <c>scroll</c> container's place (<c>docs/mechanics/uilanguage.md</c>, section 16): how far its content is moved up in
/// it, and where the wheel or its rail sent it; the way from one to the other is eased by the wall's clock, whatever the
/// frames are. In canvas units.
/// </summary>
public sealed class CUiScrolling
{
	/// <summary>How fast it closes on where it was sent, for each second.</summary>
	public const double Rate = 14;

	/// <summary>How far the content can go: what it holds, its pad with it, less what shows.</summary>
	public double Room { get; private set; }

	/// <summary>How much of the content shows, one where all of it does.</summary>
	public double Share { get; private set; } = 1;

	public double At { get; private set; }

	public double Aim { get; private set; }

	/// <summary>Less than this past its box is a rounding, not something to scroll to.</summary>
	public const double LeastRoom = 0.5;

	public bool Moves => Room > LeastRoom;

	public bool Arrived => At == Aim;

	/// <summary>
	/// How far a laid out scroll's content runs past it, the pad at its foot with it. Where all of it is in sight and only that pad
	/// has not its whole room, there is nothing to scroll to.
	/// </summary>
	public static double Most(CUiBox box)
	{
		if (box.Children.Count == 0)
		{
			return 0;
		}
		double past = box.Children.Max(child => child.Exact.Bottom + child.Margin.Bottom) - box.Exact.Bottom;
		return past > LeastRoom ? past + box.Pad.Bottom : 0;
	}

	/// <summary>Laid out again: its room taken, its place kept as far as there is still room for it.</summary>
	public void Laid(CUiBox box) => Laid(box.H, box.H + Most(box));

	/// <summary>The same for what is no box: how much of it shows, and how long it is.</summary>
	public void Laid(double shows, double holds)
	{
		Room = Math.Max(0, holds - shows);
		Share = shows + Room <= 0 ? 1 : shows / (shows + Room);
		Aim = Math.Clamp(Aim, 0, Room);
		At = Math.Clamp(At, 0, Room);
	}

	/// <summary>Sent a distance from where it was last sent.</summary>
	public void By(double distance) => Aim = Math.Clamp(Aim + distance, 0, Room);

	/// <summary>
	/// Sent on so that a stretch of what it holds shows: its head at the top, as far as there is room; nowhere where all of the
	/// stretch shows already.
	/// </summary>
	public void Reach(double top, double height, double shows)
	{
		if (top < Aim || top + height > Aim + shows)
		{
			Aim = Math.Clamp(top, 0, Room);
		}
	}

	/// <summary>Sent to a share of its room, or put there at once.</summary>
	public void To(double share, bool eased)
	{
		Aim = Math.Clamp(share, 0, 1) * Room;
		if (!eased)
		{
			At = Aim;
		}
	}

	/// <summary>Put so far down at once, as far as there is room.</summary>
	public void Stand(double down) => At = Aim = Math.Clamp(down, 0, Room);

	/// <summary>So many seconds later.</summary>
	public void Step(double seconds)
	{
		At += (Aim - At) * (1 - Math.Exp(-Rate * Math.Max(0, seconds)));
		if (Math.Abs(Aim - At) < 0.3)
		{
			At = Aim;
		}
	}
}
