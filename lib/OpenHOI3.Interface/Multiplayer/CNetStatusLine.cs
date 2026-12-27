namespace OpenHOI3.Interface.Multiplayer;

/// <summary>
/// When the line under the top bar that says what a game between machines waits for is shown: only once there has been
/// something to say for a second. At the top speed the host waits a frame or two for a client all the time, which is
/// the window at work and nothing a player need be told. A figure that moves - how far a game being sent has come -
/// does not begin the second again, or a sending would never be said at all (<c>docs/multiplayer.md</c>, section 13).
/// </summary>
public sealed class CNetStatusLine
{
	/// <summary>How long there has to be something to say before it is said, in milliseconds.</summary>
	public const ulong Stands = 1000;

	private string _now = "";
	private ulong _since;
	private bool _shown;

	/// <summary>What is to be on screen, given what there is to say this frame and the time in milliseconds.</summary>
	public string Take(string text, ulong now)
	{
		if (text.Length == 0)
		{
			_now = "";
			_shown = false;
			return "";
		}
		// Once it is shown, what follows it takes its place at once.
		if (!_shown && !SameWords(text, _now))
		{
			_since = now;
		}
		_now = text;
		_shown = _shown || now - _since >= Stands;
		return _shown ? text : "";
	}

	/// <summary>Whether two texts are the same but for the figures in them.</summary>
	public static bool SameWords(string? one, string? other)
	{
		if (one is null || other is null)
		{
			return one == other;
		}
		int i = 0;
		int j = 0;
		while (true)
		{
			while (i < one.Length && char.IsAsciiDigit(one[i]))
			{
				i++;
			}
			while (j < other.Length && char.IsAsciiDigit(other[j]))
			{
				j++;
			}
			if (i == one.Length || j == other.Length)
			{
				return i == one.Length && j == other.Length;
			}
			if (one[i++] != other[j++])
			{
				return false;
			}
		}
	}
}
