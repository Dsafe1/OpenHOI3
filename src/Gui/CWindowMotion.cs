using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Gui;

/// <summary>
/// A window's motion as a mod declares it in <c>interface/openhoi/windows.txt</c> (<c>docs/mechanics/frontendlook.md</c>,
/// section 8). Drawn alone: the window is shown and hidden at once for every screen that asks, and nothing waits on it.
/// <list type="bullet">
/// <item>In: the window slides from <c>slide</c> away to its place, kept within that place as a drawer within its cabinet,
/// fades up, and its place is pulled from a blur into focus.</item>
/// <item>Out: the frame on screen is kept where the window was - the window already gone - and that picture slides,
/// blurs and fades away within the same place.</item>
/// </list>
/// Only where the window itself is shown or hidden and its parent stays on screen; a window hidden in the frame it was
/// shown is not seen to go.
/// </summary>
public sealed class CWindowMotion
{
	private static Shader? _focusShader;
	private static Shader? _ghostShader;

	private readonly CGuiWindow _window;
	private readonly CWindowMotionLook _look;
	private bool _shown;
	private ulong _shownFrame;

	private Tween? _tween;
	private Vector2 _slid;

	/// <summary>Where the motion last left the window's corner; NaN before it has moved it.</summary>
	private Vector2 _setAt = new(float.NaN, float.NaN);

	/// <summary>
	/// The window put somewhere anew while it came in - beside another window, by its screen: that is its place now, and
	/// the slide is over on that axis, as it no longer stands in the window's corner.
	/// </summary>
	private void Followed()
	{
		if (!float.IsNaN(_setAt.X) && _window.OffsetLeft != _setAt.X)
		{
			_slid.X = 0f;
		}
		if (!float.IsNaN(_setAt.Y) && _window.OffsetTop != _setAt.Y)
		{
			_slid.Y = 0f;
		}
	}
	private Color _modulate = Colors.White;
	private Vector2 _scale = Vector2.One;
	private Vector2 _pivot;
	private float _zoom = 1f;
	private ColorRect? _focus;
	private bool _moving;

	/// <summary>What the window draws, in its own coordinates: its size, and every child shown that reaches past it.</summary>
	private Rect2 _bounds;

	private CWindowMotion(CGuiWindow window, CWindowMotionLook look)
	{
		_window = window;
		_look = look;
		_shown = window.Visible;
		_shownFrame = Engine.GetProcessFrames();
		window.VisibilityChanged += Changed;
		// The blur is the window's sibling: a window freed mid-way in takes its tween with it, so the blur goes with it here.
		window.TreeExiting += () =>
		{
			if (_focus is not null && GodotObject.IsInstanceValid(_focus))
			{
				_focus.QueueFree();
			}
			_focus = null;
		};
		// The window's clip, drawn by the window itself and kept where its place is however far it has slid.
		window.Draw += () =>
		{
			if (_moving && _window.ClipChildren != CanvasItem.ClipChildrenMode.Disabled)
			{
				var clip = new Rect2(_bounds.Position - _slid, _bounds.Size);
				if (_zoom != 1f)
				{
					// Drawn in the window's own units, which are zoomed: the place itself, unzoomed, on screen.
					Vector2 pivot = _window.PivotOffset;
					clip = new Rect2(pivot + (clip.Position - pivot) / _zoom, clip.Size / _zoom);
				}
				_window.DrawRect(clip, Colors.White);
			}
		};
	}

	/// <summary>The window given the motion its look declares.</summary>
	public static CWindowMotion Attach(CGuiWindow window, CWindowMotionLook look)
	{
		return new CWindowMotion(window, look);
	}

	/// <summary>
	/// What the window shows is about to change, in this frame, while it stays up: the frame on screen is kept where the
	/// window is and goes as the look's <c>change</c> says, over what the window shows next - a cross-fade where it fades.
	/// Nothing where the look has no <c>change</c>, or the window is not on screen.
	/// </summary>
	public void Change()
	{
		// Only over what was on screen in the window the frame before: not as it, or the screen holding it, comes up.
		if (_look.Change is { } change && _window.IsVisibleInTree() && !_moving && Engine.GetProcessFrames() > _seenFrame + 1)
		{
			GoOut(change);
		}
	}

