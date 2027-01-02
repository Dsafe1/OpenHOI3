using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Settings;
using OpenHOI3.Content.Sound;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Sound;

namespace OpenHOI3.Audio;

/// <summary>
/// The original's sound effects: <c>interface/sound.sfx</c>'s sounds, each played by name, 64 voices or one, at the volume the
/// settings give - linear in decibels - and most of them only when not already sounding. See <c>docs/mechanics/sound.md</c>
/// and <c>reversing/findings/FINDINGS-soundeffects.md</c>.
/// </summary>
public partial class CSoundEffects : Node, ISoundVolumes
{
	private CDirectorySettings _directories = null!;
	private Func<CUserSettings> _settings = () => CUserSettings.Default;
	private Dictionary<string, CSoundEffect> _effects = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Each sound's player, made the first time it plays; null where its wav could not be read.</summary>
	private readonly Dictionary<string, AudioStreamPlayer?> _players = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The names asked for that sound.sfx has not got, each reported once, as the original logs them.</summary>
	private readonly HashSet<string> _missing = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Every sound's name, in the file's order.</summary>
	private IReadOnlyList<string> _names = Array.Empty<string>();

	/// <summary>The player's own volume of each sound other than 100.</summary>
	private readonly Dictionary<string, int> _volumes = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>How long after the last change the volumes are kept, in seconds: a slider changes them every frame it is dragged.</summary>
	private const double KeptAfter = 0.5;

	/// <summary>The seconds until changed volumes are kept; nought where nothing waits.</summary>
	private double _untilKept;

