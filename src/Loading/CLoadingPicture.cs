using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Loading;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Gui;
using OpenHOI3.Ui;

namespace OpenHOI3.Loading;

/// <summary>
/// What the loading screen draws, as the original draws it (<c>docs/mechanics/loadingscreen.md</c>; the reading is
/// <c>reversing/findings/FINDINGS-loadingscreen.md</c>): black; one of <c>gfx/loadingscreens</c>' pictures on a square as
/// wide as the screen, centred; <c>gfx/load_textbg.dds</c> at its own 600 by 104, centred, its bottom 4 above the screen's;
/// and the line in <c>Loading_Font</c>, centred across the screen and in the 100 pixels from the strip's top.
/// </summary>
public partial class CLoadingPicture : Control
{
	public const string Folder = "gfx/loadingscreens";
	public const string TextBackground = "gfx/load_textbg.dds";
	public const string FontName = CLoadingFont.FontName;

	private CDirectorySettings _directories = null!;
	private CTextureManager _textures = null!;
	private string[] _files = Array.Empty<string>();
	private CLoadingPictures _pictures = new(0, false);
	private bool _firstOnly;
	private Texture2D? _textBackground;
	private CLoadingFont? _font;
	private string _line = "";

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <param name="firstOnly">Whether the first main menu has come up, after which only the first picture shows.</param>
	/// <param name="slideshow">A mod's slideshow, shown in the place of the original's pictures where its folder has any.</param>
	public void Setup(CDirectorySettings directories, bool firstOnly, Content.Frontend.CLoadingSlideshowLook? slideshow = null)
	{
		_directories = directories;
		_firstOnly = firstOnly;
		_slideshowLook = slideshow;
	}

	private Content.Frontend.CLoadingSlideshowLook? _slideshowLook;

	/// <summary>The mod's slideshow (<c>docs/mechanics/frontendlook.md</c>, section 2); null where none is shown.</summary>
	private CSlideshow? _slideshow;
	private string[] _slides = Array.Empty<string>();
	private readonly Dictionary<int, Texture2D?> _slideTextures = new();
	private readonly Dictionary<int, System.Threading.Tasks.Task<Image?>> _slideDecoding = new();

	/// <summary>
	/// Whether the slideshow may begin a fade: while the screen's work runs on a thread of its own, the frames coming at
	/// their pace. Work on the main thread stops them, and is let run while a picture holds (<see cref="CLoadingScreen"/>).
	/// </summary>
	public bool MayChange { get; set; }

	/// <summary>Whether the picture shown has held its time, the next waiting to be let in (<see cref="CLoadingScreen.Breathe"/>).</summary>
	public bool Due => _slideshow?.Due == true;

	/// <summary>Whether a fade is under way, which main-thread work waits out.</summary>
	public bool Fading => _slideshow?.Fading == true;

	/// <summary>The longest frame the slideshow moves on by: a longer one stops it, never jumps it.</summary>
	private const double LongestStep = 0.05;

	/// <summary>The picture the last slideshow ended on, which the next does not begin with.</summary>
	private static int _lastSlide = -1;

	/// <summary>The last loading screen's slideshow and the pictures it went through, for one that carries on from it.</summary>
	private static (string[] Slides, CSlideshow Show)? _lastShow;

	/// <summary>The extensions of a slideshow's pictures, case aside.</summary>
	private static readonly string[] SlideExtensions = { ".dds", ".tga", ".png", ".jpg", ".jpeg" };

	/// <summary>The black the whole screen fades to, from when and over how long; no fade where the time is nought.</summary>
	private ulong _blackFrom;
	private float _blackSeconds;

	/// <summary>The whole screen faded to black over so many seconds, from now: as the mod's title music's loading part fades.</summary>
	public void FadeToBlack(float seconds)
	{
		_finished = true;
		_front?.QueueRedraw();
		TellScene();
		_blackFrom = Time.GetTicksUsec();
		_blackSeconds = Math.Max(seconds, 0.001f);
		SetProcess(true);
	}

