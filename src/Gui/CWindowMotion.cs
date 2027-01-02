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
	/// <summary>The shader parameters this file sets, each name made once: a name given as text is a new tracked
	/// StringName at every call, and set every frame they kept the collector busy (frontendlook.md, section 10).</summary>
	private static class ShaderNamesWindowMotion
	{
		public static readonly Godot.StringName N_alpha = "alpha";
		public static readonly Godot.StringName N_amount = "amount";
		public static readonly Godot.StringName N_lod = "lod";
		public static readonly Godot.StringName N_radius = "radius";
	}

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

	/// <summary>
	/// A motion's tween made to run by the clock on the wall, whatever its node may do: the interface is held - not
	/// processed - while the game's hours run beside the frame (<c>CSession.HoldInterface</c>), and a tween left bound to
	/// a node under it stops with it. At the top speed the hours run back to back, and an event's way in of 0.28 s took
	/// 2 to 5 s. A motion moves, tints and clips what is drawn and reads nothing of the game, so it may run on. As fast as the player has the interface move (<see cref="CInterfaceMotion.Speed"/>).
	/// </summary>
	public static Tween Unheld(Tween tween)
	{
		return tween.SetPauseMode(Tween.TweenPauseMode.Process).SetSpeedScale((float)CInterfaceMotion.Step(1));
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
		if (CInterfaceMotion.Animations && _look.Change is { } change && _window.IsVisibleInTree() && !_moving && Engine.GetProcessFrames() > _seenFrame + 1)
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
		if (_window.MotionHeld || !CInterfaceMotion.Animations)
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
			// The screen copied afresh just before it is read: Godot copies it once a frame, for the first thing that reads
			// it, and a copy taken before the window was drawn showed the map where the window was coming in, for a frame.
			_focus.AddChild(new BackBufferCopy { CopyMode = BackBufferCopy.CopyModeEnum.Viewport, ShowBehindParent = true });
			parent.AddChild(_focus);
			parent.MoveChild(_focus, _window.GetIndex() + 1);
		}
		StepIn(move, 0f);
		_tween = Unheld(_window.CreateTween());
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
		_staggerTween = Unheld(_window.CreateTween());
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
		// screen, moved beside another window - stays (the order of battle came back at its file's height).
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
			material.SetShaderParameter(ShaderNamesWindowMotion.N_radius, move.Blur * scale);
			material.SetShaderParameter(ShaderNamesWindowMotion.N_amount, 1f - e);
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
		// The cover is laid by hand, a byte a pixel, from each texture's alpha read once and kept: laid through the engine's
		// pictures - every icon's sheet read back, uncompressed, cut, stretched and blended - a country screen's took 55 to
		// 90 ms each time it was closed, and the screen stood still that long before it went.
		var cover = new byte[region.Size.X * region.Size.Y];
		Transform2D final = _window.GetViewport().GetFinalTransform();
		LayCover(_window, final, region, cover);
		picture.Convert(Image.Format.Rgba8);
		byte[] pixels = picture.GetData();
		for (int i = 0, at = 3; i < cover.Length; i++, at += 4)
		{
			int covered = cover[i];
			if (covered != 255)
			{
				pixels[at] = (byte)(pixels[at] * covered / 255);
			}
		}
		picture.SetData(region.Size.X, region.Size.Y, false, Image.Format.Rgba8, pixels);
	}

	/// <summary>
	/// The window's cover laid into <paramref name="cover"/>, a byte a pixel of <paramref name="region"/>, row by row:
	/// each picture's alpha over what is there, in the order the window draws them.
	/// </summary>
	private static void LayCover(Node node, Transform2D final, Rect2I region, byte[] cover)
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
				&& Alpha(texture) is var (alpha, from))
			{
				// The picture as drawn, stretched to its rectangle: its alpha laid over what is there.
				LayAlpha(alpha, from, at, region.Size, cover);
			}
			else if (control is CGuiButton && at.Size.X > 0 && at.Size.Y > 0)
			{
				// A key drawn by itself counts whole; a list counts by its rows, as declared lists run past their windows.
				Rect2I whole = at.Intersection(new Rect2I(Vector2I.Zero, region.Size));
				for (int y = whole.Position.Y; y < whole.End.Y; y++)
				{
					Array.Fill(cover, (byte)255, y * region.Size.X + whole.Position.X, whole.Size.X);
				}
			}
			if (!control.ClipContents)
			{
				LayCover(control, final, region, cover);
			}
		}
	}

	/// <summary>
	/// A texture's alpha, a byte a pixel, kept from one going window to the next. <see cref="Data"/> is null where the
	/// texture has none - it covers all it is drawn over.
	/// </summary>
	private sealed class CAlphaPlane
	{
		public int Width;
		public int Height;
		public byte[]? Data;
	}

	/// <summary>
	/// The planes read so far, by their texture's instance; null where a texture's picture could not be read. The
	/// interface's textures are made once and kept (<c>CTextureManager</c>), so a plane is read once in a game.
	/// </summary>
	private static readonly Dictionary<ulong, CAlphaPlane?> _planes = new();

	private static long _planeBytes;

	/// <summary>Past this the planes are dropped and read again as they are asked for: textures made anew and let go.</summary>
	private const long PlaneBytesKept = 96L * 1024 * 1024;

	private const int PlanesKept = 4096;

	/// <summary>
	/// A texture's alpha, and the part of it the texture shows: a frame of a sprite is an atlas over a sheet, which is
	/// read whole, once, for all its frames. Null where there is no picture to read.
	/// </summary>
	private static (CAlphaPlane Plane, Rect2I From)? Alpha(Texture2D texture)
	{
		Texture2D whole = texture is AtlasTexture { Atlas: { } atlas } ? atlas : texture;
		ulong id = whole.GetInstanceId();
		if (!_planes.TryGetValue(id, out CAlphaPlane? plane))
		{
			plane = ReadPlane(whole);
			if (_planeBytes > PlaneBytesKept || _planes.Count >= PlanesKept)
			{
				_planes.Clear();
				_planeBytes = 0;
			}
			_planes[id] = plane;
			_planeBytes += plane?.Data?.Length ?? 0;
		}
		if (plane is null)
		{
			return null;
		}
		var from = new Rect2I(0, 0, plane.Width, plane.Height);
		if (texture is AtlasTexture { Atlas: not null } frame)
		{
			from = new Rect2I((Vector2I)frame.Region.Position, (Vector2I)frame.Region.Size).Intersection(from);
		}
		if (from.Size.X < 1 || from.Size.Y < 1)
		{
			return null;
		}
		return (plane, from);
	}

	/// <summary>A texture's picture read back and uncompressed, and its alpha taken out of it.</summary>
	private static CAlphaPlane? ReadPlane(Texture2D texture)
	{
		using Image? image = texture.GetImage();
		if (image is null || image.IsEmpty())
		{
			return null;
		}
		if (image.IsCompressed() && image.Decompress() != Error.Ok)
		{
			return null;
		}
		var plane = new CAlphaPlane { Width = image.GetWidth(), Height = image.GetHeight() };
		if (image.DetectAlpha() == Image.AlphaMode.None)
		{
			return plane;
		}
		image.Convert(Image.Format.Rgba8);
		byte[] pixels = image.GetData();
		var data = new byte[plane.Width * plane.Height];
		for (int i = 0, at = 3; i < data.Length; i++, at += 4)
		{
			data[i] = pixels[at];
		}
		plane.Data = data;
		return plane;
	}

	/// <summary>
	/// The part <paramref name="from"/> of a texture's alpha stretched to <paramref name="at"/> - between its pixels, as
	/// it is drawn - and laid over the cover there: what is covered whole already is left, what is not is covered by as
	/// much of the rest as the alpha says.
	/// </summary>
	private static void LayAlpha(CAlphaPlane plane, Rect2I from, Rect2I at, Vector2I size, byte[] cover)
	{
		int left = Math.Max(at.Position.X, 0);
		int right = Math.Min(at.End.X, size.X);
		int top = Math.Max(at.Position.Y, 0);
		int bottom = Math.Min(at.End.Y, size.Y);
		if (left >= right || top >= bottom)
		{
			return;
		}
		if (plane.Data is not { } data)
		{
			for (int y = top; y < bottom; y++)
			{
				Array.Fill(cover, (byte)255, y * size.X + left, right - left);
			}
			return;
		}
		// For each column of the cover: the two columns of the texture it lies between, and how far towards the second,
		// in 256ths.
		int count = right - left;
		int[] first = System.Buffers.ArrayPool<int>.Shared.Rent(count * 3);
		try
		{
			float acrossStep = (float)from.Size.X / at.Size.X;
			for (int i = 0; i < count; i++)
			{
				float across = Math.Clamp((left + i - at.Position.X + 0.5f) * acrossStep - 0.5f, 0f, from.Size.X - 1);
				int whole = (int)across;
				first[i * 3] = from.Position.X + whole;
				first[i * 3 + 1] = from.Position.X + Math.Min(whole + 1, from.Size.X - 1);
				first[i * 3 + 2] = (int)((across - whole) * 256f);
			}
			float downStep = (float)from.Size.Y / at.Size.Y;
			for (int y = top; y < bottom; y++)
			{
				float down = Math.Clamp((y - at.Position.Y + 0.5f) * downStep - 0.5f, 0f, from.Size.Y - 1);
				int row = (int)down;
				int upper = (from.Position.Y + row) * plane.Width;
				int lower = (from.Position.Y + Math.Min(row + 1, from.Size.Y - 1)) * plane.Width;
				int towardsLower = (int)((down - row) * 256f);
				int offset = y * size.X + left;
				for (int i = 0; i < count; i++)
				{
					int covered = cover[offset + i];
					if (covered == 255)
					{
						continue;
					}
					int a = first[i * 3];
					int b = first[i * 3 + 1];
					int towardsB = first[i * 3 + 2];
					int above = data[upper + a] * 256 + (data[upper + b] - data[upper + a]) * towardsB;
					int below = data[lower + a] * 256 + (data[lower + b] - data[lower + a]) * towardsB;
					int alpha = (above * 256 + (below - above) * towardsLower + 32768) >> 16;
					if (alpha <= 0)
					{
						continue;
					}
					cover[offset + i] = alpha >= 255 ? (byte)255 : (byte)(covered + (255 - covered) * alpha / 255);
				}
			}
		}
		finally
		{
			System.Buffers.ArrayPool<int>.Shared.Return(first);
		}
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
		shot.Dispose();
		// Only the window's own pixels go: what lies under it where it is see-through - the map under a background's clear
		// edge or its glow - stays where it is rather than going with it.
		CutToWindow(picture, region);
		// The halvings the blur is read from, only where the way out blurs.
		bool blurred = move.Blur > 0f;
		if (blurred)
		{
			picture.GenerateMipmaps();
		}
		_ghostShader ??= GD.Load<Shader>("res://src/Gui/WindowGhost.gdshader");
		var material = new ShaderMaterial { Shader = _ghostShader };
		var cabinet = new Control
		{
			Name = _window.Name + "Going", ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore,
			Position = _window.Position + bounds.Position, Size = bounds.Size,
		};
		ImageTexture ghostTexture = ImageTexture.CreateFromImage(picture);
		picture.Dispose();
		var ghost = new TextureRect
		{
			Texture = ghostTexture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore,
			TextureFilter = blurred ? CanvasItem.TextureFilterEnum.LinearWithMipmaps : CanvasItem.TextureFilterEnum.Linear,
			Material = material,
			Size = bounds.Size, PivotOffset = bounds.Size / 2f,
		};
		cabinet.AddChild(ghost);
		parent.AddChild(cabinet);
		parent.MoveChild(cabinet, _window.GetIndex() + 1);
		float scale = toScreen.Scale.Y;
		Tween tween = Unheld(cabinet.CreateTween());
		tween.TweenMethod(Callable.From<float>(t =>
		{
			float e = t * t;
			ghost.Position = new Vector2(move.Slide.X, move.Slide.Y) * e;
			if (move.Zoom != 1f)
			{
				ghost.Scale = Vector2.One * Mathf.Lerp(1f, move.Zoom, 1f - (1f - t) * (1f - t));
			}
			material.SetShaderParameter(ShaderNamesWindowMotion.N_lod, move.Blur > 0f ? Mathf.Log(1f + move.Blur * scale * e) / Mathf.Log(2f) : 0f);
			material.SetShaderParameter(ShaderNamesWindowMotion.N_alpha, move.Fade ? 1f - t : 1f);
		}), 0f, 1f, move.Time);
		tween.TweenCallback(Callable.From(() =>
		{
			// The screen's picture given back with the ghost, not left to the collector.
			ghost.Texture = null;
			ghostTexture.Dispose();
			cabinet.QueueFree();
		}));
	}
}
