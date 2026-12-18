using System;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The original's map camera for the 2D view's: hanging at (0, h, 0) over the origin, looking straight down with north up,
/// its height what makes the 2D zoom - from h it sees 2 h tan(0.785 / 2) of the map from the top of the screen to the
/// bottom - and the map moved under it, each tile's world matrix the tile's middle less the camera's place. A 2D point
/// (X, Y), north up and rows counting down, is the world's (X − 0.5, H − 0.5 − Y). See
/// <c>docs/mechanics/mapdraw.md</c>, section 3.
/// </summary>
public sealed class CMapSurfaceCamera
{
	/// <summary>The original's field of view, top to bottom [exe].</summary>
	public const float FieldOfView = CMapCamera.FieldOfView;

	/// <summary>Its near plane, and the far plane it has [exe].</summary>
	public const float Near = 8f;
	public const float Far = 1200f;

	/// <summary>How far past the camera's height the far plane is kept, where the 2D view goes higher than the original's.</summary>
	private const float FarMargin = 100f;

	/// <param name="centre">The 2D view's middle, in map pixels, rows counting down.</param>
	/// <param name="zoom">Screen pixels to a map pixel.</param>
	/// <param name="screen">The screen's size in pixels.</param>
	/// <param name="mapWidth">The map's width in pixels.</param>
	/// <param name="mapHeight">The map's height in pixels.</param>
	/// <param name="tilt">
	/// Ours, for a mod's lobby (frontendlook.md, section 7): how far the camera leans back from looking straight down, in
	/// radians, still looking at the view's middle from as far away - the north of the map rising to the top of the screen.
	/// Nought, as everywhere else, is the original's camera.
	/// </param>
	public CMapSurfaceCamera(Vector2 centre, float zoom, Vector2 screen, int mapWidth, int mapHeight, float tilt = 0f)
	{
		MapWidth = mapWidth;
		_mapHeight = mapHeight;
		_screen = screen;
		Height = screen.Y / zoom / (2f * MathF.Tan(FieldOfView / 2f));
		X = centre.X - 0.5f;
		Z = mapHeight - 0.5f - centre.Y;
		Tilt = Math.Clamp(tilt, 0f, MostTilt);
		_eye = new Vector3(0, Height * MathF.Cos(Tilt), -Height * MathF.Sin(Tilt));
		View = CD3DMatrix.LookAtLH(_eye, Vector3.Zero, Vector3.UnitZ);
		float aspect = screen.X / screen.Y;
		(FootX0, FootZ0, FootX1, FootZ1, float farthest) = Footprint(aspect);
		float far = Tilt > 0f ? MathF.Max(Far, farthest + FarMargin) : MathF.Max(Far, Height + FarMargin);
		Projection = CD3DMatrix.PerspectiveFovLH(FieldOfView, aspect, Near, far);
		ViewProjection = CD3DMatrix.Multiply(View, Projection);
	}

	/// <summary>The most the camera leans: short of the horizon's coming down into the top of the screen.</summary>
	public const float MostTilt = 1.1f;

	/// <summary>How far the camera leans back from straight down, in radians.</summary>
	public float Tilt { get; }

	/// <summary>The eye, from the view's middle on the ground.</summary>
	private readonly Vector3 _eye;

	/// <summary>
	/// The ground the camera sees, in the world's x and z, the map's copies not folded: from straight down the rectangle
	/// of the screen, leant back a wedge wider at the top, given here as the rectangle around it.
	/// </summary>
	public float FootX0 { get; }
	public float FootZ0 { get; }
	public float FootX1 { get; }
	public float FootZ1 { get; }