	/// <summary>
	/// The screen coming up out of black over so many seconds, as it does after the lobby has gone dark
	/// (<c>frontendlook.md</c>, section 3): its pictures under a black that thins away.
	/// </summary>
	public void FadeFromBlack(float seconds)
	{
		_lightFrom = Time.GetTicksUsec();
		_lightSeconds = Math.Max(seconds, 0.001f);
		SetProcess(true);
	}

	private ulong _lightFrom;
	private float _lightSeconds;

	/// <summary>How many lines this screen has shown, the one now shown among them: the mod's line's step number.</summary>
	private int _steps;

	/// <summary>The localisation key of the line about to be shown, which places it in its load's order.</summary>
	public string Key { get; set; } = "";

	/// <summary>The order of lines this screen's load shows, found by its first line; null where it is none known.</summary>
	private string[]? _order;

	/// <summary>How many lines of the order are passed - the one now shown not among them.</summary>
	private int _passed;

	/// <summary>Whether the load is over - the screen fading out - and the bar full.</summary>
	private bool _finished;

	/// <summary>The line just shown placed in its load's order: the order found by the first line, the lines before it passed.</summary>
	private void Locate(string key)
	{
		if (_steps == 1)
		{
			_order = Array.Find(CLoadingSteps.Orders, order => order.Length > 0 && order[0] == key);
		}
		if (_order is not null && Array.IndexOf(_order, key) is >= 0 and var index)
		{
			_passed = Math.Max(_passed, index);
		}
	}

	/// <summary>How many of <paramref name="count"/> segments are lit: the share of the load's lines passed, all at its end.</summary>
	private int Lit(int count)
	{
		if (_finished)
		{
			return count;
		}
		if (_order is { Length: > 0 } order)
		{
			return (int)Math.Round((double)_passed / order.Length * count);
		}
		return Math.Min(_steps, count);
	}

	/// <summary>The picture under the mod's line, where its look has one.</summary>
	private Texture2D? _plate;

	/// <summary>The progress line; each replaces the last.</summary>
	public string Line
	{
		get => _line;
		set
		{
			if (_line != value)
			{
				_line = value;
				if (value.Length > 0)
				{
					_steps++;
					Locate(Key);
				}
				QueueRedraw();
				_front?.QueueRedraw();
				TellScene();
			}
		}
	}

	/// <summary>A line that steps the pictures has been shown: the next picture, held at the last.</summary>
	public void Step()
	{
		_pictures.Step();
		QueueRedraw();
	}

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		_textures = new CTextureManager(_directories);
		// Every file ending dds, over the layers, one a name, sorted by byte with case as the original's lister gives them.
		_files = _directories.ListFiles(Folder, "*dds");
		_pictures = new CLoadingPictures(_files.Length, _firstOnly);
		_textBackground = _textures.LoadFromGamePath(TextBackground);
		_font = new CLoadingFont(_directories);
		if (_slideshowLook is { } look)
		{
			_slides = _directories.ListFiles(look.Folder, "*")
				.Where(file => SlideExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
				.ToArray();
			if (_slides.Length > 0)
			{
				// Its groups' names are reported once, by the program's first loading screen.
				_slideshow = look.CarryOn && _lastShow is { } last && last.Slides.SequenceEqual(_slides)
					? last.Show.CarriedOn()
					: new CSlideshow(_slides.Length, look.Hold, look.Fade, look.Shuffled, Random.Shared.Next, _lastSlide,
						look.Groups.Count == 0 ? null : look.GroupsOf(_slides, _lastShow is null ? CDiagnostics.Problem : null));
				_lastShow = (_slides, _slideshow);
				// The first picture at once, the screen being up from the first frame; the rest decoded ahead on threads.
				int first = _slideshow.Current.Shown;
				_slideTextures[first] = CTextureManager.DecodeFile(_slides[first]) is { } image ? ImageTexture.CreateFromImage(image) : null;
			}
		}
		if (_slideshow is not null)
		{
			_front = MakeFront();
			_awaited = true;
			CUiEarly.Begin(_directories);
			MakeWindow();
		}
		SetProcess(_slideshow is not null);
	}

