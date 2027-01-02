using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Content.Music;
using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Music;
using OpenHOI3.Interface.Sound;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Audio;

/// <summary>
/// The soundtrack, as the original plays it (<c>docs/mechanics/music.md</c>; <c>reversing/findings/FINDINGS-music.md</c>):
/// one player for the whole run, which <c>Main</c> owns, so that the songs chosen last outlive a game as the original's do.
///
/// The title theme from the start of the load; in a game, the track stopped on its first frame and a song picked whenever
/// none plays or the last has ended - never on a timer, an event or the pause; the end-of-game screen's own track. A track
/// plays once. Nothing new starts while the settings' master volume is nought or below.
/// </summary>
public partial class CMusic : Node
{
	private CDirectorySettings _directories = null!;
	private Func<CUserSettings> _settings = () => CUserSettings.Default;
	private AudioStreamPlayer _player = null!;
	private readonly CSongPicker _picker = new();
	private float _volumeSent = float.NaN;

	/// <summary>Whether the track playing has come to its end, which the next look takes, as the original's end event.</summary>
	private bool _ended;

	/// <summary>The game whose songs are picked, the country played in it and its songs; null outside a game.</summary>
	private CGameState? _game;
	private Func<CCountry?> _played = () => null;
	private IReadOnlyList<CSong> _songs = Array.Empty<CSong>();

	/// <summary>Where no song is declared: the tracks of <c>music/</c> but the three named ones, the last played and when the game began.</summary>
	private string[]? _fallback;
	private int _lastFallback = -1;
	private ulong _enteredAt;

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <param name="settings">The player's settings as they stand, asked each frame: the game options window changes them.</param>
	public void Setup(CDirectorySettings directories, Func<CUserSettings> settings)
	{
		_directories = directories;
		_settings = settings;
	}

	public override void _Ready()
	{
		// Music plays on through a paused game, as the original's does.
		ProcessMode = ProcessModeEnum.Always;
		_player = new AudioStreamPlayer { Name = "Player", Bus = MakeBus() };
		_player.Finished += () => _ended = true;
		AddChild(_player);
		_startSound = new AudioStreamPlayer { Name = "StartSound" };
		AddChild(_startSound);
	}

	// ------------------------------------------------------------------------------------------------ the game's start
	/// <summary>A mod's game start, where it declares one (<c>docs/mechanics/frontendlook.md</c>, section 3).</summary>
	private CGameStartLook? _start;

	private AudioStreamPlayer _startSound = null!;

	/// <summary>The start's song: none, under the loading screen at its dimmed share, or coming up from the first frame.</summary>
	private EStartPart _startPart;

	private enum EStartPart
	{
		None,
		Dimmed,
		Rising,
	}

	private ulong _riseFrom;

	/// <summary>The start's song's path, as it was played.</summary>
	private string _startSong = "";

	public void SetGameStart(CGameStartLook? start)
	{
		_start = start;
	}

	/// <summary>
	/// Play pressed, or a save chosen: the mod's start sound at the sound effects' volume, and its song at once under the
	/// loading screen, at its dimmed share of the music's loudness - in the place of whatever plays. Nothing where the mod
	/// declares no start or the master volume is nought.
	/// </summary>
	public void StartGame()
	{
		if (_start is not { } start || !Audible)
		{
			return;
		}
		if (start.Sound.Length > 0 && LoadSound(start.Sound) is { } sound)
		{
			CUserSettings settings = _settings();
			_startSound.Stream = sound;
			_startSound.VolumeDb = CSoundVolume.Decibels(100, CSoundVolume.Scale(settings.MasterVolume, settings.SoundFxVolume));
			_startSound.Play();
		}
		if (start.Music.Length > 0)
		{
			Play(start.Music, 0f, start.Dim);
			if (_player.Playing)
			{
				_startPart = EStartPart.Dimmed;
				_startSong = start.Music;
			}
		}
		else
		{
			Stop();
		}
	}

	private AudioStream? LoadSound(string gameRelative)
	{
		string path = _directories.Resolve(gameRelative);
		if (!File.Exists(path))
		{
			GD.Print($"WARNING: music: {gameRelative} is not in the install.");
			return null;
		}
		return Path.GetExtension(path).ToLowerInvariant() switch
		{
			".wav" => AudioStreamWav.LoadFromFile(path),
			".ogg" => AudioStreamOggVorbis.LoadFromFile(path),
			".mp3" => AudioStreamMP3.LoadFromFile(path),
			_ => null,
		};
	}