	/// <summary>The frame the window last came on screen or went off it, its own showing or its parent's.</summary>
	private ulong _seenFrame;

	private void Changed()
	{
		_seenFrame = Engine.GetProcessFrames();
		if (_window.Visible == _shown)
		{
			// A parent shown or hidden: the window goes with it, as it always has.
			return;
		}
		_shown = _window.Visible;
		if (_window.MotionHeld)
		{
			Stop();
			return;
		}
		bool parentShown = _window.GetParent() is CanvasItem parent && parent.IsVisibleInTree();
		if (_shown)
		{
			_shownFrame = Engine.GetProcessFrames();
			Stop();
			if (parentShown && _look.In is { } moveIn)
			{
				ComeIn(moveIn);
			}
			return;
		}
		Stop();
		if (parentShown && _look.Out is { } moveOut && Engine.GetProcessFrames() > _shownFrame + 1)
		{
			GoOut(moveOut);
		}
	}

	// ------------------------------------------------------------------------------------------------ in
	private void ComeIn(CWindowMoveLook move)
	{
		if (!_window.IsInsideTree() || _window.GetParent() is not Control parent)
		{
			return;
		}
		_modulate = _window.Modulate;
		_scale = _window.Scale;
		_pivot = _window.PivotOffset;
		_bounds = Bounds();
		_moving = true;
		if (move.Zoom != 1f)
		{
			_window.PivotOffset = _bounds.Position + _bounds.Size / 2f;
		}
		if (move.Slide != System.Numerics.Vector2.Zero || move.Zoom > 1f)
		{
			_window.ClipChildren = CanvasItem.ClipChildrenMode.Only;
		}
		if (move.Blur > 0f)
		{
			_focusShader ??= GD.Load<Shader>("res://src/Gui/WindowFocus.gdshader");
			var material = new ShaderMaterial { Shader = _focusShader };
			_focus = new ColorRect
			{
				Name = _window.Name + "Focus", Color = Colors.White, Material = material,
				MouseFilter = Control.MouseFilterEnum.Ignore,
			};
			parent.AddChild(_focus);
			parent.MoveChild(_focus, _window.GetIndex() + 1);
		}
		StepIn(move, 0f);
		_tween = _window.CreateTween();
		if (move.Delay > 0f)
		{
			// Unseen while it waits, then in as declared.
			_window.Modulate = new Color(_modulate, 0f);
			_tween.TweenInterval(move.Delay);
			_tween.TweenCallback(Callable.From(() => StepIn(move, 0f)));
		}
		_tween.TweenMethod(Callable.From<float>(t => StepIn(move, t)), 0f, 1f, move.Time);
		_tween.TweenCallback(Callable.From(StopMove));
		if (move.Stagger is { } stagger)
		{
			StaggerIn(stagger, move.Delay);
		}
	}

	// ------------------------------------------------------------------------------------------------ stagger
	/// <summary>The window's shown parts, each where it rests and how it was tinted, while they come in one by one.</summary>
	private readonly List<(Control Part, Vector2 Home, Color Modulate)> _staggered = new();

	private Tween? _staggerTween;

	/// <summary>
	/// Each of the window's own shown parts, in the file's order, from the stagger's slide to its place, faded up, a step
	/// later than the one before; the window's own motion goes on around them (frontendlook.md, section 8).
	/// </summary>
	private void StaggerIn(CWindowStaggerLook stagger, float delay)
	{
		StopStagger();
		var slide = new Vector2(stagger.Slide.X, stagger.Slide.Y);
		foreach (Node child in _window.GetChildren())
		{
			if (child is Control { Visible: true } part && part != _focus)
			{
				_staggered.Add((part, part.Position, part.Modulate));
			}
		}
		if (_staggered.Count == 0)
		{
			return;
		}
		foreach ((Control part, Vector2 rest, Color modulate) in _staggered)
		{
			part.Modulate = new Color(modulate, 0f);
			part.Position = rest + slide;
		}
		float total = delay + stagger.Step * (_staggered.Count - 1) + stagger.Time;
		_staggerTween = _window.CreateTween();
		_staggerTween.TweenMethod(Callable.From<float>(now =>
		{
			for (int i = 0; i < _staggered.Count; i++)
			{
				(Control part, Vector2 rest, Color modulate) = _staggered[i];
				if (!GodotObject.IsInstanceValid(part))
				{
					continue;
				}
				float t = Mathf.Clamp((now - delay - stagger.Step * i) / stagger.Time, 0f, 1f);
				float e = 1f - MathF.Pow(1f - t, 3f);
				part.Position = rest + slide * (1f - e);
				part.Modulate = new Color(modulate, modulate.A * Mathf.Clamp(t * 1.6f, 0f, 1f));
			}
		}), 0f, total, total);
		_staggerTween.TweenCallback(Callable.From(StopStagger));
	}

