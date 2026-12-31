using System;
using Godot;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, under an enhanced mod's map look (the player's Legacy map off; <c>docs/mechanics/mapdraw.md</c>, section 9):
/// a change of map mode faded in from the last frame rather than cut, a game opening with the camera coming down onto
/// the player's country, and the camera gliding to a province it is sent to rather than jumping.
/// </summary>
public partial class CMapView
{
	/// <summary>How long a change of map mode takes to fade in.</summary>
	private const float ModeFadeSeconds = 0.45f;

	/// <summary>
	/// The last frame before a change of map mode, laid over the screen under the interface - a layer of its own, the
	/// view's own, so under the interface's layer made after the view - and faded out.
	/// </summary>
	private TextureRect? _modeFade;
	private CanvasLayer? _modeFadeLayer;
	private float _modeFadeLeft;

	/// <summary>Whether a change of mode fades: once the game is on screen, not while it is made behind the loading screen.</summary>
	public bool FadesModes { get; set; }

	/// <summary>Whether the map is drawn in the mod's look: the effect files' map colours defined.</summary>
	public bool NewLook => _surface is { KnowledgeInAlpha: true };

	/// <summary>
	/// The frame now on screen kept and laid over the map, where the mode then changes under it and it fades out: in the
	/// mod's look alone, and only once the view is drawing.
	/// </summary>
	private void FadeModeFrom()
	{
		if (!FadesModes || !Gui.CInterfaceMotion.Animations || !NewLook || !IsInsideTree())
		{
			return;
		}
		Image shot = GetViewport().GetTexture().GetImage();
		if (shot is null || shot.IsEmpty())
		{
			return;
		}
		if (_modeFade is null)
		{
			_modeFadeLayer = new CanvasLayer { Name = "ModeFade", Layer = 1 };
			_modeFade = new TextureRect
			{
				Name = "LastFrame", ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore,
			};
			_modeFade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			_modeFadeLayer.AddChild(_modeFade);
			// After the screen pass's layer (CMapViewScreen), so the frame kept - already graded - is not graded again.
			AddChild(_modeFadeLayer);
		}
		// The last picture and the screen's read given back at once: engine images left to the collector pile up.
		Texture2D? before = _modeFade.Texture;
		_modeFade.Texture = ImageTexture.CreateFromImage(shot);
		before?.Dispose();
		shot.Dispose();
		_modeFade.Modulate = Colors.White;
		_modeFade.Visible = true;
		_modeFadeLeft = ModeFadeSeconds;
	}

	/// <summary>The last frame faded out, a step of a frame.</summary>
	private void StepModeFade(double delta)
	{
		if (_modeFade is null || _modeFadeLeft <= 0f)
		{
			return;
		}
		// A frame's step held to a thirtieth: the change's own frame is long - the colours made again - and would take the
		// whole fade with it.
		_modeFadeLeft -= (float)Gui.CInterfaceMotion.Step(Math.Min(delta, 1.0 / 30));
		if (_modeFadeLeft <= 0f)
		{
			_modeFade.Visible = false;
			_modeFade.Texture = null;
			return;
		}
		float t = 1f - _modeFadeLeft / ModeFadeSeconds;
		_modeFade.Modulate = new Color(1, 1, 1, 1f - t * t * (3f - 2f * t));
	}

	// ----------------------------------------------------------------------------------------------------- the opening

	/// <summary>The opening's heights and how far through it is; null when none is playing.</summary>
	private (float From, float To, float Seconds, float Done)? _opening;

	/// <summary>
	/// The camera brought down from a height so many times the present one to the present one over so many seconds,
	/// eased - the game's opening over the player's country. Anything the player does with the camera ends it there.
	/// </summary>
	public void PlayOpening(float higher, float seconds)
	{
		if (!NewLook)
		{
			return;
		}
		float to = CameraHeight;
		float from = Mathf.Min(to * higher, HighestHeight());
		if (from <= to)
		{
			return;
		}
		StopEase(height: true);
		_opening = (from, to, seconds, 0f);
		SetZoom(CMapCamera.ZoomAt(from, GetViewportRect().Size.Y));
	}

	/// <summary>The map's coming into focus: where it starts, its delay and length, and how far through it is.</summary>
	private (float Blur, float Dark, float Grey, float Delay, float Seconds, float Done)? _focusing;

	/// <summary>How much longer than the light the colour takes to come back: it arrives last.</summary>
	private const float GreyLonger = 1.6f;

	/// <summary>
	/// The map drawn blurred by <paramref name="blur"/> and darkened by <paramref name="dark"/>, both easing to nought over
	/// <paramref name="seconds"/> after <paramref name="delay"/> - the game's opening coming up from black
	/// (<see cref="Focus"/>). Under the new look alone; a frame's step held to a thirtieth of a second, so that the long
	/// first frames of a game do not pass it by.
	/// </summary>
	public void PlayFocus(float blur, float dark, float delay, float seconds, float grey = 0f)
	{
		if (!NewLook)
		{
			return;
		}
		_focusing = (blur, dark, grey, delay, Mathf.Max(seconds, 0.01f), 0f);
		Focus = (blur, dark);
		FocusGrey = grey;
	}