	/// <summary>The start's song coming up to the whole of the music's loudness over its fade, smoothly.</summary>
	private void FollowStart()
	{
		if (_startPart != EStartPart.Rising || _start is not { } start)
		{
			return;
		}
		double t = start.FadeIn <= 0f ? 1d : (Time.GetTicksUsec() - _riseFrom) / 1_000_000d / start.FadeIn;
		if (t >= 1d)
		{
			_startPart = EStartPart.None;
			_gain = 1f;
			return;
		}
		float s = (float)(t * t * (3d - 2d * t));
		_gain = start.Dim + (1f - start.Dim) * s;
	}

	// ------------------------------------------------------------------------------------------------ the hush
	/// <summary>The music's own bus, sent on to the master: a low-pass filter and an echo, both at rest until a hush.</summary>
	private const string BusName = "OpenHOI3Music";

	private int _bus = -1;
	private AudioEffectLowPassFilter? _muffle;
	private AudioEffectDelay? _echo;

	/// <summary>How far the music is hushed, nought to one; the hush it goes by; when its echo has rung out.</summary>
	private float _hush;
	private float _hushFloor;
	private CWindowHushLook? _hushLook;
	private ulong _ringsUntil;

	/// <summary>Told each frame how far the music is hushed, eased, nought to one: for the world's sounds to follow.</summary>
	public Action<float>? Hushed { get; set; }

	private string MakeBus()
	{
		_bus = AudioServer.GetBusIndex(BusName);
		if (_bus < 0)
		{
			AudioServer.AddBus();
			_bus = AudioServer.BusCount - 1;
			AudioServer.SetBusName(_bus, BusName);
			AudioServer.SetBusSend(_bus, "Master");
			_muffle = new AudioEffectLowPassFilter { CutoffHz = 20000f, Resonance = 0.6f };
			_echo = new AudioEffectDelay
			{
				Dry = 1f,
				Tap1Active = true, Tap1DelayMs = 310f, Tap1LevelDb = -80f, Tap1Pan = -0.25f,
				Tap2Active = true, Tap2DelayMs = 620f, Tap2LevelDb = -80f, Tap2Pan = 0.25f,
				FeedbackActive = true, FeedbackDelayMs = 310f, FeedbackLevelDb = -80f, FeedbackLowpass = 3200f,
			};
			AudioServer.AddBusEffect(_bus, _muffle);
			AudioServer.AddBusEffect(_bus, _echo);
			AudioServer.SetBusEffectEnabled(_bus, 0, false);
			AudioServer.SetBusEffectEnabled(_bus, 1, false);
		}
		return BusName;
	}

	/// <summary>
	/// A mod's hush (frontendlook.md, section 8.4): with a hushing window on screen the music muffles and goes down to the
	/// hush's level over its fade, through its echo where it has one - to nothing and stopped where the level is nought, the
	/// echo ringing out; with none it comes back over the hush's way back, from where it stopped, the echo let go.
	/// </summary>
	private void FollowHush(double delta)
	{
		CWindowHushLook? shown = CMusicHush.Shown();
		if (shown is not null)
		{
			_hushLook = shown;
		}
		if (_hushLook is not { } look || _bus < 0)
		{
			return;
		}
		bool hushed = shown is not null;
		_hush = Mathf.MoveToward(_hush, hushed ? 1f : 0f, (float)delta / (hushed ? look.Fade : look.Back));
		_hushFloor = look.Level;
		if (hushed && look.Level <= 0f && _hush >= 1f && _player.Playing && !_player.StreamPaused)
		{
			_player.StreamPaused = true;
			_ringsUntil = Time.GetTicksMsec() + 4000;
		}
		else if (!hushed && _player.StreamPaused)
		{
			_player.StreamPaused = false;
		}
		float e = _hush * _hush * (3f - 2f * _hush);
		Hushed?.Invoke(e);
		bool working = _hush > 0f || Time.GetTicksMsec() < _ringsUntil;
		AudioServer.SetBusEffectEnabled(_bus, 0, working);
		AudioServer.SetBusEffectEnabled(_bus, 1, working && look.Echo > 0f);
		if (_muffle is not null)
		{
			_muffle.CutoffHz = Mathf.Lerp(20000f, 650f, e);
		}
		if (_echo is not null)
		{
			// The echo comes up as the music goes and stays up while it is stopped, so the last of it rings on.
			float wet = hushed || _player.StreamPaused ? Mathf.Clamp(_hush * 1.6f, 0f, 1f) * look.Echo : e * look.Echo;
			float db = wet <= 0.001f ? -80f : Mathf.LinearToDb(wet);
			_echo.Tap1LevelDb = db - 2f;
			_echo.Tap2LevelDb = db - 7f;
			_echo.FeedbackLevelDb = wet <= 0.001f ? -80f : db - 5f;
		}
	}

