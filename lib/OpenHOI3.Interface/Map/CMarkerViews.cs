using System;
using System.Numerics;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The two views a mod may give a marker on the map (<c>docs/mechanics/uilanguage.md</c>, section 11.7, <c>views</c>): the one it
/// is laid out as, from close by, and a small one from far off, with the camera's heights the one becomes the other at.
/// </summary>
/// <param name="Opens">Under this height of the camera's it opens.</param>
/// <param name="Closes">Over this one it closes; between the two it stays as it is, so that it never goes to and fro at one height.</param>
/// <param name="Size">Its box in the far view, in units.</param>
/// <param name="Grip">How far past its box it is still pressed and pointed at, in units.</param>
/// <param name="Way">The way from the one to the other.</param>
/// <param name="Wait">How many seconds the pointer is on a small one before it opens under it.</param>
public sealed record CMarkerViews(float Opens, float Closes, Vector2 Size, float Grip, CUiMotionSpec Way, double Wait)
{
	private const double DefaultTime = 0.22, DefaultWait = 0.08;
	private const string DefaultEase = "in_out_cubic";
	private const float DefaultGrip = 3f;

	/// <summary>A marker's, by its declaration's keys; null where it has no second view.</summary>
	public static CMarkerViews? Of(CUiProps marker, CUiLook look)
	{
		if (marker.Get("views")?.Block is not { } views || views.Get("opens") is not { } opens || views.Get("size") is not { Items.Count: 2 } size)
		{
			return null;
		}
		CUiMotionSpec way = views.Get("as") is { } named ? look.MotionOf(named)
			: new CUiMotionSpec(DefaultTime * look.Pace, new CUiEaseSpec(DefaultEase));
		way = new CUiMotionSpec(views.Get("time") is { } time ? look.Seconds(time) : way.Time, views.Get("ease") is { } ease ? CUiEaseSpec.Of(ease) : way.Ease);
		float under = (float)look.NumberOf(opens);
		return new CMarkerViews(under, Math.Max(under, views.Get("closes") is { } closes ? (float)look.NumberOf(closes) : under),
			new Vector2((float)look.NumberOf(size.Items[0]), (float)look.NumberOf(size.Items[1])),
			views.Get("grip") is { } grip ? (float)look.NumberOf(grip) : DefaultGrip, way,
			views.Get("wait") is { } wait ? look.NumberOf(wait) : DefaultWait);
	}

	/// <summary>Whether it is the near view at a height, by which it was till now.</summary>
	public bool IsNear(float height, bool was) => height < Opens || (was && height <= Closes);

	/// <summary>How open it is so many seconds into its way, nought the far view and one the near.</summary>
	public double OpenAt(double seconds) => Way.Time <= 0 ? (seconds > 0 ? 1 : 0) : Math.Clamp(CUiMotion.Share(Way, seconds), 0, 1);

	/// <summary>Whether a point is on a marker so open: on its box as it is drawn, or no further past it than the grip.</summary>
	/// <param name="off">How far from its middle, in its units.</param>
	/// <param name="near">Its box in the near view.</param>
	public bool Holds(Vector2 off, Vector2 near, double open)
	{
		Vector2 box = Size + (near - Size) * (float)open;
		return Math.Abs(off.X) <= box.X / 2f + Grip && Math.Abs(off.Y) <= box.Y / 2f + Grip;
	}
}
