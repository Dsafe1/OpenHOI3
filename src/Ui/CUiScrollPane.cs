using System;
using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.Ui;

/// <summary>
/// A declared <c>scroll</c> on the client (<c>docs/mechanics/uilanguage.md</c>, section 16): where its content stands, the
/// rail beside it, and the surface told as either sends it somewhere, which glides it there in the animator's turn.
/// </summary>
public sealed class CUiScrollPane : IUiScrolled
{
	private readonly Action _wanted;

	public CUiScrollPane(Action wanted)
	{
		_wanted = wanted;
	}

	public CUiScrolling Place { get; } = new();

	/// <summary>How far a notch of the wheel sends it, in units.</summary>
	public double Notch { get; set; } = 72;

	/// <summary>What it last showed, by its <c>restart</c>: another, and it stands at its top.</summary>
	public string? Showing { get; set; }

	public CUiRail? Rail { get; set; }

	/// <summary>Whether its rail's strip was kept free as it was last laid out: it begins so the next time.</summary>
	public bool Stripped { get; set; }

	/// <summary>What holds the elements that stand in it; null while none does.</summary>
	public CUiScrollHold? Hold { get; set; }

	/// <summary>When it was last moved on, by the wall's clock; null while it stands.</summary>
	public double? Since { get; set; }

	/// <summary>Put somewhere at once: it stands there already, and is still to be drawn there.</summary>
	public bool Dirty { get; set; }

	public bool Scrolls => Place.Moves;

	public float ScrollShare => Place.Room > 0 ? (float)(Place.At / Place.Room) : 0f;

	public float ViewShare => (float)Place.Share;

	public event Action? Glided;

	public void GlideTo(float share, bool eased)
	{
		Place.To(share, eased);
		Dirty |= !eased;
		_wanted();
	}

	public void GlideNotches(int notches)
	{
		Place.By(notches * Notch);
		_wanted();
	}

	/// <summary>Gliding to a stretch of what it holds, where that is not all in view (<see cref="CUiScrolling.Reach"/>).</summary>
	public void Reach(double top, double height, double shows)
	{
		Place.Reach(top, height, shows);
		_wanted();
	}

	/// <summary>Put so far down at once, as far as there is room.</summary>
	public void StandAt(double down)
	{
		Place.Stand(down);
		Dirty = true;
		_wanted();
	}

	/// <summary>It stands elsewhere, or its room is another: its rail follows.</summary>
	public void Moved()
	{
		Hold?.Move(Place.At);
		Glided?.Invoke();
	}
}