	/// <summary>The ground seen by the screen's four corners, and the farthest of them from the eye.</summary>
	private (float X0, float Z0, float X1, float Z1, float Farthest) Footprint(float aspect)
	{
		Vector3 forward = Vector3.Normalize(-_eye);
		Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, forward));
		Vector3 up = Vector3.Cross(forward, right);
		float tanY = MathF.Tan(FieldOfView / 2f);
		float tanX = tanY * aspect;
		float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue, farthest = 0f;
		foreach ((float sx, float sy) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
		{
			Vector3 ray = forward + right * (sx * tanX) + up * (sy * tanY);
			// A ray at or over the horizon is taken as far as eight heights.
			float t = ray.Y < -1e-4f ? MathF.Min(-_eye.Y / ray.Y, 8f * Height / ray.Length()) : 8f * Height / ray.Length();
			Vector3 hit = _eye + ray * t;
			farthest = MathF.Max(farthest, (ray * t).Length());
			x0 = MathF.Min(x0, hit.X);
			x1 = MathF.Max(x1, hit.X);
			z0 = MathF.Min(z0, hit.Z);
			z1 = MathF.Max(z1, hit.Z);
		}
		return (X + x0, Z + z0, X + x1, Z + z1, farthest);
	}

	public int MapWidth { get; }

	private readonly int _mapHeight;
	private readonly Vector2 _screen;

	/// <summary>The eye from the view's middle on the ground, and the way it looks, its right and its up.</summary>
	public (Vector3 Eye, Vector3 Forward, Vector3 Right, Vector3 Up) Axes()
	{
		Vector3 forward = Vector3.Normalize(-_eye);
		Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, forward));
		return (_eye, forward, right, Vector3.Cross(forward, right));
	}

	/// <summary>
	/// Where a point of the map, in map pixels with rows counting down, is on the screen, and how far in front of the eye
	/// it is along the way it looks - the map's copy nearest the camera taken. Nought or less for a point behind the eye.
	/// </summary>
	public (Vector2 Screen, float Depth) Project(Vector2 mapPoint)
	{
		Vector3 forward = Vector3.Normalize(-_eye);
		Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, forward));
		Vector3 up = Vector3.Cross(forward, right);
		var relative = new Vector3(Wrap(mapPoint.X - 0.5f - X), 0f, _mapHeight - 0.5f - mapPoint.Y - Z) - _eye;
		float depth = Vector3.Dot(relative, forward);
		if (depth <= 1e-3f)
		{
			return (new Vector2(float.NaN, float.NaN), depth);
		}
		float tanY = MathF.Tan(FieldOfView / 2f);
		float tanX = tanY * _screen.X / _screen.Y;
		float sx = Vector3.Dot(relative, right) / (depth * tanX);
		float sy = Vector3.Dot(relative, up) / (depth * tanY);
		return (new Vector2((sx + 1f) / 2f * _screen.X, (1f - sy) / 2f * _screen.Y), depth);
	}

	/// <summary>
	/// The point of the map under a point of the screen, in map pixels with rows counting down as the 2D view has them:
	/// the ray through it met with the ground - from straight down, the 2D view's own (centre + offset / zoom); leant
	/// back, farther north toward the top of the screen. A ray at or over the horizon is taken eight heights out.
	/// </summary>
	public Vector2 GroundAt(Vector2 screenPoint)
	{
		Vector3 forward = Vector3.Normalize(-_eye);
		Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitZ, forward));
		Vector3 up = Vector3.Cross(forward, right);
		float tanY = MathF.Tan(FieldOfView / 2f);
		float tanX = tanY * _screen.X / _screen.Y;
		float sx = 2f * screenPoint.X / _screen.X - 1f;
		float sy = 1f - 2f * screenPoint.Y / _screen.Y;
		Vector3 ray = forward + right * (sx * tanX) + up * (sy * tanY);
		float t = ray.Y < -1e-4f ? MathF.Min(-_eye.Y / ray.Y, 8f * Height / ray.Length()) : 8f * Height / ray.Length();
		Vector3 hit = _eye + ray * t;
		return new Vector2(X + hit.X + 0.5f, _mapHeight - 0.5f - (Z + hit.Z));
	}

	/// <summary>The camera's height.</summary>
	public float Height { get; }

	/// <summary>Where it hangs over the map, in the world's x and z.</summary>
	public float X { get; }
	public float Z { get; }

	public float[] View { get; }
	public float[] Projection { get; }
	public float[] ViewProjection { get; }

	/// <summary>
	/// A tile's world matrix: its middle less the camera's place, the copy of the map a width east or west taken where it
	/// is the nearer - the original's wrap. Ours as to which copy: the nearest, which is the one on screen.
	/// </summary>
	public float[] World(float middleX, float middleZ)
	{
		return CD3DMatrix.Translation(Wrap(middleX - X), 0, middleZ - Z);
	}

	/// <summary>
	/// The view with the camera where it hangs over the map rather than over the origin. Ours: with
	/// <see cref="WorldAt"/>, the product a tile is drawn through is the original's - World × View is the same translation
	/// followed by the same look - while the view is one matrix for every tile and a tile's own changes only where it
	/// crosses the seam, so moving the camera sets one matrix and not a thousand (<c>docs/mechanics/mapdraw.md</c>, section 3).
	/// </summary>
	public float[] ViewAt => CD3DMatrix.LookAtLH(new Vector3(X + _eye.X, _eye.Y, Z + _eye.Z), new Vector3(X, 0, Z), Vector3.UnitZ);

	/// <summary>A tile's world matrix to go with <see cref="ViewAt"/>: its middle, moved a map's width where that is nearer.</summary>
	public float[] WorldAt(float middleX, float middleZ)
	{
		return CD3DMatrix.Translation(middleX + Shift(middleX), 0, middleZ);
	}

	/// <summary>How far a tile is moved east or west to the copy of the map nearest the camera: nought or a map's width.</summary>
	public float Shift(float middleX)
	{
		return Wrap(middleX - X) - (middleX - X);
	}

	/// <summary>A distance east of the camera, a map's width added or taken off to bring it nearest.</summary>
	public float Wrap(float dx)
	{
		if (dx > MapWidth / 2f)
		{
			return dx - MapWidth;
		}
		return dx < -MapWidth / 2f ? dx + MapWidth : dx;
	}
}
