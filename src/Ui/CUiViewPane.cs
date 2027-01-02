using System;
using Godot;
using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.Ui;

/// <summary>
/// A declared <c>view</c> on the client (<c>docs/mechanics/uilanguage.md</c>, section 16): where its content stands, its two
/// rails, and the surface told as the wheel, a rail or a drag sends it somewhere, which moves it there in the animator's turn.
/// </summary>
public sealed class CUiViewPane
{
	private readonly Action _wanted;

	public CUiViewPane(Action wanted)
	{
		_wanted = wanted;
		Down = new CUiViewAxis(this, across: false);
		Across = new CUiViewAxis(this, across: true);
	}

	public CUiViewing Place { get; } = new();

	/// <summary>How far a notch of the wheel sends it, in units.</summary>
	public double Notch { get; set; } = 72;

	/// <summary>Whether the pointer held on it moves it.</summary>
	public bool Drags { get; set; } = true;

	/// <summary>What a click of the right button on it does as the window stands now; null, or answering null, for nothing.</summary>
	public Func<Action?>? RightPress { get; set; }

	/// <summary>What its rails move, down and across.</summary>
	public CUiViewAxis Down { get; }

	public CUiViewAxis Across { get; }

	public CUiRail? RailDown { get; set; }

	public CUiRail? RailAcross { get; set; }

	/// <summary>What holds the elements that stand in it; null while none does.</summary>
	public CUiViewHold? Hold { get; set; }

	/// <summary>When it was last moved on, by the wall's clock; null while it stands.</summary>
	public double? Since { get; set; }

	/// <summary>Put somewhere at once: it stands there already, and is still to be drawn there.</summary>
	public bool Dirty { get; set; }

	public void GlideNotches(int notches, bool across)
	{
		Place.By(across ? notches * Notch : 0, across ? 0 : notches * Notch);
		_wanted();
	}

	public void Drag(Vector2 moved)
	{
		Place.Drag(moved.X, moved.Y);
		Dirty = true;
		_wanted();
	}

	public void GlideTo(double across, double down, bool eased)
	{
		Place.To(across, down, eased);
		Dirty |= !eased;
		_wanted();
	}

	public void Reset()
	{
		Place.Reset();
		Dirty = true;
		_wanted();
	}

	/// <summary>It stands elsewhere, or its room is another: what it holds and its rails follow.</summary>
	public void Moved()
	{
		Hold?.Move(Place.Viewed);
		Down.Tell();
		Across.Tell();
	}
}
