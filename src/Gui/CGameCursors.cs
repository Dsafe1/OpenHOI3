using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Cursors;

namespace OpenHOI3.Gui;

/// <summary>
/// The original's own mouse cursors, shown as it shows them: its thirteen files, or those the theme in force names in their
/// place, read as it is taken (<see cref="CCursorFiles"/>, <see cref="Take"/>),
/// one of them chosen by number by whatever screen is up, and an animated one stepped through at its own pace - Windows'
/// way, a sixtieth of a second a jiffy. Off by the player's own setting <c>game_cursors = no</c>, which leaves the
/// system's arrow. See <c>docs/mechanics/cursors.md</c>.
/// </summary>
public partial class CGameCursors : Node
{
	private readonly CDirectorySettings _directories;
	private CCursorImage?[] _images = System.Array.Empty<CCursorImage?>();
	private Texture2D?[][] _textures = System.Array.Empty<Texture2D?[]>();
	private string _themed = "";
	private ECursor _wanted = ECursor.Normal;
	private ECursor? _shown;
	private int _step;
	private double _inStep;
	private int _shownFrame = -1;
	private bool _enabled;

	public CGameCursors(CDirectorySettings directories, bool enabled)
	{
		Name = "GameCursors";
		_enabled = enabled;
		_directories = directories;
		Read();
		ProcessMode = ProcessModeEnum.Always;
	}

	/// <summary>
	/// The cursors of the theme in force from now on - its folder, <see cref="CCursorFiles.Original"/>, or empty for the mod's
	/// own (<c>docs/mechanics/cursors.md</c>, section 5): read as a theme is taken, the one shown changed with the next frame.
	/// </summary>
	public void Take(string themed)
	{
		if (themed == _themed)
		{
			return;
		}
		_themed = themed;
		Texture2D?[][] before = _textures;
		Read();
		_shown = null;
		if (_enabled && IsInsideTree())
		{
			_Process(0);                                    // shown before the old pictures are freed
		}
		Free(before);
	}

	private void Read()
	{
		_images = CCursorFiles.Load(_directories, themed: _themed);
		_textures = new Texture2D?[_images.Length][];
		for (int number = 0; number < _images.Length; number++)
		{
			if (_images[number] is not { } image)
			{
				_textures[number] = System.Array.Empty<Texture2D?>();
				continue;
			}
			var frames = new Texture2D?[image.Frames.Count];
			for (int index = 0; index < frames.Length; index++)
			{
				frames[index] = TextureOf(image.Frames[index]);
			}
			_textures[number] = frames;
		}
	}

	private static void Free(Texture2D?[][] textures)
	{
		foreach (Texture2D?[] frames in textures)
		{
			foreach (Texture2D? texture in frames)
			{
				texture?.Dispose();
			}
		}
	}

	/// <summary>Whether the game's cursors are shown; with them off the system's arrow is.</summary>
	public bool Enabled
	{
		get => _enabled;
		set
		{
			if (_enabled == value)
			{
				return;
			}
			_enabled = value;
			_shown = null;
			_shownFrame = -1;
			if (!value)
			{
				Input.SetCustomMouseCursor(null);
			}
		}
	}

	/// <summary>The cursor to show from now on; asking for the one shown changes nothing, so its animation runs on.</summary>
	public void Show(ECursor cursor)
	{
		_wanted = cursor;
	}

	/// <summary>Whether the theme has had its say: as the program starts its files are read for a second, and the system's arrow stands meanwhile rather than another theme's cursor.</summary>
	private bool _knowsTheme;

	public override void _Process(double delta)
	{
		if (!_knowsTheme)
		{
			if (Ui.CUiEarly.Reading)
			{
				return;
			}
			_knowsTheme = true;
			_ = Ui.CUiEarly.Context;                        // made now, if it is not: it hands over its theme's
		}
		if (!_enabled)
		{
			return;
		}
		if (_shown != _wanted)
		{
			_shown = _wanted;
			_step = 0;
			_inStep = 0;
			_shownFrame = -1;
		}
		int number = (int)_wanted;
		if (number < 0 || number >= _images.Length || _images[number] is not { } image)
		{
			if (_shownFrame != -2)
			{
				Input.SetCustomMouseCursor(null);
				_shownFrame = -2;
			}
			return;
		}
		if (image.IsAnimated && !CInterfaceMotion.Animations)
		{
			(_step, _inStep) = (0, 0);                      // its first picture, still
		}
		else if (image.IsAnimated)
		{
			_inStep += delta;
			while (_inStep >= CCursorImage.Seconds(image.Steps[_step]))
			{
				_inStep -= CCursorImage.Seconds(image.Steps[_step]);
				_step = (_step + 1) % image.Steps.Count;
			}
		}
		int frame = image.Steps[_step].Frame;
		if (frame != _shownFrame)
		{
			CCursorFrame picture = image.Frames[frame];
			Input.SetCustomMouseCursor(_textures[number][frame], Input.CursorShape.Arrow, new Vector2(picture.HotX, picture.HotY));
			_shownFrame = frame;
		}
	}

	/// <summary>The cursor handed back to the system and the pictures freed before the renderer goes, at the run's end.</summary>
	public override void _ExitTree()
	{
		Input.SetCustomMouseCursor(null);
		Free(_textures);
		_textures = System.Array.Empty<Texture2D?[]>();
		_enabled = false;
	}

	private static Texture2D? TextureOf(CCursorFrame frame)
	{
		Image? picture;
		if (frame.Png is { } png)
		{
			picture = new Image();
			if (picture.LoadPngFromBuffer(png) != Error.Ok)
			{
				return null;
			}
		}
		else
		{
			picture = Image.CreateFromData(frame.Width, frame.Height, false, Image.Format.Rgba8, frame.Rgba);
		}
		return ImageTexture.CreateFromImage(picture);
	}
}