	private void StepFocus(double delta)
	{
		if (_focusing is not { } focusing)
		{
			return;
		}
		float done = focusing.Done + Mathf.Min((float)delta, 1f / 30f);
		float s = Mathf.Clamp((done - focusing.Delay) / focusing.Seconds, 0f, 1f);
		s = s * s * s * (s * (s * 6f - 15f) + 10f);
		Focus = (focusing.Blur * (1f - s), focusing.Dark * (1f - s));
		float g = Mathf.Clamp((done - focusing.Delay) / (focusing.Seconds * GreyLonger), 0f, 1f);
		g = g * g * (3f - 2f * g);
		FocusGrey = focusing.Grey * (1f - g);
		_focusing = done >= focusing.Delay + focusing.Seconds * (focusing.Grey > 0f ? GreyLonger : 1f) ? null : focusing with { Done = done };
	}

	// ----------------------------------------------------------------------------------------------------- the glide

	/// <summary>
	/// Whether the camera glides where it is sent - a province chosen in the lobby, the outliner, a battle, a message's
	/// Go To - set once the view is on screen; never while a game is made behind the loading screen, and never with the
	/// player's Legacy map on, where it is put there at once as the original puts it.
	/// </summary>
	public bool Glides { get; set; }

	/// <summary>The glide the camera is on, or null (<see cref="CCameraGlide"/>).</summary>
	private CCameraGlide? _glide;

	/// <summary>
	/// The camera taken to <paramref name="to"/> over a moment, and to <paramref name="height"/> where one is asked for - else a
	/// zoom that is going on goes on under it (<see cref="CCameraGlide"/>), the spot it held let go of. False where it is not to
	/// glide, for the caller to put it there.
	/// </summary>
	private bool GlideTo(Vector2 to, float? height)
	{
		if (!Glides || !Gui.CInterfaceMotion.Animations || !NewLook || !IsVisibleInTree() || CameraSettings?.Invoke().Legacy == true)
		{
			return false;
		}
		Vector2 from = _camera.Position;
		// The short way round the map, as the camera's ease goes.
		to.X = from.X + Mathf.Wrap(to.X - from.X, -_map.Width / 2f, _map.Width / 2f);
		// How far, in screens at the present zoom.
		float screens = (to - from).Length() * _camera.Zoom.X / Mathf.Max(GetViewportRect().Size.Y, 1f);
		if (screens < 0.02f && (height is not { } asked || Mathf.Abs(asked - CameraHeight) < 0.5f))
		{
			return false;
		}
		_opening = null;
		EndGlide();
		_aimWanted = null;
		_aimSpeed = Vector2.Zero;
		if (height is not null)
		{
			_heightWanted = null;
			_heightLead = null;
			_heightSpeed = 0f;
		}
		_glide = new CCameraGlide(new System.Numerics.Vector2(from.X, from.Y), new System.Numerics.Vector2(to.X, to.Y), CameraHeight, height, screens);
		_hold.Release(_glide.Way);
		return true;
	}

	/// <summary>
	/// The glide ended where it is: the player moved the map, or sent it elsewhere. The height goes on to what it was to be -
	/// a zoom's, a glide's own - and comes down from what the journey had lifted it by, as fast as it was changing.
	/// </summary>
	private void EndGlide()
	{
		_hand.Stop();
		if (_glide is not { } glide)
		{
			return;
		}
		_glide = null;
		float goal = _heightWanted ?? glide.HeightTo ?? glide.Height;
		if (Mathf.Abs(goal - CameraHeight) > goal * 1e-4f)
		{
			_heightWanted = goal;
			_heightSpeed += glide.HeightSpeed(lifted: true);
		}
	}

	/// <summary>A frame of the glide.</summary>
	private void StepGlide(double delta)
	{
		if (_glide is not { } glide)
		{
			return;
		}
		glide.Step((float)Gui.CInterfaceMotion.Step(delta));
		_camera.Position = new Vector2(glide.Place.X, glide.Place.Y);
		SetZoom(CMapCamera.ZoomAt(Mathf.Min(glide.Shown, HighestHeight()), GetViewportRect().Size.Y));
		ClampCamera();
		if (glide.Over)
		{
			_glide = null;
		}
	}

	/// <summary>A frame of the opening: the height between its two by a smoother step, as a ratio, so the fall slows evenly.</summary>
	private void StepOpening(double delta)
	{
		if (_opening is not { } opening)
		{
			return;
		}
		float done = opening.Done + (float)delta;
		float s = Mathf.Clamp(done / opening.Seconds, 0f, 1f);
		s = s * s * s * (s * (s * 6f - 15f) + 10f);
		float height = opening.From * Mathf.Pow(opening.To / opening.From, s);
		SetZoom(CMapCamera.ZoomAt(height, GetViewportRect().Size.Y));
		_opening = done >= opening.Seconds ? null : opening with { Done = done };
	}
}
