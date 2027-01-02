using System;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// Where a <c>view</c>'s content stands in it (<c>docs/mechanics/uilanguage.md</c>, section 16): enlarged to fill the view's
/// width between its least and its most zoom, sent across and down by the wheel - closing on where it was sent as a
/// <c>scroll</c>'s does - and moved at once by a drag, never past its content's edges.
/// </summary>
public sealed class CUiViewing
{
	private CUiRect _content;
	private double _width;
	private double _height;
	private CUiEdges _pad = CUiEdges.None;

	public double Zoom { get; private set; } = 1;

	/// <summary>How far the content can go, across and down.</summary>
	public (double X, double Y) Room { get; private set; }

	public (double X, double Y) At { get; private set; }

	public (double X, double Y) Aim { get; private set; }

	public bool Moves => Room.X > 0.5 || Room.Y > 0.5;

	public bool Arrived => At == Aim;

	/// <summary>
	/// Laid out: what it holds, in units from the view's corner, and how large the view is. Its place is kept as far as there
	/// is still room for it.
	/// </summary>
	public void Laid(CUiRect content, double width, double height, CUiEdges pad, double least, double most)
	{
		(_content, _width, _height, _pad) = (content, width, height, pad);
		double across = width - pad.Across;
		Zoom = content.W > 0 && across > 0 ? Math.Clamp(across / content.W, least, Math.Max(least, most)) : least;
		Room = (Past(content.W * Zoom + pad.Left - width, pad.Right), Past(content.H * Zoom + pad.Top - height, pad.Bottom));
		Aim = Held(Aim);
		At = Held(At);
	}

	/// <summary>What runs past the view, its pad with it: a pad alone that has not its whole room is nothing to move to.</summary>
	private static double Past(double content, double pad) => content > CUiScrolling.LeastRoom ? content + pad : 0;

	/// <summary>How much of the content shows, across and down, one where all of it does.</summary>
	public (double X, double Y) Share => (_width <= 0 ? 1 : _width / (_width + Room.X), _height <= 0 ? 1 : _height / (_height + Room.Y));

	/// <summary>How the content is drawn now: narrower than the view it stands in its middle, else from its pad.</summary>
	public CUiViewed Viewed
	{
		get
		{
			double left = Room.X > 0 ? _pad.Left : _pad.Left + (_width - _pad.Across - _content.W * Zoom) / 2;
			return new CUiViewed(left - _content.X * Zoom - At.X, _pad.Top - _content.Y * Zoom - At.Y, Zoom);
		}
	}

	/// <summary>Sent a distance from where it was last sent.</summary>
	public void By(double across, double down) => Aim = Held((Aim.X + across, Aim.Y + down));

	/// <summary>Moved with the pointer: there at once.</summary>
	public void Drag(double across, double down) => At = Aim = Held((At.X - across, At.Y - down));

	/// <summary>Sent to shares of its room, or put there at once.</summary>
	public void To(double across, double down, bool eased)
	{
		Aim = (Math.Clamp(across, 0, 1) * Room.X, Math.Clamp(down, 0, 1) * Room.Y);
		if (!eased)
		{
			At = Aim;
		}
	}

	/// <summary>Back at its upper left corner: it shows something else.</summary>
	public void Reset() => At = Aim = (0, 0);

	/// <summary>So many seconds later.</summary>
	public void Step(double seconds)
	{
		double share = 1 - Math.Exp(-CUiScrolling.Rate * Math.Max(0, seconds));
		At = (At.X + (Aim.X - At.X) * share, At.Y + (Aim.Y - At.Y) * share);
		if (Math.Abs(Aim.X - At.X) < 0.3 && Math.Abs(Aim.Y - At.Y) < 0.3)
		{
			At = Aim;
		}
	}

	private (double X, double Y) Held((double X, double Y) at) => (Math.Clamp(at.X, 0, Room.X), Math.Clamp(at.Y, 0, Room.Y));
}
