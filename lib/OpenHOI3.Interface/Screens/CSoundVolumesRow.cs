namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The names of the Audio tab's part for the volume of each sound (<c>docs/mechanics/gameoptions.md</c>, section 3): a window a
/// mod's interface files declare, made as a part of <c>menu_settings_AUDIO</c> in an enhanced game, with a list of the mod's groups
/// of sounds (<see cref="Content.Frontend.CSoundGroup"/>), each opened to its sounds. Element names are the contract.
/// </summary>
public static class CSoundVolumesRow
{
	public const string WindowName = "openhoi_sound_options";

	public const string List = "openhoi_sounds_list";

	/// <summary>Every sound at its full volume again.</summary>
	public const string ResetAll = "openhoi_sounds_reset_all";

	/// <summary>A group's row, and a sound's under it.</summary>
	public const string GroupEntry = "openhoi_sound_group_entry";

	public const string SoundEntry = "openhoi_sound_entry";

	/// <summary>In either row: its words, its slider, what that stands at, and its key back to the full volume.</summary>
	public const string Name = "name";

	public const string Slider = "volume_slider";

	public const string Value = "volume_value";

	public const string Reset = "reset";

	/// <summary>A group's key that opens and shuts it.</summary>
	public const string Open = "open";

	/// <summary>A sound's key that plays it, and stops it while it plays.</summary>
	public const string Try = "try";

	/// <summary>A group's fact, <c>yes</c> while its sounds are listed; a sound's while it is heard; and one whose volume is not full.</summary>
	public const string OpenFact = "open", PlayingFact = "playing", ChangedFact = "changed";

	/// <summary>The window's fact, <c>yes</c> where the sound last tried could not be heard.</summary>
	public const string SilentFact = "silent";
}