	/// <summary>The parts put back where they rest, whole, the stagger cut short or done.</summary>
	private void StopStagger()
	{
		if (_staggerTween is not null)
		{
			_staggerTween.Kill();
			_staggerTween = null;
		}
		foreach ((Control part, Vector2 rest, Color modulate) in _staggered)
		{
			if (GodotObject.IsInstanceValid(part))
			{
				part.Position = rest;
				part.Modulate = modulate;
			}
		}
		_staggered.Clear();
	}

	private void StepIn(CWindowMoveLook move, float t)
	{
		float e = 1f - MathF.Pow(1f - t, 3f);
		var slide = new Vector2(move.Slide.X, move.Slide.Y) * (1f - e);
		// Only the slide's step since the last frame: what the window's screen does to it meanwhile - made as high as the
		// screen, moved beside another window - stays (the order of battle came back at its file's height, 2026-12-18).
		Followed();
		Vector2 step = slide - _slid;
		_slid = slide;
		_window.OffsetLeft += step.X;
		_window.OffsetTop += step.Y;
		_window.OffsetRight += step.X;
		_window.OffsetBottom += step.Y;
		_setAt = new Vector2(_window.OffsetLeft, _window.OffsetTop);
		if (move.Zoom != 1f)
		{
			_zoom = Mathf.Lerp(move.Zoom, 1f, e);
			_window.Scale = _scale * _zoom;
		}
		if (move.Fade)
		{
			_window.Modulate = new Color(_modulate, _modulate.A * Mathf.Clamp(t * 1.6f, 0f, 1f));
		}
		else
		{
			// Seen again after a wait, whole.
			_window.Modulate = _modulate;
		}
		if (_focus?.Material is ShaderMaterial material)
		{
			// Over the part of its place the window has come into, so that nothing beside it is blurred.
			Vector2 at = _window.Position + _bounds.Position;
			Rect2 shown = new Rect2(at - slide, _bounds.Size).Intersection(new Rect2(at, _bounds.Size));
			_focus.Position = shown.Position;
			_focus.Size = shown.Size;
			// The blur in the canvas's units, as the screen is drawn.
			float scale = _window.GetGlobalTransformWithCanvas().Scale.Y;
			material.SetShaderParameter("radius", move.Blur * scale);
			material.SetShaderParameter("amount", 1f - e);
		}
		_window.QueueRedraw();
	}

	/// <summary>A motion in cut short and the window and its parts put back where their places are.</summary>
	private void Stop()
	{
		StopStagger();
		StopMove();
	}

	/// <summary>The window's own motion in done or cut short, the window put back where its place is.</summary>
	private void StopMove()
	{
		if (_tween is not null)
		{
			_tween.Kill();
			_tween = null;
		}
		if (_moving)
		{
			// The slide taken back; whatever else was done to the window while it came in stays.
			Followed();
			_window.OffsetLeft -= _slid.X;
			_window.OffsetTop -= _slid.Y;
			_window.OffsetRight -= _slid.X;
			_window.OffsetBottom -= _slid.Y;
			_window.Modulate = _modulate;
			_window.ClipChildren = CanvasItem.ClipChildrenMode.Disabled;
			if (_zoom != 1f)
			{
				_window.Scale = _scale;
				_window.PivotOffset = _pivot;
				_zoom = 1f;
			}
			_slid = Vector2.Zero;
			_setAt = new Vector2(float.NaN, float.NaN);
			_moving = false;
			_window.QueueRedraw();
		}
		if (_focus is not null)
		{
			_focus.QueueFree();
			_focus = null;
		}
	}

