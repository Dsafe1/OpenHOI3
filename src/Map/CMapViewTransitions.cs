using Godot;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, under an enhanced mod's map look (the player's Legacy map off; <c>docs/mechanics/mapdraw.md</c>, section 9):
/// a change of map mode faded in from the last frame rather than cut, and a game opening with the camera coming down onto
/// the player's country.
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
		_modeFade.Texture = ImageTexture.CreateFromImage(shot);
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
	private (float Blur, float Dark, float Delay, float Seconds, float Done)? _focusing;

	/// <summary>
	/// The map drawn blurred by <paramref name="blur"/> and darkened by <paramref name="dark"/>, both easing to nought over
	/// <paramref name="seconds"/> after <paramref name="delay"/> - the game's opening coming up from black
	/// (<see cref="Focus"/>). Under the new look alone; a frame's step held to a thirtieth of a second, so that the long
	/// first frames of a game do not pass it by.
	/// </summary>
	public void PlayFocus(float blur, float dark, float delay, float seconds)
	{
		if (!NewLook)
		{
			return;
		}
		_focusing = (blur, dark, delay, Mathf.Max(seconds, 0.01f), 0f);
		Focus = (blur, dark);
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
		_focusing = done >= focusing.Delay + focusing.Seconds ? null : focusing with { Done = done };
	}

	/// <summary>The opening ended where it is: the player took the camera.</summary>
	private void StopOpening() => _opening = null;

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