	private bool Audible => _settings().MasterVolume > 0f;

	/// <summary>The title theme, as the startup's load begins, where the master volume is above nought and no game has begun.</summary>
	public void PlayTitle()
	{
		if (Audible && _game is null)
		{
			if (_title is { } title)
			{
				PlayTitleFrom(title, 0f, ETitlePart.Intro);
				return;
			}
			Play(CMusicTracks.Title);
		}
	}

	/// <summary>A mod's title music in its parts, in the place of the title theme (<c>docs/mechanics/frontendlook.md</c>, section 3).</summary>
	private CTitleMusicLook? _title;

	/// <summary>Which part of the mod's title music plays; none where something else does, or nothing.</summary>
	private ETitlePart _titlePart;

	private enum ETitlePart
	{
		None,
		Intro,
		Fading,
		Loop,
	}

	/// <summary>The share of the music's loudness the track plays at: below one only as the loading's part fades.</summary>
	private float _gain = 1f;

	private ulong _fadeFrom;
	private TaskCompletionSource? _faded;

	/// <summary>The mod's title music, where it declares one; set before the first loading screen.</summary>
	public void SetTitle(CTitleMusicLook? title)
	{
		_title = title;
	}

	/// <summary>Whether the mod's title music's loading part is playing.</summary>
	public bool IntroPlaying => _titlePart == ETitlePart.Intro && _player.Playing;

	/// <summary>
	/// The first loading over: the loading's part faded out over its time, done when it is silent - at once where it is not
	/// playing.
	/// </summary>
	public Task EndIntro()
	{
		if (_titlePart != ETitlePart.Intro || !_player.Playing || _title is null)
		{
			return Task.CompletedTask;
		}
		_titlePart = ETitlePart.Fading;
		_fadeFrom = Time.GetTicksUsec();
		_faded = new TaskCompletionSource();
		return _faded.Task;
	}

	/// <summary>
	/// The main menu comes on: the mod's title music from its drop - true where it so starts - unless a track of another kind is playing - the end of
	/// a game's march, which goes on into the menu - or the music is already round on the whole track.
	/// </summary>
	public bool Drop()
	{
		if (_title is not { } title || _game is not null || !Audible || _titlePart == ETitlePart.Loop)
		{
			return false;
		}
		if (_titlePart == ETitlePart.None && _player.Playing)
		{
			return false;
		}
		PlayTitleFrom(title, title.Drop, ETitlePart.Loop);
		return _titlePart == ETitlePart.Loop;
	}

	/// <summary>Where the mod's title music is, in seconds of its track; null where it is not playing.</summary>
	public double? TitlePosition => _titlePart != ETitlePart.None && _player.Playing ? _player.GetPlaybackPosition() : null;

	private void PlayTitleFrom(CTitleMusicLook title, float seconds, ETitlePart part)
	{
		Play(title.File, seconds);
		_titlePart = _player.Playing ? part : ETitlePart.None;
		_gain = 1f;
		_faded?.TrySetResult();
		_faded = null;
		ApplyVolume();
	}

	/// <summary>The mod's title music kept to its part: the intro sent back before the drop, the fade, the whole track round.</summary>
	private void FollowTitle()
	{
		if (_title is not { } title)
		{
			return;
		}
		switch (_titlePart)
		{
			case ETitlePart.Intro when _player.Playing:
				if (CTitleCue.IntroSeek(_player.GetPlaybackPosition(), title.Drop, title.IntroLoop) is { } back)
				{
					_player.Seek((float)back);
				}
				break;
			case ETitlePart.Fading:
				_gain = CTitleCue.FadeGain((Time.GetTicksUsec() - _fadeFrom) / 1_000_000d, title.FadeOut);
				if (_gain <= 0f)
				{
					_player.Stop();
					_faded?.TrySetResult();
					_faded = null;
				}
				break;
			case ETitlePart.Loop when _ended:
				_ended = false;
				PlayTitleFrom(title, 0f, ETitlePart.Loop);
				break;
		}
	}

