using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Content.Settings;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Frontend;
using OpenHOI3.Interface.Sound;

namespace OpenHOI3.FrontEnd;

/// <summary>
/// A mod's main menu scene (<c>docs/mechanics/frontendlook.md</c>, sections 4 and 5), drawn in the place of the backdrop,
/// over the map and under every panel: its layers back to front, the lightning that lights them and its thunder, and over
/// them the vignette, the grain and the black the entrance brings it out of. It covers the screen whatever its parent's
/// size and scale. Nothing of it reads the game.
/// </summary>
public partial class CMenuScene : Control
{
	/// <summary>The shader parameters this file sets, each name made once: a name given as text is a new tracked
	/// StringName at every call, and set every frame they kept the collector busy (frontendlook.md, section 10).</summary>
	private static class ShaderNamesMenuScene
	{
		public static readonly Godot.StringName N_grain = "grain";
		public static readonly Godot.StringName N_seconds = "seconds";
		public static readonly Godot.StringName N_shown = "shown";
		public static readonly Godot.StringName N_size = "size";
		public static readonly Godot.StringName N_vignette = "vignette";
	}

	private const string OverlayShaderPath = "res://src/FrontEnd/MenuSceneOverlay.gdshader";

	private Func<string, string> _picture = name => name;
	private string _pictures = "";
	private CMenuSceneLook _look = null!;
	private CEntranceLook? _entrance;
	private CDirectorySettings _directories = null!;
	private Func<CUserSettings> _settings = () => CUserSettings.Default;
	private readonly List<CMenuSceneLayer> _layers = new();
	private Control _stage = null!;
	private ShaderMaterial? _overlay;
	private CLightning? _lightning;
	private readonly List<AudioStreamPlayer?> _thunders = new();
	private CEntrance? _entering;
	private ulong _startedAt;
	private bool _started;
	private double _leftAt = -1d;
	private float _leaving;

	/// <summary>The scene shown now, for <see cref="Cover"/>; null where none is.</summary>
	private static CMenuScene? _shown;

	/// <summary>
	/// The lightning's flash on the scene shown now, nought to its brightest and nought where none is shown: what a button
	/// look's <c>lightning</c> catches (<c>docs/mechanics/frontendlook.md</c>, section 6). The screen's, never the game's.
	/// </summary>
	public static float CurrentFlash { get; private set; }

	/// <summary>Told where its first picture lies on the canvas at rest, the slow push left out, as often as the screen changes.</summary>
	public Action<Rect2>? Lies { get; set; }

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <param name="picture">The picture drawn where the look names one: what the theme of the declared interface has in its place.</param>
	public void Setup(CMenuSceneLook look, CEntranceLook? entrance, CDirectorySettings directories, Func<CUserSettings> settings,
		Func<string, string>? picture = null)
	{
		_picture = picture ?? (name => name);
		_look = look;
		_entrance = entrance;
		_directories = directories;
		_settings = settings;
	}

	public override void _ExitTree()
	{
		CurrentFlash = 0f;
		if (_shown == this)
		{
			_shown = null;
			Ui.Materials.CUiShadeCompiler.SetLitFor(null);
		}
	}

	public override void _EnterTree()
	{
		_shown = this;
	}

	/// <summary>
	/// Where a picture of so many pixels lies on the screen as the scene draws its layers now - covering it, pushed and lifted
	/// with them - in the viewport's coordinates with its canvas; null where no scene is shown. What a mod's scene asks to lay
	/// what it draws over the layers (<c>frontendlook.md</c>, section 10).
	/// </summary>
	public static Rect2? Cover(Vector2 picture)
	{
		if (_shown is not { } scene || !IsInstanceValid(scene) || !scene.IsVisibleInTree() || scene._layers.Count == 0)
		{
			return null;
		}
		CMenuSceneLayer layer = scene._layers[0];
		(System.Numerics.Vector2 at, System.Numerics.Vector2 size) = Interface.Loading.CLoadingLayout.Cover(layer.Size.X, layer.Size.Y,
			Math.Max(picture.X, 1f), Math.Max(picture.Y, 1f));
		Transform2D toScreen = layer.GetGlobalTransformWithCanvas();
		Vector2 from = toScreen * new Vector2(at.X, at.Y);
		Vector2 to = toScreen * new Vector2(at.X + size.X, at.Y + size.Y);
		return new Rect2(from, to - from);
	}

	/// <summary>
	/// The scene going, as Continue was pressed: the greatest strike, and the scene into black over so many seconds, so that
	/// the loading screen comes up out of the dark (<c>frontendlook.md</c>, section 3).
	/// </summary>
	public void Leave(float seconds)
	{
		_leftAt = Seconds;
		_leaving = Math.Max(seconds, 0.01f);
		_lightning?.Strike(_leftAt, full: true);
	}

