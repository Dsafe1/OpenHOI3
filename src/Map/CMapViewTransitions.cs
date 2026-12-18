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
		if (!FadesModes || !NewLook || !IsInsideTree())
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
		_modeFadeLeft -= Mathf.Min((float)delta, 1f / 30f);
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

	/// <summary>The opening, and a glide, ended where they are: the player took the camera.</summary>
	private void StopOpening()
	{
		_opening = null;
		_glide = null;
	}

	// ----------------------------------------------------------------------------------------------------- the glide

	/// <summary>
	/// Whether the camera glides where it is sent - a province chosen in the lobby, the outliner, a battle, a message's
	/// Go To - set once the view is on screen; never while a game is made behind the loading screen, and never with the
	/// player's Legacy map on, where it is put there at once as the original puts it.
	/// </summary>
	public bool Glides { get; set; }

	/// <summary>A glide's two ends - the camera's place and height - its length and how far through it is; null when none.</summary>
	private (Vector2 From, Vector2 To, float HeightFrom, float HeightTo, float Lift, float Seconds, float Done)? _glide;

	/// <summary>
	/// The camera taken to <paramref name="to"/> at <paramref name="height"/> over a moment: a third of a second near, up to
	/// two thirds across the world, eased in and out; a journey of more than a screen lifts the camera a little on the way,
	/// so the map is seen travelling rather than smeared. False where it is not to glide, for the caller to put it there.
	/// </summary>
	private bool GlideTo(Vector2 to, float height)
	{
		if (!Glides || !NewLook || !IsVisibleInTree() || CameraSettings?.Invoke().Legacy == true)
		{
			return false;
		}
		Vector2 screen = GetViewportRect().Size;
		Vector2 from = _camera.Position;
		// The short way round the map, as the camera's ease goes.
		to.X = from.X + Mathf.Wrap(to.X - from.X, -_map.Width / 2f, _map.Width / 2f);
		// How far, in screens at the present zoom.
		float screens = (to - from).Length() * _camera.Zoom.X / Mathf.Max(screen.Y, 1f);
		if (screens < 0.02f && Mathf.Abs(height - CameraHeight) < 0.5f)
		{
			return false;
		}
		float seconds = Mathf.Clamp(0.3f + 0.12f * Mathf.Log(1f + screens) / Mathf.Log(2f), 0.3f, 0.65f);
		float lift = screens > 1.2f ? Mathf.Min(0.45f, 0.12f * (screens - 1.2f)) : 0f;
		_opening = null;
		_glide = (from, to, CameraHeight, height, lift, seconds, 0f);
		return true;
	}

	/// <summary>A frame of the glide: the place by a smoother step, the height as a ratio between its ends, lifted in the middle.</summary>
	private void StepGlide(double delta)
	{
		if (_glide is not { } glide)
		{
			return;
		}
		// A frame's step held to a thirtieth: a long frame - a province's view filled - would otherwise skip the start.
		float done = glide.Done + Mathf.Min((float)delta, 1f / 30f);
		float t = Mathf.Clamp(done / glide.Seconds, 0f, 1f);
		float s = t * t * t * (t * (t * 6f - 15f) + 10f);
		float height = glide.HeightFrom * Mathf.Pow(glide.HeightTo / glide.HeightFrom, s) * (1f + glide.Lift * Mathf.Sin(Mathf.Pi * t));
		_camera.Position = glide.From.Lerp(glide.To, s);
		SetZoom(CMapCamera.ZoomAt(Mathf.Min(height, HighestHeight()), GetViewportRect().Size.Y));
		ClampCamera();
		_glide = done >= glide.Seconds ? null : glide with { Done = done };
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
