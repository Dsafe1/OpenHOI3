namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: when the collector's spare room may be given back while a game is played (<see cref="CMemoryReturn"/>, which stops
/// every managed thread for some 0.4 s): the player away and the game standing for a while, much to give back, and a
/// rest since the last time (<c>docs/performance.md</c>, section 61). It asks no clock and no collector: it is told both.
/// </summary>
public sealed class CSpareRoomWatch
{
	/// <summary>
	/// How long nobody may have touched the game, in seconds: well past a look at another window and back, so that it is most
	/// unlikely to be come back to in the very moment the frames stand still.
	/// </summary>
	public const double AwaySeconds = 60;

	/// <summary>The rest between one time and the next, in seconds.</summary>
	public const double RestSeconds = 300;

	/// <summary>What the collector has to hold beyond what the last time left it, in bytes.</summary>
	public const long LeastSpare = 256L * 1024 * 1024;

	private double? _awaySince;
	private double _lastAt;
	private long _lastLeft;
	private bool _looked;

	/// <param name="now">The time, in seconds of any clock that only goes forward.</param>
	/// <param name="committed">What the collector holds from the system now, the load's own giving back just done.</param>
	public CSpareRoomWatch(double now, long committed)
	{
		_lastAt = now;
		_lastLeft = committed;
	}

	/// <summary>
	/// Whether it is time. What the collector holds is asked once for each time away: a game that stands makes next to nothing.
	/// </summary>
	/// <param name="away">Whether the window has lost the focus, the game stands and nothing has been touched since the last call.</param>
	public bool Due(double now, bool away, System.Func<long> committed)
	{
		if (!away)
		{
			_awaySince = null;
			_looked = false;
			return false;
		}
		_awaySince ??= now;
		if (_looked || now - _awaySince < AwaySeconds || now - _lastAt < RestSeconds)
		{
			return false;
		}
		_looked = true;
		return committed() - _lastLeft >= LeastSpare;
	}

	/// <summary>The room given back, and what the collector was left with: the next time is counted from here.</summary>
	public void Given(double now, long committed)
	{
		_lastAt = now;
		_lastLeft = committed;
	}
}
