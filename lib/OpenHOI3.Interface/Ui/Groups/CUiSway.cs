using System;
using System.Numerics;

namespace OpenHOI3.Interface.Ui.Groups;

/// <summary>
/// The map's camera as a <c>lean</c> or a <c>sway</c> group feels it (<c>docs/mechanics/uilanguage.md</c>, section 15.3), with no
/// engine: told each frame where the camera stands, it answers how fast that moves across and down the screen, a share of a
/// full speed either way, eased - and is exactly nought again once the camera has stood still.
/// </summary>
public sealed class CUiSway
{
	/// <summary>The camera's speed, in the screen's pixels a second, that is felt whole.</summary>
	private const double FullSpeed = 2400;

	/// <summary>How quickly a motion is felt and let go, a share a second (an <c>approach</c>).</summary>
	private const double Rate = 3;

	/// <summary>What is left of a motion that is let go: a hundredth of a unit of a group moved ten.</summary>
	private const double Least = 0.001;

	private Vector3 _camera;

	/// <summary>The camera going to the right, -1 to 1.</summary>
	public double X { get; private set; }

	/// <summary>The camera going down, -1 to 1.</summary>
	public double Y { get; private set; }

	/// <summary>The camera a frame on: its middle in the map's pixels and its zoom, nought where there is none. Answers whether what is felt changed.</summary>
	/// <param name="let">How much of it the player lets the interface feel, nought to one.</param>
	public bool Advance(Vector3 camera, double seconds, double let)
	{
		double x = 0, y = 0;
		if (seconds > 0 && _camera.Z > 0 && camera.Z > 0)
		{
			x = Math.Clamp((camera.X - _camera.X) * camera.Z / seconds / FullSpeed, -1, 1) * let;
			y = Math.Clamp((camera.Y - _camera.Y) * camera.Z / seconds / FullSpeed, -1, 1) * let;
		}
		_camera = camera;
		(double wasX, double wasY) = (X, Y);
		X = Eased(X, x, seconds);
		Y = Eased(Y, y, seconds);
		return X != wasX || Y != wasY;
	}

	private static double Eased(double at, double to, double seconds)
	{
		at += (to - at) * (1 - Math.Exp(-Rate * Math.Max(0, seconds)));
		return to == 0 && Math.Abs(at) < Least ? 0 : at;
	}
}
