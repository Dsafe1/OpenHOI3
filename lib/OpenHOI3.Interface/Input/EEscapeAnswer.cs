namespace OpenHOI3.Interface.Input;

/// <summary>What one window answers to an Escape (<see cref="CEscapeOrder"/>).</summary>
public enum EEscapeAnswer
{
	/// <summary>It has nothing to put away: what lies under it is asked.</summary>
	Passed,

	/// <summary>It put itself, or something of its own, away: the key has done its one thing.</summary>
	Taken,

	/// <summary>It keeps the key from all that lies under it, and answers it another way.</summary>
	Held,
}