	/// <summary>
	/// What the window draws, in its own coordinates: every child shown - a list taller than the window the file
	/// declares, a foot placed under it, a background hung above its place - and a window inside it by what it holds.
	/// The window itself draws nothing, so the size its file declares counts only where it holds nothing shown:
	/// BlackICE's province view is declared 400 by 300 with its picture reaching 141 above and 349 wide, and its battle
	/// window 600 wide with all of it in 378 - the declared size would take the map beside them into the motion.
	/// </summary>
	private Rect2 Bounds()
	{
		Rect2? bounds = null;
		Transform2D toWindow = _window.GetGlobalTransform().AffineInverse();
		Grow(_window, toWindow, ref bounds);
		return bounds ?? new Rect2(Vector2.Zero, _window.Size);
	}

	private static void Grow(Node node, Transform2D toWindow, ref Rect2? bounds)
	{
		foreach (Node child in node.GetChildren())
		{
			// A text box's rectangle is the room its file gives the text, not what it draws, and lies on a picture of the
			// window's: BlackICE's province view's covert operations' figure is 190 wide from 315, far past the view.
			if (child is not Control control || !control.Visible || control is CGuiTextBox)
			{
				continue;
			}
			// A window inside the window draws nothing of its own - its picture, where it has one, is a child of it - so it
			// counts by what it holds, not by the size its file declares: BlackICE's technology sliders' window is 1024
			// wide, reaching over the map, with all it holds on the page.
			// A list box and a box of overlapping elements are holders too - a background they have is a child: the
			// province view's list of neighbours is declared 200 wide from 252, past the view's 349.
			bool holder = control is CGuiWindow or CGuiListBox or CGuiOverlappingBox && !control.ClipContents;
			if (!holder && control.Size.X > 0f && control.Size.Y > 0f)
			{
				Rect2 drawn = toWindow * control.GetGlobalRect();
				bounds = bounds is { } so_far ? so_far.Merge(drawn) : drawn;
			}
			// What a child clips to itself - a list's rows scrolled out of it - is not drawn past it.
			if (!control.ClipContents)
			{
				Grow(control, toWindow, ref bounds);
			}
		}
	}

	// ------------------------------------------------------------------------------------------------ out
	/// <summary>
	/// The picture of the screen made the window's alone: its alpha that of the window's pictures shown, laid together, and
	/// whole over its keys and lists' own rectangles. <paramref name="region"/> is where the picture lies on the screen.
	/// </summary>
	private void CutToWindow(Image picture, Rect2I region)
	{
		var mask = Image.CreateEmpty(region.Size.X, region.Size.Y, false, Image.Format.Rgba8);
		Transform2D final = _window.GetViewport().GetFinalTransform();
		LayMask(_window, final, region, mask);
		picture.Convert(Image.Format.Rgba8);
		byte[] pixels = picture.GetData();
		byte[] cover = mask.GetData();
		for (int i = 3; i < pixels.Length; i += 4)
		{
			pixels[i] = (byte)(pixels[i] * cover[i] / 255);
		}
		picture.SetData(region.Size.X, region.Size.Y, false, Image.Format.Rgba8, pixels);
	}

