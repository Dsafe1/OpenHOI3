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
	}

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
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
	public void Play(string name)
	{
		if (!Enabled || name.Length == 0)
		{
			return;
		}
		float scale = Scale();
		if (scale <= 0f || Volume(name) <= 0 || Player(name) is not { } player
			|| !_effects.TryGetValue(name, out CSoundEffect? effect))
		{
			return;
		}
		player.VolumeDb = Decibels(effect, scale);
		player.Play();
	}

	private float Scale()
	{
		CUserSettings settings = _settings();
		return CSoundVolume.Scale(settings.MasterVolume, settings.SoundFxVolume);
	}

	/// <summary>The decibels a sound plays at: the original's, and what the player's own volume of it takes off.</summary>
	private float Decibels(CSoundEffect effect, float scale)
	{
		return Math.Max(CSoundVolume.Decibels(effect.Volume, scale) + CSoundVolume.OwnDecibels(Volume(effect.Name)), CSoundVolume.Silence);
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
			player.VolumeDb = Decibels(effect, Scale());
		}
		_untilKept = KeptAfter;
	}

	public bool Try(string name)
	{
		Play(name);
		return IsPlaying(name);
	}

	public void Stop(string name)
	{
		if (_players.TryGetValue(name, out AudioStreamPlayer? player) && player is not null)
		{
			player.Stop();
		}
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

	private AudioStreamPlayer? Player(string name)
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
		else if (Load(effect) is { } stream)
		{
			player = new AudioStreamPlayer
			{
				Name = "Sound_" + effect.Name,
				Stream = stream,
				MaxPolyphony = effect.Single ? 1 : CSoundEffect.Voices,
				// A pitch is a playback rate in Hz, given against the file's own rate.
				PitchScale = effect.Pitch > 0 && stream.MixRate > 0 ? (float)effect.Pitch / stream.MixRate : 1f,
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
			AddChild(player);
		}
		_players[name] = player;
		return player;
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
