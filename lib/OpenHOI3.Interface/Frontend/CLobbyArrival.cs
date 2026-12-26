using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Interface.Frontend;

/// <summary>
/// The lobby's arrival by the clock (<c>docs/mechanics/frontendlook.md</c>, section 7): the main menu fading off the map,
/// the camera coming up from its start to the lobby's view - leaning forward, rising and moving to the lobby's middle
/// together, eased in and out, its height by ratio so that the rise is as even as a zoom - and each group of elements
/// coming in as the main menu's entrance does.
/// </summary>
public sealed class CLobbyArrival
{
	private readonly CLobbyLook _look;
	private readonly List<CEntrance> _groups;

	public CLobbyArrival(CLobbyLook look)
	{
		_look = look;
		_groups = look.Groups.Select(group => new CEntrance(group with { Reveal = 0f })).ToList();
	}

	/// <summary>How much of the main menu is still over the map, 1 to 0.</summary>
	public float Menu(double seconds)
	{
		return _look.Fade <= 0f ? 0f : 1f - Loading.CSlideshow.Smooth((float)(seconds / _look.Fade));
	}

	/// <summary>
	/// The camera at a time, for the lobby's own height <paramref name="height"/>: how far it leans, how high it is, and
	/// its view's middle off the lobby's, in map pixels.
	/// </summary>
	public (float Tilt, float Height, Vector2 Offset) Camera(double seconds, float height)
	{
		if (_look.Camera is not { } camera)
		{
			return (0f, height, Vector2.Zero);
		}
		float s = camera.Time <= 0f ? (seconds >= camera.Delay ? 1f : 0f)
			: Math.Clamp((float)((seconds - camera.Delay) / camera.Time), 0f, 1f);
		// Eased in and out, more gently than a smoothstep: s^3 (6 s^2 - 15 s + 10).
		float e = s * s * s * (s * (6f * s - 15f) + 10f);
		float rise = MathF.Exp(MathF.Log(camera.Height) + (MathF.Log(height) - MathF.Log(camera.Height)) * e);
		return (camera.Tilt * (1f - e), rise, camera.From * (1f - e));
	}

	/// <summary>
	/// The map's focus at a time: its blur, in halvings of the screen's detail, and how much of its light is still held
	/// back, 0 to 1 - both easing to nought as the camera's move does.
	/// </summary>
	public (float Blur, float Dark) Focus(double seconds)
	{
		if (_look.Focus is not { } focus)
		{
			return (0f, 0f);
		}
		float s = focus.Time <= 0f ? (seconds >= focus.Delay ? 1f : 0f)
			: Math.Clamp((float)((seconds - focus.Delay) / focus.Time), 0f, 1f);
		float e = s * s * s * (s * (6f * s - 15f) + 10f);
		return (focus.Blur * (1f - e), focus.Dark * (1f - e));
	}

	/// <summary>Element <paramref name="index"/> of group <paramref name="group"/>: its offset, its alpha, whether it has arrived.</summary>
	public (Vector2 Offset, float Alpha, bool Arrived) Element(int group, int index, double seconds)
	{
		return _groups[group].Element(index, seconds);
	}

	/// <summary>How long the main menu takes to fade off the map, and back onto it.</summary>
	public double Fade => Math.Max(0, _look.Fade);

	/// <summary>When everything has come: the menu gone, the camera at the lobby's view and every element in place.</summary>
	public double Length
	{
		get
		{
			double camera = _look.Camera is { } c ? c.Delay + c.Time : 0;
			double focus = _look.Focus is { } f ? f.Delay + f.Time : 0;
			return _groups.Select(group => group.Length).Append(Fade).Append(camera).Append(focus).Max();
		}
	}

	/// <summary>Whether everything has come by a time.</summary>
	public bool Over(double seconds) => seconds >= Length;
}
