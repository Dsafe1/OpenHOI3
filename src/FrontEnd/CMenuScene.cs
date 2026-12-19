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

	/// <summary>
	/// The lightning's flash on the scene shown now, nought to its brightest and nought where none is shown: what a button
	/// look's <c>lightning</c> catches (<c>docs/mechanics/frontendlook.md</c>, section 6). The screen's, never the game's.
	/// </summary>
	public static float CurrentFlash { get; private set; }

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CMenuSceneLook look, CEntranceLook? entrance, CDirectorySettings directories, Func<CUserSettings> settings)
	{
		_look = look;
		_entrance = entrance;
		_directories = directories;
		_settings = settings;
	}

	public override void _ExitTree()
	{
		CurrentFlash = 0f;
	}

	public override void _Ready()
	{
		Name = "openhoi_menu_scene";
		MouseFilter = MouseFilterEnum.Ignore;
		var textures = new CTextureManager(_directories);
		// The layers stand on a stage of their own, which the slow push draws larger about its middle; what lies over them does not move.
		_stage = new Control { Name = "Stage", MouseFilter = MouseFilterEnum.Ignore };
		_stage.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(_stage);
		foreach (CMenuLayerLook look in _look.Layers)
		{
			if (textures.LoadFromGamePath(look.Texture) is not { } picture)
			{
				CDiagnostics.Problem(Content.Frontend.CFrontEndLookReader.FileName, 0, $"the scene's layer {look.Texture} could not be loaded");
				continue;
			}
			Texture2D? mask = look.Mask.Length == 0 ? null : textures.LoadFromGamePath(look.Mask);
			if (look.Mask.Length > 0 && mask is null)
			{
				CDiagnostics.Problem(Content.Frontend.CFrontEndLookReader.FileName, 0, $"the scene's mask {look.Mask} could not be loaded");
			}
			Texture2D? clip = look.Clip.Length == 0 ? null : textures.LoadFromGamePath(look.Clip);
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
		_overlay = new ShaderMaterial { Shader = GD.Load<Shader>(OverlayShaderPath) };
		_overlay.SetShaderParameter(ShaderNamesMenuScene.N_grain, _look.Grain);
		_overlay.SetShaderParameter(ShaderNamesMenuScene.N_vignette, _look.Vignette);
		_overlay.SetShaderParameter(ShaderNamesMenuScene.N_shown, _entrance is null ? 1f : 0f);
		var overlay = new ColorRect { Name = "Overlay", Material = _overlay, MouseFilter = MouseFilterEnum.Ignore };
		overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(overlay);
		if (_look.Lightning is { } lightning)
		{
			_lightning = new CLightning(lightning, Random.Shared.NextDouble);
			foreach (string sound in lightning.Sounds)
			{
				_thunders.Add(Thunder(sound));
			}
		}
		Cover();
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
		CurrentFlash = flash;
		float push = CMenuPush.Scale(_look.Push, _look.PushTime, Time.GetTicksMsec() / 1000d);
		_stage.PivotOffset = _stage.Size / 2f;
		_stage.Scale = new Vector2(push, push);
		// Lifted by the look's rise, the foot left to the bar that covers it.
		float rise = -_look.Rise * Size.Y;
		_stage.OffsetTop = rise;
		_stage.OffsetBottom = rise;
		if (_overlay is not null)
		{
			float shown = _entering is null ? (_entrance is null || _started ? 1f : 0f) : Math.Max(_entering.Revealed(now), flash);
			_overlay.SetShaderParameter(ShaderNamesMenuScene.N_shown, shown);
			_overlay.SetShaderParameter(ShaderNamesMenuScene.N_seconds, clock);
			Vector2I window = DisplayServer.WindowGetSize();
			_overlay.SetShaderParameter(ShaderNamesMenuScene.N_size, new Vector2(Math.Max(window.X, 1), Math.Max(window.Y, 1)));
		}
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