	private static void LayMask(Node node, Transform2D final, Rect2I region, Image mask)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is not Control control || !control.Visible || control is CGuiTextBox)
			{
				continue;
			}
			Rect2 onScreen = final * control.GetGlobalTransformWithCanvas() * new Rect2(Vector2.Zero, control.Size);
			var at = new Rect2I((Vector2I)onScreen.Position.Round() - region.Position, (Vector2I)onScreen.Size.Round());
			if (control is TextureRect { Texture: { } texture } && at.Size.X > 0 && at.Size.Y > 0
				&& Picture(texture) is { } image)
			{
				// The picture as drawn, stretched to its rectangle: its alpha laid over what is there.
				image.Resize(at.Size.X, at.Size.Y, Image.Interpolation.Bilinear);
				mask.BlendRect(image, new Rect2I(Vector2I.Zero, at.Size), at.Position);
			}
			else if (control is CGuiButton && at.Size.X > 0 && at.Size.Y > 0)
			{
				// A key drawn by itself counts whole; a list counts by its rows, as declared lists run past their windows.
				Rect2I whole = at.Intersection(new Rect2I(Vector2I.Zero, region.Size));
				if (whole.Size.X > 0 && whole.Size.Y > 0)
				{
					mask.FillRect(whole, Colors.White);
				}
			}
			if (!control.ClipContents)
			{
				LayMask(control, final, region, mask);
			}
		}
	}

	/// <summary>
	/// A texture's picture, uncompressed: a frame of a sprite is an atlas over a texture that may be compressed, which
	/// Godot cannot cut a region from as it is.
	/// </summary>
	private static Image? Picture(Texture2D texture)
	{
		Image? image = texture is AtlasTexture { Atlas: { } atlas } part ? atlas.GetImage() : texture.GetImage();
		if (image is null || image.IsEmpty())
		{
			return null;
		}
		if (image.IsCompressed() && image.Decompress() != Error.Ok)
		{
			return null;
		}
		image.Convert(Image.Format.Rgba8);
		if (texture is AtlasTexture { Atlas: not null } frame)
		{
			var region = new Rect2I((Vector2I)frame.Region.Position, (Vector2I)frame.Region.Size)
				.Intersection(new Rect2I(Vector2I.Zero, image.GetSize()));
			if (region.Size.X < 1 || region.Size.Y < 1)
			{
				return null;
			}
			image = image.GetRegion(region);
		}
		return image;
	}

	private void GoOut(CWindowMoveLook move)
	{
		if (!_window.IsInsideTree() || _window.GetParent() is not Control parent)
		{
			return;
		}
		Image? shot = _window.GetViewport().GetTexture().GetImage();
		if (shot is null || shot.IsEmpty())
		{
			return;
		}
		// From the window's units to the picture's pixels: the canvas's own transform and then the stretch from the canvas to
		// the window it is drawn in - a 1080-high canvas on a window of another height - which the picture is read at.
		Transform2D toScreen = _window.GetViewport().GetFinalTransform() * _window.GetGlobalTransformWithCanvas();
		Rect2 bounds = Bounds();
		Rect2 onScreen = toScreen * bounds;
		var region = new Rect2I((Vector2I)onScreen.Position.Round(), (Vector2I)onScreen.Size.Round())
			.Intersection(new Rect2I(Vector2I.Zero, shot.GetSize()));
		if (region.Size.X < 2 || region.Size.Y < 2)
		{
			return;
		}
		// What lies off the screen is not in the picture: the picture stands for the part of the window on screen alone,
		// put back in the window's own units, or a window reaching past the screen's edge is drawn stretched and shifted.
		bounds = toScreen.AffineInverse() * new Rect2(region.Position, region.Size);
		Image picture = shot.GetRegion(region);
		// Only the window's own pixels go: what lies under it where it is see-through - the map under a background's clear
		// edge or its glow - stays where it is rather than going with it.
		CutToWindow(picture, region);
		picture.GenerateMipmaps();
		_ghostShader ??= GD.Load<Shader>("res://src/Gui/WindowGhost.gdshader");
		var material = new ShaderMaterial { Shader = _ghostShader };
		var cabinet = new Control
		{
			Name = _window.Name + "Going", ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore,
			Position = _window.Position + bounds.Position, Size = bounds.Size,
		};
		var ghost = new TextureRect
		{
			Texture = ImageTexture.CreateFromImage(picture), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore,
			TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps, Material = material,
			Size = bounds.Size, PivotOffset = bounds.Size / 2f,
		};
		cabinet.AddChild(ghost);
		parent.AddChild(cabinet);
		parent.MoveChild(cabinet, _window.GetIndex() + 1);
		float scale = toScreen.Scale.Y;
		Tween tween = cabinet.CreateTween();
		tween.TweenMethod(Callable.From<float>(t =>
		{
			float e = t * t;
			ghost.Position = new Vector2(move.Slide.X, move.Slide.Y) * e;
			if (move.Zoom != 1f)
			{
				ghost.Scale = Vector2.One * Mathf.Lerp(1f, move.Zoom, 1f - (1f - t) * (1f - t));
			}
			material.SetShaderParameter("lod", move.Blur > 0f ? Mathf.Log(1f + move.Blur * scale * e) / Mathf.Log(2f) : 0f);
			material.SetShaderParameter("alpha", move.Fade ? 1f - t : 1f);
		}), 0f, 1f, move.Time);
		tween.TweenCallback(Callable.From(cabinet.QueueFree));
	}
}