	/// <summary>
	/// Ours, a mod's (<c>docs/mechanics/frontendlook.md</c>, section 2): its Godot scene laid over the pictures and under the
	/// black, drawing the line itself. Its root is told <c>openhoi_ready(screen)</c> once - the screen answering
	/// <see cref="ModFile"/>, <see cref="SlideShare"/> and <see cref="SlideIndex"/> - and <c>openhoi_line(number, text,
	/// share, finished)</c> as each line is shown: the step's number, its words, the share of the load's lines passed, and
	/// whether the load is over.
	/// </summary>
	private Control? _scene;

	private void MakeScene(string gameRelative)
	{
		string path = _directories.Resolve(gameRelative);
		try
		{
			if (ResourceLoader.Load<PackedScene>(path, "PackedScene", ResourceLoader.CacheMode.Reuse)?.Instantiate() is Control made)
			{
				_scene = made;
				_scene.MouseFilter = MouseFilterEnum.Ignore;
				_scene.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
				AddChild(_scene);
				if (_scene.HasMethod(SceneReady))
				{
					_scene.Call(SceneReady, this);
				}
				return;
			}
			CDiagnostics.Problem($"loading screen: the scene '{gameRelative}' is not a Control's scene");
		}
		catch (Exception e)
		{
			CDiagnostics.Problem($"loading screen: the scene '{gameRelative}' could not be loaded: {e.Message}");
		}
	}

	private static readonly StringName SceneReady = "openhoi_ready";
	private static readonly StringName SceneLine = "openhoi_line";

	/// <summary>The line as it stands told to the mod's scene.</summary>
	private void TellScene()
	{
		TellWindow();
		if (_scene is not null && _scene.HasMethod(SceneLine))
		{
			_scene.Call(SceneLine, _steps, _line, Share(), _finished);
		}
	}

	/// <summary>
	/// The mod's own window over the pictures, declared in the interface language (<c>uilanguage.md</c>, section 11.9), which
	/// stands before its scene and its line: made once the files are read, a moment after the first loading screen of the run
	/// is up and at once on every later one, and told what it shows as facts.
	/// </summary>
	private CGuiWindow? _window;

	/// <summary>Whether the files that may declare it are still being read: nothing else is drawn in its place meanwhile.</summary>
	private bool _awaited;

	private void MakeWindow()
	{
		if (!CUiEarly.Read)
		{
			return;
		}
		_awaited = false;
		if (CUiEarly.Context is not { } context || CGuiWindow.CreateOwn(context, CUiOwnWindows.Loading) is not { } window)
		{
			MakeOlder();
			return;
		}
		_window = window;
		TellWindow();
		AddChild(window);
		_front ??= MakeFront();
		MoveChild(_front, -1);
	}

	/// <summary>The scene or the line of a mod that declares no window.</summary>
	private void MakeOlder()
	{
		if (_slideshowLook?.Scene is { } scenePath && _slideshow is not null)
		{
			MakeScene(scenePath);
			TellScene();
		}
		if (_scene is null && _slideshowLook?.Line is { } own && _slideshow is not null)
		{
			_lineLook = own;
			_plate = own.Plate is { } plate ? _textures.LoadFromGamePath(plate) : null;
		}
		if (_scene is not null || _lineLook is not null)
		{
			_front ??= MakeFront();
			MoveChild(_front, -1);
			return;
		}
		// The pictures alone: the original's strip and line under them, drawn here with the black.
		_front?.QueueFree();
		_front = null;
	}

