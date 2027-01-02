using System;
using System.Numerics;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Interface.Ui.Groups;

/// <summary>
/// The in-game interface's plane following the map's camera (<c>docs/mechanics/uilanguage.md</c>, section 15.3), with no
/// engine: told each frame where the camera stands, it feels how fast that moves - across and down the screen, and nearer or
/// further - leans against it, and settles again. **At rest it is exactly at rest**: what is left of a motion too small to
/// see is let go, so that nothing is moved in a frame the camera stands still.
/// <para><see cref="At"/> is the plane's lean at a place: the perspective of <see cref="CHudTilt.Forward"/> there to the first
/// order, a transform a window can be drawn and pressed through; over a window as wide as the screen it is within a unit of
/// the perspective itself.</para>
/// </summary>
public sealed class CUiPlaneMotion
{
	/// <summary>The camera's speed, in the screen's pixels a second and in doublings of its zoom, that is felt whole.</summary>
	private const double FullSpeed = 2400, FullDive = 3;

	/// <summary>How quickly a motion is felt and let go, a share a second (an <c>approach</c>).</summary>
	private const double SwayRate = 3, DiveRate = 4, RiseRate = 2.5;

	/// <summary>What is left of a motion that is let go: a hundredth of a pixel at the screen's edge.</summary>
	private const double Least = 0.0004;

	private readonly CHudPlaneLook _look;
	private Vector3 _camera;
	private double _swayX, _swayY, _depth;

	public CUiPlaneMotion(CHudPlaneLook look)
	{
		_look = look;
	}

	public CUiPlanePose Pose { get; private set; }

	/// <summary>
	/// The camera a frame on: its middle in the map's pixels and its zoom, nought where there is none. Answers whether the plane
	/// moved.
	/// </summary>
	/// <param name="let">How much of it the player lets the interface feel, nought to one.</param>
	/// <param name="screenW">The canvas, in units.</param>
	public bool Advance(Vector3 camera, double seconds, double let, double screenW, double screenH)
	{
		double x = 0, y = 0, dive = 0;
		if (seconds > 0 && _camera.Z > 0 && camera.Z > 0)
		{
			x = Math.Clamp((camera.X - _camera.X) * camera.Z / seconds / FullSpeed, -1, 1) * let;
			y = Math.Clamp((camera.Y - _camera.Y) * camera.Z / seconds / FullSpeed, -1, 1) * let;
			dive = Math.Log(camera.Z / _camera.Z) / seconds / FullDive;
		}
		_camera = camera;
		_swayX = Eased(_swayX, x, SwayRate, seconds);
		_swayY = Eased(_swayY, y, SwayRate, seconds);
		_depth = Eased(_depth, Math.Clamp(dive, -1, 1) * let, Math.Abs(dive) > 0.02 ? DiveRate : RiseRate, seconds);
		CUiPlanePose pose = PoseOf(screenW, screenH);
		bool moved = pose != Pose;
		Pose = pose;
		return moved;
	}

	private static double Eased(double at, double to, double rate, double seconds)
	{
		double next = at + (to - at) * (1 - Math.Exp(-rate * Math.Max(0, seconds)));
		return to == 0 && Math.Abs(next) < Least ? 0 : next;
	}

	private CUiPlanePose PoseOf(double screenW, double screenH)
	{
		double pitch = _depth * _look.Pitch + _swayY * _look.PitchSway, yaw = _swayX * _look.YawSway;
		return new CUiPlanePose(pitch, yaw, Math.Max(_depth * _look.Push, Cover(pitch, yaw, screenW, screenH)), -_swayX * _look.Sway, -_swayY * _look.Sway);
	}

	/// <summary>
	/// How much nearer the plane must come, turned so, to cover the screen still: at the screen's corners and the middles of its
	/// edges, the point of the plane that shows there no further out than the edge.
	/// </summary>
	public static double Cover(double pitch, double yaw, double screenW, double screenH)
	{
		if (pitch == 0 && yaw == 0)
		{
			return 0;
		}
		double f = screenH * CHudTilt.Eye, need = 1;
		(double sy, double cy) = Math.SinCos(yaw);
		(double sp, double cp) = Math.SinCos(pitch);
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				double qx = i * screenW / 2, qy = j * screenH / 2;
				double x = qx * f / (f * cy - qx * sy);
				double y = qy * (f + x * sy) / f;
				double flatY = y * f / (f * cp - y * sp);
				double flatX = x * (f + flatY * sp) / f;
				need = Math.Max(need, Math.Max(Math.Abs(flatX) / (screenW / 2), Math.Abs(flatY) / (screenH / 2)));
			}
		}
		return need - 1;
	}

	/// <summary>The plane's lean about a point of the canvas: what stands there moved, scaled and slanted as that part of the plane is.</summary>
	public static CUiPlaneLean At(CUiPlanePose pose, double x, double y, double screenW, double screenH)
	{
		if (pose == CUiPlanePose.Rest)
		{
			return CUiPlaneLean.None;
		}
		const float Step = 8f;
		var flat = new Vector2((float)(x - screenW / 2), (float)(y - screenH / 2));
		Vector2 Seen(float dx, float dy) => CHudTilt.Forward(flat + new Vector2(dx, dy), (float)screenH, (float)pose.Pitch, (float)pose.Yaw, (float)pose.Push);
		Vector2 at = Seen(0, 0);
		Vector2 across = (Seen(Step, 0) - Seen(-Step, 0)) / (2 * Step), down = (Seen(0, Step) - Seen(0, -Step)) / (2 * Step);
		return new CUiPlaneLean(across.X, across.Y, down.X, down.Y,
			at.X + screenW / 2 + pose.X - across.X * x - down.X * y,
			at.Y + screenH / 2 + pose.Y - across.Y * x - down.Y * y);
	}
}
