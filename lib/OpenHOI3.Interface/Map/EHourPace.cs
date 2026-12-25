namespace OpenHOI3.Interface.Map;

/// <summary>Ours: how the game's hours come, for what flows on between them (<see cref="CHourFlow"/>).</summary>
public enum EHourPace
{
	/// <summary>At one of the slower speeds: the clock knows how long the next hour is off.</summary>
	Timed,

	/// <summary>At the top speed: several at once, as fast as they are worked out.</summary>
	Bursts,

	/// <summary>From another machine's game, whose clock is not known here.</summary>
	Follows,
}