	private Control MakeFront()
	{
		var front = new Control { Name = "Front", MouseFilter = MouseFilterEnum.Ignore };
		front.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		front.Draw += DrawFront;
		AddChild(front);
		return front;
	}

	/// <summary>The share of the load's lines passed, all of them once it is over.</summary>
	private float Share() => _finished ? 1f : _order is { Length: > 0 } order ? (float)_passed / order.Length : 0f;

	/// <summary>The line as it stands told to the mod's window, which is laid out again only where something of it changed.</summary>
	private void TellWindow()
	{
		if (_window is null)
		{
			return;
		}
		var written = System.Globalization.CultureInfo.InvariantCulture;
		_window.Publish("number", _steps > 0 ? _steps.ToString("00", written) : "--");
		_window.Publish("line", _line.TrimEnd('.', ' '));
		_window.Publish("share", Share().ToString("0.0000", written));
		_window.Publish("percent", Mathf.RoundToInt(Share() * 100f).ToString(written));
		_window.Publish("finished", _finished ? "yes" : "no");
		_window.Publish("picture", _slideCount.ToString(written));
	}

	/// <summary>For the mod's scene: a file of the game by its path relative to a layer, the mod's own first, on disk.</summary>
	public string ModFile(string gameRelative) => _directories.Resolve(gameRelative);

	/// <summary>For the mod's scene: how far the picture now shown has come in, nought to one.</summary>
	public float SlideShare() => _slideshow?.Current.Share ?? 1f;

	/// <summary>For the mod's scene: how many pictures have been shown, so that it may mark each new one.</summary>
	public int SlideIndex() => _slideCount;

	private int _slideCount;
	private int _lastShown = -1;

	/// <summary>Where the mod's slideshow writes its line, where it says; the node that draws it over the pictures.</summary>
	private Content.Frontend.CLoadingLineLook? _lineLook;
	private Control? _front;

	/// <summary>The shadow's offsets about each letter: two rings, the inner drawn the darker.</summary>
	private static readonly (Vector2 At, float Share)[] ShadowTaps = MakeShadowTaps();

	private static (Vector2, float)[] MakeShadowTaps()
	{
		var taps = new List<(Vector2, float)>();
		for (int i = 0; i < 8; i++)
		{
			float angle = i * Mathf.Tau / 8f;
			taps.Add((new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 2f, 0.16f));
			taps.Add((new Vector2(Mathf.Cos(angle + 0.39f), Mathf.Sin(angle + 0.39f)) * 5f, 0.07f));
		}
		return taps.ToArray();
	}

