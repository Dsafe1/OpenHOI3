using System;

namespace OpenHOI3.Ui;

/// <summary>One way a <c>view</c> moves, down or across, as its rail there has it.</summary>
public sealed class CUiViewAxis : IUiScrolled
{
	private readonly CUiViewPane _pane;
	private readonly bool _across;

	public CUiViewAxis(CUiViewPane pane, bool across)
	{
		_pane = pane;
		_across = across;
	}

	private double Of((double X, double Y) pair) => _across ? pair.X : pair.Y;

	private double Room => Of(_pane.Place.Room);

	public bool Scrolls => Room > 0.5;

	public float ScrollShare => Scrolls ? (float)(Of(_pane.Place.At) / Room) : 0f;

	public float ViewShare => (float)Of(_pane.Place.Share);

	public event Action? Glided;

	public void GlideTo(float share, bool eased)
	{
		(double x, double y) = (_pane.Place.Room.X > 0 ? _pane.Place.Aim.X / _pane.Place.Room.X : 0, _pane.Place.Room.Y > 0 ? _pane.Place.Aim.Y / _pane.Place.Room.Y : 0);
		_pane.GlideTo(_across ? share : x, _across ? y : share, eased);
	}

	public void GlideNotches(int notches) => _pane.GlideNotches(notches, _across);

	/// <summary>The view stands elsewhere, or is larger or smaller: its rail is drawn again.</summary>
	internal void Tell() => Glided?.Invoke();
}
