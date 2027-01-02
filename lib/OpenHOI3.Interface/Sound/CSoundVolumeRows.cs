using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Content.Settings;
using OpenHOI3.Content.Windows;

namespace OpenHOI3.Interface.Sound;

/// <summary>
/// How loud each of the game's sounds is, as the options' Audio tab offers it (<c>docs/mechanics/gameoptions.md</c>, section 3):
/// the sounds there are, in the mod's groups, each with a volume of its own and each group with one for all of it. A volume is
/// heard from the moment it is given (<c>sound.md</c>, section 9); what they were as the options were opened is kept, for leaving
/// them without Apply.
/// </summary>
public sealed class CSoundVolumeRows
{
	/// <summary>What stands before a sound's name, in capitals, in the localisation key of its words.</summary>
	public const string NameKey = "OPENHOI_WIN_SOUND_";

	private readonly ISoundVolumes _volumes;
	private readonly Dictionary<string, int> _before = new(StringComparer.OrdinalIgnoreCase);

	/// <param name="groups">The mod's groups. One with none of the game's sounds is left out, and so is a sound no group takes.</param>
	public CSoundVolumeRows(ISoundVolumes volumes, IReadOnlyList<CSoundGroup> groups)
	{
		_volumes = volumes;
		var there = new HashSet<string>(volumes.Names, StringComparer.OrdinalIgnoreCase);
		var named = new HashSet<string>(groups.SelectMany(group => group.Sounds), StringComparer.OrdinalIgnoreCase);
		var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var made = new List<CSoundGroup>();
		foreach (CSoundGroup group in groups.Where(group => !group.Hidden))
		{
			List<string> sounds = group.Sounds.Where(name => there.Contains(name) && taken.Add(name)).ToList();
			if (group.Others)
			{
				sounds.AddRange(volumes.Names.Where(name => !named.Contains(name) && taken.Add(name)));
			}
			if (sounds.Count > 0)
			{
				made.Add(group with { Sounds = sounds });
			}
		}
		Groups = made;
	}

	/// <summary>The groups shown, each with the sounds of it there are.</summary>
	public IReadOnlyList<CSoundGroup> Groups { get; }

	/// <summary>A sound's words: its text, or the name its file gives it where it has none.</summary>
	public static string Title(string sound, Func<string, string?> find) => find(NameKey + sound.ToUpperInvariant()) ?? sound;

	public int Volume(string sound) => _volumes.Volume(sound);

	/// <summary>A group's volume: what its sounds have between them, which each has once the group's own has been moved.</summary>
	public int Volume(CSoundGroup group) => (int)Math.Round(group.Sounds.Average(_volumes.Volume), MidpointRounding.AwayFromZero);

	/// <summary>Whether every sound of a group is as loud as the game has it: nothing to put back.</summary>
	public bool IsFull(CSoundGroup group) => group.Sounds.All(sound => _volumes.Volume(sound) == CEnhancedSettings.FullSoundVolume);

	public bool AllFull => Groups.All(IsFull);

	public void Set(string sound, int percent) => _volumes.SetVolume(sound, percent);

	public void Set(CSoundGroup group, int percent)
	{
		foreach (string sound in group.Sounds)
		{
			_volumes.SetVolume(sound, percent);
		}
	}

	/// <summary>Every sound as loud as the game has it.</summary>
	public void ResetAll()
	{
		foreach (CSoundGroup group in Groups)
		{
			Set(group, CEnhancedSettings.FullSoundVolume);
		}
	}

	/// <summary>The volumes as they are now are what <see cref="PutBack"/> goes back to: the options opened, or applied.</summary>
	public void Remember()
	{
		_before.Clear();
		foreach (string sound in Groups.SelectMany(group => group.Sounds))
		{
			_before[sound] = _volumes.Volume(sound);
		}
	}

	/// <summary>The options left without Apply.</summary>
	public void PutBack()
	{
		foreach ((string sound, int percent) in _before)
		{
			_volumes.SetVolume(sound, percent);
		}
	}
}