	/// <summary>
	/// The mod's line where it says (<c>docs/mechanics/frontendlook.md</c>, section 2): from its side, its middle above the
	/// foot, a soft shadow drawn as the line again in black about it, and its rule beneath; then the black the screen fades to.
	/// </summary>
	private void DrawFront()
	{
		if (_front is null)
		{
			return;
		}
		if (_lineLook is not { } look)
		{
			DrawBlack(_front);
			return;
		}
		var ruleColour = new Color(look.RuleColour.X, look.RuleColour.Y, look.RuleColour.Z);
		bool right = look.Align == Content.Frontend.ELoadingLineAlign.Right;
		// Ours, a mod's: the plate flush to the corner on the line's side, under it all.
		if (_plate is { } plate)
		{
			Vector2 size = plate.GetSize();
			_front.DrawTexture(plate, new Vector2(right ? Size.X - size.X : 0f, Size.Y - size.Y));
		}
		// And the steps lit under the line, the one now under way the last.
		if (look.Segments is { } segments)
		{
			float x0 = right ? Size.X - segments.Left - segments.Count * (segments.Width + segments.Gap) + segments.Gap : segments.Left;
			float top = Mathf.Round(Size.Y - segments.Bottom);
			var off = new Color(segments.Off.X, segments.Off.Y, segments.Off.Z);
			int lit = Lit(segments.Count);
			for (int k = 0; k < segments.Count; k++)
			{
				float x = Mathf.Round(x0 + k * (segments.Width + segments.Gap));
				_front.DrawRect(new Rect2(x, top, segments.Width, segments.Height), k < lit ? ruleColour : off);
			}
		}
		string shown = look.Number && _steps > 0 && _line.Length > 0 ? $"{_steps:00} // {_line}" : _line;
		if (shown.Length > 0 && _font is not null)
		{
			float width = _font.Width(shown);
			float left = look.Align switch
			{
				Content.Frontend.ELoadingLineAlign.Centre => (Size.X - width) / 2f,
				Content.Frontend.ELoadingLineAlign.Right => Size.X - look.Margin - width,
				_ => look.Margin,
			};
			left = Mathf.Round(left);
			float middle = Mathf.Round(Size.Y - look.Bottom);
			if (look.Shadow > 0f)
			{
				foreach ((Vector2 at, float share) in ShadowTaps)
				{
					_font.DrawFrom(_front, left + at.X, middle + at.Y + 1f, shown, new Color(0f, 0f, 0f, share * look.Shadow));
				}
			}
			_font.DrawFrom(_front, left, middle, shown, Colors.White);
			if (look.Rule > 0f)
			{
				Color colour = ruleColour;
				float ruleLeft = look.Align == Content.Frontend.ELoadingLineAlign.Right ? left + width - look.Rule
					: look.Align == Content.Frontend.ELoadingLineAlign.Centre ? Mathf.Round((Size.X - look.Rule) / 2f) : left;
				float y = middle + 18f;
				_front.DrawRect(new Rect2(ruleLeft - 1f, y - 2f, look.Rule + 2f, 5f), colour with { A = 0.18f });
				_front.DrawRect(new Rect2(ruleLeft, y, look.Rule, 1.5f), colour);
			}
		}
		DrawBlack(_front);
	}


	/// <summary>The slideshow's picture, once decoded; the next ones started decoding ahead of it.</summary>
	private Texture2D? Slide(int index)
	{
		if (index < 0)
		{
			return null;
		}
		if (_slideTextures.TryGetValue(index, out Texture2D? texture))
		{
			return texture;
		}
		if (!_slideDecoding.TryGetValue(index, out System.Threading.Tasks.Task<Image?>? decoding))
		{
			string file = _slides[index];
			_slideDecoding[index] = System.Threading.Tasks.Task.Run(() => CTextureManager.DecodeFile(file));
			return null;
		}
		if (!decoding.IsCompleted)
		{
			return null;
		}
		_slideDecoding.Remove(index);
		texture = decoding.Result is { } image ? ImageTexture.CreateFromImage(image) : null;
		_slideTextures[index] = texture;
		return texture;
	}

	public override void _Process(double delta)
	{
		if (_awaited)
		{
			MakeWindow();
		}
		if (_slideshow is not null)
		{
			// The next picture may only come in once it is read: until then the one shown holds on. It is made a texture while
			// a picture holds, never in a fade, which the upload would stop for a frame.
			int next = _slideshow.Next;
			bool ready = next < 0 || _slideTextures.ContainsKey(next) || (!_slideshow.Fading && Slide(next) is not null);
			// A picture holds by the clock, a long frame of main-thread work counted whole, so that the next is due on time; only
			// a fade under way moves by short steps, stopped by a long frame rather than jumped.
			_slideshow.Advance(_slideshow.Fading ? Math.Min(delta, LongestStep) : delta, MayChange && ready);
			_lastSlide = _slideshow.Current.Shown;
			if (_slideshow.Current.Shown != _lastShown)
			{
				_lastShown = _slideshow.Current.Shown;
				_slideCount++;
				TellWindow();
			}
		}
		QueueRedraw();
		_front?.QueueRedraw();
	}

