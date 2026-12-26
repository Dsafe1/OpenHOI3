namespace OpenHOI3.Interface.Map;

/// <summary>
/// Which of the small markers on the map the pointer has opened (<c>docs/mechanics/uilanguage.md</c>, section 11.7): the one it has
/// been on for a moment, so that nothing opens under a pointer that is swept over the map or under which the map is moved; and
/// none as soon as it has left it.
/// </summary>
public sealed class CMarkerPointer<T> where T : class
{
	private T? _on;
	private double _since;

	/// <summary>The marker opened, or null.</summary>
	public T? Opened { get; private set; }

	/// <summary>Told each frame what the pointer is on.</summary>
	/// <param name="now">The clock on the wall, in seconds.</param>
	public void Take(T? on, double now, double wait)
	{
		if (!ReferenceEquals(on, _on))
		{
			(_on, _since) = (on, now);
		}
		Opened = on is not null && now - _since >= wait ? on : null;
	}
}
