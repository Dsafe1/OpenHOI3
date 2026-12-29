using System.Collections.Generic;

namespace OpenHOI3.Content.Windows;

/// <summary>
/// The sound effects as a page offers them to the player: how loud each is, as a share the player gives it, and a sound
/// tried and stopped - what a mod's page asks through <c>OpenHOI3.Sounds</c> (<c>docs/mechanics/modwindows.md</c>,
/// section 6.12). The client answers, which plays them; nothing here is the game's, so a page asks as it draws.
/// </summary>
public interface ISoundVolumes
{
	/// <summary>Every sound <c>interface/sound.sfx</c> names, in the file's order.</summary>
	IReadOnlyList<string> Names { get; }

	/// <summary>The player's volume of a sound, 0 to 100: 100 where none was chosen.</summary>
	int Volume(string name);

	/// <summary>
	/// The sound's volume from now on, one playing at once with it; held between 0 and 100, and kept with the player's
	/// settings shortly after. A name the file has not got is passed over.
	/// </summary>
	void SetVolume(string name, int percent);

	/// <summary>The sound played once, to hear it. Answers whether it is: not where its volume or the game's is nought.</summary>
	bool Try(string name);

	/// <summary>The sound stopped, whatever played it.</summary>
	void Stop(string name);

	/// <summary>Whether the sound is playing, whatever played it.</summary>
	bool IsPlaying(string name);
}