	/// <summary>The slideshow drawn: the picture coming in over the one under it, each covering the screen.</summary>
	private bool DrawSlideshow(float width, float height)
	{
		if (_slideshow is null)
		{
			return false;
		}
		(int shown, int under, float share) = _slideshow.Current;
		Texture2D? coming = Slide(shown);
		Texture2D? below = Slide(under);
		if (coming is null)
		{
			// Not decoded yet: the one before stands.
			share = 1f;
			coming = below;
			below = null;
		}
		if (below is not null && share < 1f)
		{
			DrawCovering(below, width, height, 1f);
		}
		if (coming is not null)
		{
			DrawCovering(coming, width, height, share);
		}
		return true;
	}

	private void DrawCovering(Texture2D picture, float width, float height, float alpha)
	{
		Vector2 own = picture.GetSize();
		(System.Numerics.Vector2 at, System.Numerics.Vector2 size) = CLoadingLayout.Cover(width, height, own.X, own.Y);
		DrawTextureRect(picture, new Rect2(at.X, at.Y, size.X, size.Y), tile: false, modulate: new Color(1f, 1f, 1f, alpha));
	}

	/// <summary>The black the screen is fading to, over all of it.</summary>
	private void DrawBlack(CanvasItem? on = null)
	{
		if (_lightSeconds > 0f)
		{
			float light = Math.Clamp((float)((Time.GetTicksUsec() - _lightFrom) / 1_000_000d / _lightSeconds), 0f, 1f);
			if (light < 1f)
			{
				// Eased, so the pictures come up slowly out of the dark and then quickly.
				(on ?? this).DrawRect(new Rect2(Vector2.Zero, Size), new Color(0f, 0f, 0f, 1f - light * light));
			}
		}
		if (_blackSeconds <= 0f)
		{
			return;
		}
		float share = Math.Clamp((float)((Time.GetTicksUsec() - _blackFrom) / 1_000_000d / _blackSeconds), 0f, 1f);
		(on ?? this).DrawRect(new Rect2(Vector2.Zero, Size), new Color(0f, 0f, 0f, share));
	}

	private readonly Dictionary<int, Texture2D?> _loaded = new();

	private Texture2D? Picture(int index)
	{
		if (index < 0)
		{
			return null;
		}
		if (!_loaded.TryGetValue(index, out Texture2D? texture))
		{
			texture = _textures.LoadFromFile(_files[index]);
			_loaded[index] = texture;
		}
		return texture;
	}

	public override void _Draw()
	{
		float width = Size.X;
		float height = Size.Y;
		DrawRect(new Rect2(Vector2.Zero, Size), Colors.Black);
		// Without the strip's picture the original draws no loading screen at all.
		if (_textBackground is null)
		{
			DrawBlack();
			return;
		}
		if (!DrawSlideshow(width, height) && Picture(_pictures.Shown) is { } picture)
		{
			(System.Numerics.Vector2 at, System.Numerics.Vector2 size) = CLoadingLayout.Picture(width, height);
			DrawTextureRect(picture, new Rect2(at.X, at.Y, size.X, size.Y), tile: false);
		}
		if (_front is not null)
		{
			// The mod's line takes the strip's place; it and the black are drawn by the node in front.
			return;
		}
		(System.Numerics.Vector2 stripAt, System.Numerics.Vector2 stripSize) = CLoadingLayout.Strip(width, height);
		DrawTextureRect(_textBackground, new Rect2(stripAt.X, stripAt.Y, stripSize.X, stripSize.Y), tile: false);
		if (_line.Length > 0)
		{
			(System.Numerics.Vector2 boxAt, System.Numerics.Vector2 boxSize) = CLoadingLayout.Text(width, height);
			_font?.DrawCentred(this, new Vector2(boxAt.X, boxAt.Y), new Vector2(boxSize.X, boxSize.Y), _line);
		}
		DrawBlack();
	}
}