	/// <summary>
	/// A game's first frame: whatever plays stopped - the title theme, as a rule - and songs picked from now on, in the
	/// played country's scope.
	/// </summary>
	public void EnterGame(CGameState state, Func<CCountry?> played, IReadOnlyList<CSong> songs)
	{
		// A mod's start song goes on as the game's first, coming up from its dimmed share; anything else is stopped.
		bool startSong = _startPart == EStartPart.Dimmed && _player.Playing;
		if (startSong)
		{
			_startPart = EStartPart.Rising;
			_riseFrom = Time.GetTicksUsec();
			int index = -1;
			for (int i = 0; i < songs.Count; i++)
			{
				if (string.Equals("music/" + songs[i].Path, _startSong, StringComparison.OrdinalIgnoreCase)
					|| string.Equals(songs[i].Path, _startSong, StringComparison.OrdinalIgnoreCase))
				{
					index = i;
					break;
				}
			}
			if (index >= 0)
			{
				_picker.Chosen(index);
			}
		}
		else
		{
			Stop();
		}
		_game = state;
		_loadingInPlace = false;
		_played = played;
		_songs = songs;
		_enteredAt = Time.GetTicksMsec();
		_lastFallback = -1;
	}

	/// <summary>
	/// A game about to be loaded in the place of the one played - a playback across a load, a game between machines brought
	/// into step: what plays plays on and no song is picked meanwhile, and the game given way to is not held while the next
	/// loads (docs/performance.md).
	/// </summary>
	public void LoadingInPlace()
	{
		_loadingInPlace = _game is not null;
		_game = null;
	}

	/// <summary>That game loaded: the songs picked in it from now on, as they were in the one before.</summary>
	public void LoadedInPlace(CGameState state)
	{
		if (_loadingInPlace)
		{
			_loadingInPlace = false;
			_game = state;
		}
	}

	/// <summary>Whether a game is being loaded in the place of one the music was picking in.</summary>
	private bool _loadingInPlace;

	/// <summary>A game left by any road: the music stopped, and no song picked until the next game.</summary>
	public void LeaveGame()
	{
		if (_game is null && !_loadingInPlace)
		{
			return;
		}
		_game = null;
		_loadingInPlace = false;
		// The played country's question and the songs let go of with the game: the question is a closure of the session's
		// start, which holds the whole game, and kept here it kept the game left alive at the menu (docs/performance.md,
		// section 12).
		_played = () => null;
		_songs = Array.Empty<CSong>();
		Stop();
	}

	/// <summary>
	/// The end-of-game screen: the game left, and the victory march where the player's faction won, else the dies irae, where
	/// the master volume is above nought. It plays once and carries on into the main menu. Where a mod declares its title
	/// music, that plays in their place from its drop, round and round, on into the menu as it does there
	/// (<c>docs/mechanics/frontendlook.md</c>, section 3).
	/// </summary>
	public void PlayEnd(bool won)
	{
		LeaveGame();
		if (!Audible)
		{
			return;
		}
		if (_title is { } title)
		{
			PlayTitleFrom(title, title.Drop, ETitlePart.Loop);
			return;
		}
		Play(won ? CMusicTracks.Victory : CMusicTracks.Defeat);
	}

	/// <summary>
	/// The console's <c>nextsong</c>: the same pick, played at once over what plays, whatever the volume; the name of the
	/// song, or nothing where none could be picked or no game is played.
	/// </summary>
	public string NextSong()
	{
		if (_game is null || PickSong() is not { } path)
		{
			return "";
		}
		Play(path);
		return path;
	}