	public override void _Ready()
	{
		Name = "openhoi_menu_scene";
		MouseFilter = MouseFilterEnum.Ignore;
		// The layers stand on a stage of their own, which the slow push draws larger about its middle; what lies over them does not move.
		_stage = new Control { Name = "Stage", MouseFilter = MouseFilterEnum.Ignore };
		_stage.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(_stage);
		MakeLayers();
		_overlay = new ShaderMaterial { Shader = GD.Load<Shader>(OverlayShaderPath) };
		_overlay.SetShaderParameter(ShaderNamesMenuScene.N_shown, _entrance is null ? 1f : 0f);
		SetOverlay();
		var overlay = new ColorRect { Name = "Overlay", Material = _overlay, MouseFilter = MouseFilterEnum.Ignore };
		overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(overlay);
		MakeLightning();
		Cover();
	}

	/// <summary>Another scene in its place - another theme's - its clock, its entrance and where it stands going on; nothing where it is the one shown.</summary>
	public void Show(CMenuSceneLook look)
	{
		if (ReferenceEquals(look, _look) && _pictures == Pictures(look))
		{
			return;
		}
		bool struck = !ReferenceEquals(look.Lightning, _look.Lightning);
		_look = look;
		if (_stage is null)
		{
			return;                                         // not in the tree yet: made as it is
		}
		MakeLayers();
		SetOverlay();
		if (struck)
		{
			MakeLightning();
		}
	}

	/// <summary>Every picture a look names as the theme has it, to tell whether another theme draws another.</summary>
	private string Pictures(CMenuSceneLook look)
	{
		var names = new List<string>();
		foreach (CMenuLayerLook layer in look.Layers)
		{
			names.Add(_picture(layer.Texture));
			names.Add(_picture(layer.Mask));
			names.Add(_picture(layer.Clip));
		}
		return string.Join("|", names);
	}

	private void SetOverlay()
	{
		_overlay!.SetShaderParameter(ShaderNamesMenuScene.N_grain, _look.Grain);
		_overlay.SetShaderParameter(ShaderNamesMenuScene.N_vignette, _look.Vignette);
	}

	private void MakeLightning()
	{
		_lightning = null;
		foreach (AudioStreamPlayer? thunder in _thunders)
		{
			thunder?.QueueFree();
		}
		_thunders.Clear();
		if (_look.Lightning is { } lightning)
		{
			_lightning = new CLightning(lightning, Random.Shared.NextDouble);
			foreach (string sound in lightning.Sounds)
			{
				_thunders.Add(Thunder(sound));
			}
		}
	}

	private void MakeLayers()
	{
		foreach (CMenuSceneLayer layer in _layers)
		{
			_stage.RemoveChild(layer);
			layer.QueueFree();
		}
		_layers.Clear();
		_pictures = Pictures(_look);
		var textures = new CTextureManager(_directories);
		foreach (CMenuLayerLook look in _look.Layers)
		{
			if (textures.LoadFromGamePath(_picture(look.Texture)) is not { } picture)
			{
				CDiagnostics.Problem(Content.Frontend.CFrontEndLookReader.FileName, 0, $"the scene's layer {look.Texture} could not be loaded");
				continue;
			}
			Texture2D? mask = look.Mask.Length == 0 ? null : textures.LoadFromGamePath(_picture(look.Mask));
			if (look.Mask.Length > 0 && mask is null)
			{
				CDiagnostics.Problem(Content.Frontend.CFrontEndLookReader.FileName, 0, $"the scene's mask {look.Mask} could not be loaded");
			}
			Texture2D? clip = look.Clip.Length == 0 ? null : textures.LoadFromGamePath(_picture(look.Clip));
			if (look.Clip.Length > 0 && clip is null)
			{
				CDiagnostics.Problem(Content.Frontend.CFrontEndLookReader.FileName, 0, $"the scene's clip {look.Clip} could not be loaded");
			}
			var layer = new CMenuSceneLayer { Name = "Layer" + _layers.Count };
			layer.Setup(look, picture, mask, clip, _look.Darken);
			layer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
			_stage.AddChild(layer);
			_layers.Add(layer);
		}
	}

	/// <summary>A thunder's player, or null where the file is missing or not a WAV, OGG or MP3.</summary>
	private AudioStreamPlayer? Thunder(string gameRelative)
	{
		string path = _directories.Resolve(gameRelative);
		AudioStream? stream = !File.Exists(path) ? null : Path.GetExtension(path).ToLowerInvariant() switch
		{
			".wav" => AudioStreamWav.LoadFromFile(path),
			".ogg" => AudioStreamOggVorbis.LoadFromFile(path),
			".mp3" => AudioStreamMP3.LoadFromFile(path),
			_ => null,
		};
		if (stream is null)
		{
			CDiagnostics.Problem(Content.Frontend.CFrontEndLookReader.FileName, 0, $"the thunder {gameRelative} could not be loaded");
			return null;
		}
		var player = new AudioStreamPlayer { Stream = stream, Name = "Thunder" + _thunders.Count };
		AddChild(player);
		return player;
	}