	/// <summary>
	/// Whether a sound may start: the original's is switched off while a game's screen is being built, and nothing is heard
	/// then (section 6).
	/// </summary>
	public bool Enabled { get; set; } = true;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CDirectorySettings directories, Func<CUserSettings> settings)
	{
		_directories = directories;
		_settings = settings;
		_effects = CSoundEffectReader.Load(directories, CDiagnostics.Problem);
		_names = new List<string>(_effects.Keys);
		Looks = OpenHOI3.Content.Frontend.CSoundLookReader.Read(directories);
	}

	/// <summary>
	/// Ours, an enhanced game's: a mod's way with some of the sounds - a pitch, heard once when started together
	/// (<c>interface/openhoi/sounds.txt</c>; frontendlook.md, section 8.5). None in a faithful game.
	/// </summary>
	public OpenHOI3.Content.Frontend.CSoundLooks Looks { get; private set; } = OpenHOI3.Content.Frontend.CSoundLooks.None;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
	}

	/// <summary>
	/// Ours: the bus the battles' sounds are played on, muffled and lowered as the music is while a mod's hushing window is
	/// up (frontendlook.md, section 8.4) - the sounds of the world, not of the window's own keys.
	/// </summary>
	private const string WorldBusName = "OpenHOI3World";

	private int _worldBus = -1;
	private AudioEffectLowPassFilter? _worldMuffle;

	private string WorldBus()
	{
		_worldBus = AudioServer.GetBusIndex(WorldBusName);
		if (_worldBus < 0)
		{
			AudioServer.AddBus();
			_worldBus = AudioServer.BusCount - 1;
			AudioServer.SetBusName(_worldBus, WorldBusName);
			AudioServer.SetBusSend(_worldBus, "Master");
			_worldMuffle = new AudioEffectLowPassFilter { CutoffHz = 20000f, Resonance = 0.6f };
			AudioServer.AddBusEffect(_worldBus, _worldMuffle);
			AudioServer.SetBusEffectEnabled(_worldBus, 0, false);
		}
		return WorldBusName;
	}

	/// <summary>The hush last set on the world's bus.</summary>
	private float _worldHush;

	/// <summary>How far the music is hushed, eased, nought to one: the world's sounds follow it.</summary>
	public void FollowHush(float eased)
	{
		// Only as it changes: the music hands it every frame.
		if (_worldBus < 0 || eased == _worldHush)
		{
			return;
		}
		_worldHush = eased;
		AudioServer.SetBusEffectEnabled(_worldBus, 0, eased > 0f);
		if (_worldMuffle is not null)
		{
			_worldMuffle.CutoffHz = Mathf.Lerp(20000f, 650f, eased);
		}
		AudioServer.SetBusVolumeDb(_worldBus, -9f * eased);
	}

	/// <summary>Whether any voice of the sound is playing.</summary>
	public bool IsPlaying(string name)
	{
		return _players.TryGetValue(name, out AudioStreamPlayer? player) && player is not null && player.Playing;
	}

	/// <summary>Plays the sound unless it is already playing: the way nearly every sound of the original is played.</summary>
	public void PlayUnlessPlaying(string name)
	{
		if (!IsPlaying(name))
		{
			Play(name);
		}
	}

	/// <summary>Plays the sound on a free voice of its 64, or its one voice from the start; the event window's way.</summary>
	public void Play(string name) => Play(name, world: false);

	/// <summary>What the theme of the declared interface plays in place of a sound of the game's (<c>uilanguage.md</c>, section 8.2): another's name, or a file of the mod's.</summary>
	public Func<string, string>? InPlace { get; set; }

	/// <summary>
	/// Plays the sound as <see cref="Play(string)"/>; a sound of the world - a battle - on the bus hushed with the music.
	/// </summary>
	public void Play(string name, bool world)
	{
		if (!Enabled || name.Length == 0)
		{
			return;
		}
		// The player's own volume of a sound holds for what the theme plays in its place too.
		int asked = Volume(name);
		if (asked <= 0)
		{
			return;
		}
		if (!world && InPlace?.Invoke(name) is { } other && other != name)
		{
			if (other.Contains('/'))
			{
				PlayFile(other, Mathf.DbToLinear(CSoundVolume.OwnDecibels(asked)));
				return;
			}
			name = other;
			asked = Math.Min(asked, Volume(name));
		}
		OpenHOI3.Content.Frontend.CSoundLook? look = Looks.Find(name);
		// A sound the mod has heard once: several windows coming up together sound it once, not on a voice each.
		if (look is { Once: true } && IsPlaying(name))
		{
			return;
		}
		float scale = Scale();
		if (scale <= 0f || asked <= 0 || Player(name, world) is not { } player || !_effects.TryGetValue(name, out CSoundEffect? effect))
		{
			return;
		}
		player.VolumeDb = Decibels(effect, scale, asked);
		player.Play();
	}

	/// <summary>The players of files of a mod's that are none of the sound file's sounds, by their paths; null where one could not be read.</summary>
	private readonly Dictionary<string, AudioStreamPlayer?> _files = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// A wav of a mod's by its path in the layers played over the game, at a share of the player's effects volume: what a
	/// declaration in the interface language names as a sound (<c>docs/mechanics/uilanguage.md</c>, section 7). Kept once read.
	/// </summary>
	public void PlayFile(string path, float volume = 1f)
	{
		float db = VolumeDb();
		if (db <= -80f || volume <= 0f || FilePlayer(path) is not { } player)
		{
			return;
		}
		player.VolumeDb = db + Mathf.LinearToDb(volume);
		player.Play();
	}

	/// <summary>
	/// A mod's file read before it is first played, and played once unheard, so that the frame it is first heard in neither reads it
	/// nor sets its playing up with the audio driver, which held a frame of the main menu.
	/// </summary>
	public void LoadFile(string path)
	{
		if (!_files.ContainsKey(path) && FilePlayer(path) is { } player && player.IsInsideTree())
		{
			player.VolumeDb = -80f;
			player.Play();
		}
	}

	private AudioStreamPlayer? FilePlayer(string path)
	{
		if (_files.TryGetValue(path, out AudioStreamPlayer? made))
		{
			return made;
		}
		string file = _directories.Resolve(path);
		AudioStreamPlayer? player = null;
		if (System.IO.File.Exists(file) && AudioStreamWav.LoadFromFile(file) is { } stream)
		{
			player = new AudioStreamPlayer { Name = "File_" + _files.Count, Stream = stream, MaxPolyphony = 8 };
			AddChild(player);
		}
		else
		{
			CDiagnostics.Problem($"sound: the file {path} is missing or could not be read");
		}
		_files[path] = player;
		return player;
	}

	/// <summary>
	/// The player's sound effects volume as decibels, as the effects of the sound file are played. Silence where effects are
	/// off.
	/// </summary>
	private float VolumeDb()
	{
		if (!Enabled)
		{
			return -80f;
		}
		float scale = Scale();
		return scale <= 0f ? -80f : CSoundVolume.Decibels(100, scale);
	}

	private float Scale()
	{
		CUserSettings settings = _settings();
		return CSoundVolume.Scale(settings.MasterVolume, settings.SoundFxVolume);
	}

	/// <summary>The decibels a sound plays at: the original's, and what the player's own volume of it takes off.</summary>
	private static float Decibels(CSoundEffect effect, float scale, int own)
	{
		return Math.Max(CSoundVolume.Decibels(effect.Volume, scale) + CSoundVolume.OwnDecibels(own), CSoundVolume.Silence);
	}

	/// <summary>
	/// The volumes the player has given single sounds, taken over at the start: an enhanced game's alone (sound.md, section 9).
	/// </summary>
	public void SetVolumes(IReadOnlyDictionary<string, int>? volumes)
	{
		_volumes.Clear();
		foreach ((string name, int percent) in volumes ?? new Dictionary<string, int>())
		{
			_volumes[name] = percent;
		}
	}

	/// <summary>Raised with the volumes other than 100 once the player has left them alone for a moment, to be kept.</summary>
	public event Action<IReadOnlyDictionary<string, int>>? VolumesChanged;

	public IReadOnlyList<string> Names => _names;

	public int Volume(string name) => _volumes.TryGetValue(name, out int percent) ? percent : CEnhancedSettings.FullSoundVolume;

	public void SetVolume(string name, int percent)
	{
		percent = Math.Clamp(percent, 0, CEnhancedSettings.FullSoundVolume);
		if (!_effects.TryGetValue(name, out CSoundEffect? effect) || percent == Volume(name))
		{
			return;
		}
		if (percent == CEnhancedSettings.FullSoundVolume)
		{
			_volumes.Remove(name);
		}
		else
		{
			_volumes[effect.Name] = percent;
		}
		// One playing is heard at it at once: a battle's sounds are long.
		if (_players.TryGetValue(name, out AudioStreamPlayer? player) && player is not null)
		{
			player.VolumeDb = Decibels(effect, Scale(), percent);
		}
		_untilKept = KeptAfter;
	}

	public bool Try(string name)
	{
		Play(name);
		return IsPlaying(name) || InPlaceOf(name) is { Playing: true };
	}

	/// <summary>What the theme plays in place of a sound, where that has a player already; null where it plays the sound itself.</summary>
	private AudioStreamPlayer? InPlaceOf(string name)
	{
		if (InPlace?.Invoke(name) is not { } other || other == name)
		{
			return null;
		}
		return other.Contains('/') ? _files.GetValueOrDefault(other) : _players.GetValueOrDefault(other);
	}

	bool ISoundVolumes.IsPlaying(string name) => IsPlaying(name) || InPlaceOf(name) is { Playing: true };

	public void Stop(string name)
	{
		if (_players.TryGetValue(name, out AudioStreamPlayer? player) && player is not null)
		{
			player.Stop();
		}
		InPlaceOf(name)?.Stop();
	}

	public override void _Process(double delta)
	{
		if (_untilKept > 0 && (_untilKept -= delta) <= 0)
		{
			KeepVolumes();
		}
	}

	public override void _ExitTree()
	{
		// The program closed within the moment after a change.
		if (_untilKept > 0)
		{
			KeepVolumes();
		}
	}

	private void KeepVolumes()
	{
		_untilKept = 0;
		VolumesChanged?.Invoke(new Dictionary<string, int>(_volumes, StringComparer.OrdinalIgnoreCase));
	}

	private AudioStreamPlayer? Player(string name, bool world = false)
	{
		if (_players.TryGetValue(name, out AudioStreamPlayer? made))
		{
			return made;
		}
		AudioStreamPlayer? player = null;
		if (!_effects.TryGetValue(name, out CSoundEffect? effect))
		{
			if (_missing.Add(name))
			{
				CDiagnostics.Problem($"sound: no sound '{name}' in {CSoundEffectReader.FilePath}");
			}
		}
		else if (Load(effect) is { } loaded)
		{
			// A mod's sound cut, muffled or made quieter, on its samples, once (frontendlook.md, section 8.5).
			AudioStreamWav stream = Looks.Find(effect.Name) is { Reshaped: true } look && Shaped(loaded, look) is { } shaped
				? shaped : loaded;
			player = new AudioStreamPlayer
			{
				Name = "Sound_" + effect.Name,
				Stream = stream,
				MaxPolyphony = effect.Single ? 1 : CSoundEffect.Voices,
				// A pitch is a playback rate in Hz, given against the file's own rate.
				PitchScale = (effect.Pitch > 0 && stream.MixRate > 0 ? (float)effect.Pitch / stream.MixRate : 1f)
					* (Looks.Find(effect.Name)?.Pitch ?? 1f),
			};
			// A pan, as the original's DirectSound applies one: each side's gain on the samples themselves, a mono sound
			// made stereo (sound.md, section 2).
			if (effect.Pan != 0 && Panned(stream, effect.Pan) is { } panned)
			{
				player.Stream = panned;
			}
			else if (effect.Pan != 0)
			{
				CDiagnostics.Warn($"sound: '{effect.Name}' has a pan, and its samples are of a kind it is not applied to");
			}
			if (world)
			{
				player.Bus = WorldBus();
			}
			AddChild(player);
		}
		_players[name] = player;
		return player;
	}

	/// <summary>The sound reworked as a mod's look asks, as sixteen bits; null for samples other than 8 or 16 bits.</summary>
	private static AudioStreamWav? Shaped(AudioStreamWav stream, OpenHOI3.Content.Frontend.CSoundLook look)
	{
		if (Sixteen(stream) is not { } data)
		{
			return null;
		}
		return new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			Stereo = stream.Stereo,
			MixRate = stream.MixRate,
			Data = Interface.Sound.CSoundShape.Apply16(data, stream.Stereo, stream.MixRate, look.Length, look.Muffle, look.Volume),
		};
	}

	/// <summary>A sound's samples as sixteen bits; null for samples of another kind.</summary>
	private static byte[]? Sixteen(AudioStreamWav stream)
	{
		byte[] data = stream.Data;
		if (stream.Format == AudioStreamWav.FormatEnum.Format8Bits)
		{
			var wide = new byte[data.Length * 2];
			for (int i = 0; i < data.Length; i++)
			{
				short sample = (short)((sbyte)data[i] << 8);
				wide[2 * i] = (byte)sample;
				wide[2 * i + 1] = (byte)(sample >> 8);
			}
			return wide;
		}
		return stream.Format == AudioStreamWav.FormatEnum.Format16Bits ? data : null;
	}

	/// <summary>The sound as stereo with the pan's two gains on its samples; null for samples other than 8 or 16 bits.</summary>
	private static AudioStreamWav? Panned(AudioStreamWav stream, int pan)
	{
		byte[] data = stream.Data;
		if (stream.Format == AudioStreamWav.FormatEnum.Format8Bits)
		{
			// Eight bits, signed as Godot holds them, widened to sixteen first.
			var wide = new byte[data.Length * 2];
			for (int i = 0; i < data.Length; i++)
			{
				short sample = (short)((sbyte)data[i] << 8);
				wide[2 * i] = (byte)sample;
				wide[2 * i + 1] = (byte)(sample >> 8);
			}
			data = wide;
		}
		else if (stream.Format != AudioStreamWav.FormatEnum.Format16Bits)
		{
			return null;
		}
		return new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			Stereo = true,
			MixRate = stream.MixRate,
			LoopMode = stream.LoopMode,
			LoopBegin = stream.LoopBegin,
			LoopEnd = stream.LoopEnd,
			Data = CSoundPan.Apply16(data, stream.Stereo, pan),
		};
	}

	private AudioStreamWav? Load(CSoundEffect effect)
	{
		string path = _directories.Resolve(effect.Path);
		if (!System.IO.File.Exists(path))
		{
			CDiagnostics.Problem(_directories.Resolve(CSoundEffectReader.FilePath), effect.Line,
				$"sound: '{effect.Name}' names {effect.Path}, which is missing");
			return null;
		}
		AudioStreamWav? stream = AudioStreamWav.LoadFromFile(path);
		if (stream is null)
		{
			CDiagnostics.Problem(path, 0, "sound: could not be read");
		}
		return stream;
	}
}