	/// <summary>The player set to the settings' volume, as they stand - each frame, and before any track starts.</summary>
	private void ApplyVolume()
	{
		CUserSettings settings = _settings();
		float decibels = CMusicTracks.Decibels(settings.MasterVolume, settings.MusicVolume);
		float gain = _gain * (1f - _hush * _hush * (3f - 2f * _hush) * (1f - _hushFloor));
		if (gain < 1f)
		{
			decibels = CTitleCue.Decibels(decibels, gain);
		}
		if (decibels != _volumeSent)
		{
			_volumeSent = decibels;
			_player.VolumeDb = decibels;
		}
	}

	/// <summary>Whether the game's hours run beside the frame, when nothing may read the game; null where none does.</summary>
	public Func<bool>? GameBusy { get; set; }

	public override void _Process(double delta)
	{
		FollowHush(delta);
		FollowStart();
		ApplyVolume();
		if (_player.StreamPaused)
		{
			// Hushed: nothing follows on from a song that has stopped where it was.
			return;
		}
		FollowTitle();
		if (_game is null || !Audible)
		{
			return;
		}
		bool ended = _ended;
		_ended = false;
		if (_player.Playing && !ended)
		{
			return;
		}
		// A song's chance asks the game, which is the hours' while they run beside the frame: picked once they are collected.
		if (GameBusy?.Invoke() == true)
		{
			_ended = ended;
			return;
		}
		if (PickSong() is { } path)
		{
			Play(path);
		}
	}

	/// <summary>The next song's path, or null: the picker over the songs, or the fallback list where none is declared.</summary>
	private string? PickSong()
	{
		if (_game is null)
		{
			return null;
		}
		if (_songs.Count == 0)
		{
			return PickFallback();
		}
		CGameState state = _game;
		CEventScope scope = CEventScope.Start(_played()?.Tag);
		int chosen = _picker.Pick(_songs, song => CEventChance.Days(state, song.Chance, scope), () => Random.Shared.Next(),
			state.Rules.Chooses(Sim.Rules.EChoice.WeightedSongs));
		// A path of two characters or fewer is not played: a song with no name.
		return chosen >= 0 && _songs[chosen].Path.Length > 2 ? _songs[chosen].Path : null;
	}

	/// <summary>
	/// Where no <c>music/*.txt</c> declares a song: the track of whole seconds since the game began, modulo the count, never
	/// the last one again. The original waits for the second to turn in a loop, and with a single track for ever; here it waits
	/// a frame (<c>docs/mechanics/music.md</c>, *Ours*).
	/// </summary>
	private string? PickFallback()
	{
		_fallback ??= _directories.ListFiles("music", "*.mp3")
			.Select(path => "music/" + Path.GetFileName(path))
			.Where(CMusicTracks.IsFallbackTrack)
			.OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
			.ToArray();
		if (_fallback.Length == 0)
		{
			return null;
		}
		int index = (int)((Time.GetTicksMsec() - _enteredAt) / 1000UL % (ulong)_fallback.Length);
		if (index == _lastFallback)
		{
			return null;
		}
		_lastFallback = index;
		return _fallback[index];
	}

	/// <summary>A track of the install's, through its layers, played from its start over what plays; a file that will not load is left out and what plays goes on.</summary>
	private void Play(string gameRelative, float fromSeconds = 0f, float gain = 1f)
	{
		string path = _directories.Resolve(gameRelative);
		if (!File.Exists(path))
		{
			GD.Print($"WARNING: music: {gameRelative} is not in the install.");
			return;
		}
		if (AudioStreamMP3.LoadFromFile(path) is not { } stream)
		{
			GD.Print($"WARNING: music: {gameRelative} could not be read.");
			return;
		}
		// The last song's data given back at once rather than left to the collector, which sees only its wrapper.
		AudioStream? before = _player.Stream;
		_player.Stream = stream;
		before?.Dispose();
		_ended = false;
		// The volume first: a track started before the first frame's look would otherwise begin at the player's full volume.
		_titlePart = ETitlePart.None;
		_startPart = EStartPart.None;
		_gain = gain;
		ApplyVolume();
		_player.Play(fromSeconds);
		GD.Print($"new song {gameRelative}" + (fromSeconds > 0f ? $" from {fromSeconds:0.##} s" : ""));
	}

	private void Stop()
	{
		_player.Stop();
		_ended = false;
		_titlePart = ETitlePart.None;
		_startPart = EStartPart.None;
		_gain = 1f;
		_faded?.TrySetResult();
		_faded = null;
	}
}