	/// <summary>The entrance begun - the first strike with it - or, with none declared, the scene and its lightning started.</summary>
	public void Enter()
	{
		_started = true;
		_startedAt = Time.GetTicksUsec();
		_entering = _entrance is null ? null : new CEntrance(_entrance);
		_lightning?.Strike(0, full: true);
	}

	/// <summary>Seconds since the entrance; nought before it.</summary>
	public double Seconds => _started ? (Time.GetTicksUsec() - _startedAt) / 1_000_000d : 0d;

	public override void _Process(double delta)
	{
		if (!IsVisibleInTree())
		{
			CurrentFlash = 0f;
			return;
		}
		Cover();
		double now = Seconds;
		float flash = 0f;
		if (_lightning is not null && _started)
		{
			_lightning.Advance(now);
			flash = _lightning.Flash(now);
			foreach (int sound in _lightning.Thunders(now))
			{
				if (_thunders[sound] is { } player)
				{
					CUserSettings settings = _settings();
					player.VolumeDb = CSoundVolume.Decibels(100, CSoundVolume.Scale(settings.MasterVolume, settings.SoundFxVolume));
					player.Play();
				}
			}
		}
		// The clock runs from the scene's making, so that the smoke moves under the loading screen's last fade too.
		float clock = (float)(Time.GetTicksMsec() / 1000d % 3600d);
		foreach (CMenuSceneLayer layer in _layers)
		{
			layer.Set(clock, flash);
		}
		if (flash != CurrentFlash)
		{
			// What a material of the interface language reads as `flash`, once a frame (uilanguage.md, section 15.4).
			Ui.Materials.CUiShadeCompiler.SetFlash(flash);
		}
		CurrentFlash = flash;
		// Nought until its first strike, and counted from it: what a material reads as `lit_for`.
		Ui.Materials.CUiShadeCompiler.SetLitFor((float)now);
		float push = CMenuPush.Scale(_look.Push, _look.PushTime, Time.GetTicksMsec() / 1000d);
		_stage.PivotOffset = _stage.Size / 2f;
		_stage.Scale = new Vector2(push, push);
		// Lifted by the look's rise, the foot left to the bar that covers it.
		float rise = -_look.Rise * Size.Y;
		_stage.OffsetTop = rise;
		_stage.OffsetBottom = rise;
		TellPlace(push, rise);
		if (_overlay is not null)
		{
			float shown = _entering is null ? (_entrance is null || _started ? 1f : 0f) : Math.Max(_entering.Revealed(now), flash);
			if (_leftAt >= 0d)
			{
				// Going: the strike's glare dying away into black, slowly and then to nothing.
				float t = Math.Clamp((float)((now - _leftAt) / _leaving), 0f, 1f);
				shown = Math.Max(shown * (1f - t * t), flash * (1f - t));
			}
			_overlay.SetShaderParameter(ShaderNamesMenuScene.N_shown, shown);
			_overlay.SetShaderParameter(ShaderNamesMenuScene.N_seconds, clock);
			Vector2I window = DisplayServer.WindowGetSize();
			_overlay.SetShaderParameter(ShaderNamesMenuScene.N_size, new Vector2(Math.Max(window.X, 1), Math.Max(window.Y, 1)));
		}
	}

	/// <summary>
	/// Where its first picture lies at rest told, and how far it has crept, for what the interface language lays on it
	/// (<c>docs/mechanics/uilanguage.md</c>, section 15.3).
	/// </summary>
	private void TellPlace(float push, float rise)
	{
		if (_layers.Count == 0)
		{
			return;
		}
		Transform2D toCanvas = GetGlobalTransformWithCanvas();
		var stage = new Vector2(0f, rise);
		Ui.CUiFrontScene.Tell(toCanvas * (stage + Size / 2f), push);
		(System.Numerics.Vector2 at, System.Numerics.Vector2 size) = _layers[0].Lies(Size);
		Vector2 from = toCanvas * (stage + new Vector2(at.X, at.Y));
		Vector2 to = toCanvas * (stage + new Vector2(at.X + size.X, at.Y + size.Y));
		Lies?.Invoke(new Rect2(from, to - from));
	}

	/// <summary>The scene's rectangle made the screen's, in its parent's own units.</summary>
	private void Cover()
	{
		if (GetParent() is not CanvasItem parent)
		{
			return;
		}
		Rect2 visible = GetViewport().GetVisibleRect();
		Transform2D toLocal = parent.GetGlobalTransformWithCanvas().AffineInverse();
		Vector2 from = toLocal * visible.Position;
		Vector2 to = toLocal * visible.End;
		Position = from;
		Size = to - from;
	}
}
