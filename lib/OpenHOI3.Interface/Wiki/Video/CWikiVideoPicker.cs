using System;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The video dialog's map, on which a film's area is drawn (<c>docs/mechanics/video.md</c>, section 8, <i>The picker</i>):
/// the part of the world it shows, zoomed and moved, and what the pointer does on it - draws a rectangle, moves the one
/// there is or takes it by a corner (<see cref="CWikiVideoBox"/>). Places in the picture are shares of it from its top left
/// corner; places on the map are map pixels, y counting north. Draws nothing and reads nothing of the game.
/// </summary>
public sealed class CWikiVideoPicker
{
	/// <summary>The closest the picture shows the map, the whole width being 1; and what a notch of the wheel changes it by.</summary>
	public const double MostZoom = 8, Notch = 1.25;

	/// <summary>A region narrower than a <see cref="CloseUnder"/>th of the map is shown close, the picture so many times its width.</summary>
	private const double CloseUnder = 5, About = 3;

	private readonly int _width, _height;
	private readonly double _aspect;

	/// <summary>The western column and the northern edge's row of what is shown.</summary>
	private double _west, _north;

	private (double X, double Y) _pressed;
	private CWikiMapView _held;
	private double _slack;
	private bool _moved;

	public CWikiVideoPicker(int mapWidth, int mapHeight, double aspect)
	{
		_width = mapWidth;
		_height = mapHeight;
		_aspect = aspect;
		_north = mapHeight;
	}

	/// <summary>How close the map is shown: 1 the whole of it.</summary>
	public double Zoom { get; private set; } = 1;

	/// <summary>What the button holds, from its press to its letting go.</summary>
	public EWikiVideoGrip Held { get; private set; }

	/// <summary>The map pixels the picture shows across.</summary>
	public double Across => _width / Zoom;

	private double Down => _height / Zoom;

	/// <summary>The place on the map under a place in the picture.</summary>
	public (double X, double Y) MapAt(double u, double v) => (_west + u * Across, _north - v * Down);

	/// <summary>Where in the picture a place on the map is: outside 0 to 1 where it is not shown.</summary>
	public (double U, double V) PictureAt(double x, double y) => ((x - _west) / Across, (_north - y) / Down);

	/// <summary>The part of a picture of the whole map that is shown: its left, top, right and bottom as shares.</summary>
	public (double Left, double Top, double Right, double Bottom) Part =>
		(_west / _width, (_height - _north) / _height, (_west + Across) / _width, (_height - _north + Down) / _height);

	/// <summary>The wheel turned so many notches over a place in the picture, which stays where it is.</summary>
	public void Turn(double u, double v, double notches)
	{
		(double x, double y) = MapAt(u, v);
		Zoom = Math.Clamp(Zoom * Math.Pow(Notch, notches), 1, MostZoom);
		Place(x - u * Across, y + v * Down);
	}

	/// <summary>The map pulled along with the pointer, by shares of the picture.</summary>
	public void Pull(double right, double down) => Place(_west - right * Across, _north + down * Down);

	/// <summary>A region brought into view: the whole map for a wide one, close about a small one.</summary>
	public void Show(CWikiMapView view)
	{
		Zoom = view.Width * CloseUnder < _width ? Math.Clamp(_width / (view.Width * About), 1, MostZoom) : 1;
		Place(view.X + view.Width / 2.0 - Across / 2, view.Y + view.Height / 2.0 + Down / 2);
	}

	private void Place(double west, double north)
	{
		_west = Math.Clamp(west, 0, _width - Across);
		_north = Math.Clamp(north, Down, _height);
	}

	/// <summary>
	/// What a press at a place on the map would take hold of: a corner of the player's rectangle within
	/// <paramref name="reach"/> map pixels, the rectangle inside it, else a new one. <paramref name="box"/> is null where the
	/// region is none of his - a preset's, the page's: a drag anywhere then draws - and <paramref name="anew"/> (Shift) draws
	/// a new one over the old.
	/// </summary>
	public static EWikiVideoGrip GripAt(double x, double y, CWikiMapView? box, double reach, bool anew)
	{
		if (box is not { } b || anew)
		{
			return EWikiVideoGrip.Draw;
		}
		double east = b.X + b.Width, north = b.Y + b.Height;
		bool atWest = Math.Abs(x - b.X) <= reach, atEast = Math.Abs(x - east) <= reach;
		bool atSouth = Math.Abs(y - b.Y) <= reach, atNorth = Math.Abs(y - north) <= reach;
		if (atWest && atNorth || atEast && atSouth)
		{
			return EWikiVideoGrip.CornerFalling;
		}
		if (atWest && atSouth || atEast && atNorth)
		{
			return EWikiVideoGrip.CornerRising;
		}
		return x >= b.X && x <= east && y >= b.Y && y <= north ? EWikiVideoGrip.Move : EWikiVideoGrip.Draw;
	}

	/// <summary>The button pressed at a place on the map, as <see cref="GripAt"/> tells; nothing changes until it is dragged past <paramref name="slack"/> map pixels.</summary>
	public void Press(double x, double y, CWikiMapView? box, double reach, bool anew, double slack)
	{
		Held = GripAt(x, y, box, reach, anew);
		_pressed = (x, y);
		_slack = slack;
		_moved = false;
		_held = box ?? default;
		if (Held is EWikiVideoGrip.CornerFalling or EWikiVideoGrip.CornerRising)
		{
			// The corner across from the one taken stays where it is.
			_held = new CWikiMapView(x < _held.X + _held.Width / 2.0 ? _held.X + _held.Width : _held.X,
				y < _held.Y + _held.Height / 2.0 ? _held.Y + _held.Height : _held.Y, 0, 0);
		}
	}

	/// <summary>The pointer dragged to a place on the map: the rectangle it makes, or null where it has not moved far enough to mean one.</summary>
	public CWikiMapView? Drag(double x, double y)
	{
		if (Held == EWikiVideoGrip.None || !_moved && Math.Max(Math.Abs(x - _pressed.X), Math.Abs(y - _pressed.Y)) <= _slack)
		{
			return null;
		}
		_moved = true;
		return Held switch
		{
			EWikiVideoGrip.Draw => CWikiVideoBox.Dragged(Math.Clamp(_pressed.X, 0, _width), Math.Clamp(_pressed.Y, 0, _height), x, y, _aspect, _width, _height),
			EWikiVideoGrip.Move => CWikiVideoBox.Moved(_held, x - _pressed.X, y - _pressed.Y, _width, _height),
			_ => CWikiVideoBox.Dragged(_held.X, _held.Y, x, y, _aspect, _width, _height),
		};
	}

	/// <summary>The button let go.</summary>
	public void Release() => Held = EWikiVideoGrip.None;
}
