using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for a mod's map look that leans the camera (<c>docs/mechanics/mapdraw.md</c>, section 9): where something drawn
/// over the map in the 2D view's own space - a stack of counters at its place - is to be drawn so that it shows where its
/// place is on the leant ground, standing up and as large as its distance from the eye has it. The 2D view is the flat
/// camera's - its middle, its zoom - so a point of the screen is (middle + (screen − size / 2) / zoom) in it.
/// </summary>
public sealed class CLeanView
{
	private readonly CMapSurfaceCamera _camera;
	private readonly Vector2 _centre;
	private readonly float _zoom;
	private readonly Vector2 _screen;
	private readonly int _mapHeight;

	public CLeanView(Vector2 centre, float zoom, Vector2 screen, int mapWidth, int mapHeight, float tilt, float turn = 0f)
	{
		_camera = new CMapSurfaceCamera(centre, zoom, screen, mapWidth, mapHeight, tilt: tilt, turn: turn);
		_centre = centre;
		_zoom = zoom;
		_screen = screen;
		_mapHeight = mapHeight;
	}

	/// <summary>The camera it leans by.</summary>
	public CMapSurfaceCamera Camera => _camera;

	/// <summary>
	/// The point of the 2D view's space a map point is to be drawn at, and the scale for its distance - 1 at the camera's
	/// height, the middle of the screen; null where the point is behind the eye.
	/// </summary>
	public (Vector2 Flat, float Scale)? Place(Vector2 mapPoint)
	{
		(Vector2 screen, float depth) = _camera.Project(mapPoint);
		if (depth <= 1e-3f || float.IsNaN(screen.X))
		{
			return null;
		}
		return (_centre + (screen - _screen / 2f) / _zoom, _camera.Height / depth);
	}

	/// <summary>The rectangle of the map the leant camera sees, in map pixels with rows counting down, its copies not folded.</summary>
	public (Vector2 Min, Vector2 Max) Seen()
	{
		return (new Vector2(_camera.FootX0 + 0.5f, _mapHeight - 0.5f - _camera.FootZ1),
			new Vector2(_camera.FootX1 + 0.5f, _mapHeight - 0.5f - _camera.FootZ0));
	}
}
