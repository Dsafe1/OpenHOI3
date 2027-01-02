using System;

namespace OpenHOI3.Content.Replays;

/// <summary>
/// The script of a playback the developer switches started - <c>--click=</c>'s steps, and the picture and the quitting after
/// them: played once, across every session the playback goes through (<c>docs/replay.md</c>, section 18). The session it is
/// begun in may give way to another while it runs - the playback crossing into its next recording, or gone back to a save - and
/// the steps left then act on that one, waiting while it is loaded. Neither begun again in the next session, where a step that
/// goes back would go back for ever, nor left with nobody to end the run, as a run gone back to the playback's start once was.
/// </summary>
/// <typeparam name="TSession">The client's session.</typeparam>
public sealed class CPlaybackScript<TSession> where TSession : class
{
	/// <summary>The session the steps act on; null while the next is being loaded, and where it could not be.</summary>
	public TSession? Session { get; private set; }

	/// <summary>Whether the steps have begun: a session made from then on plays none of its own.</summary>
	public bool Begun { get; private set; }

	/// <summary>Whether the steps wait for a session that is being loaded.</summary>
	public bool Waits { get; private set; }

	/// <summary>The steps begun by a session, which plays them to their end; false where one has begun them already.</summary>
	public bool Begin()
	{
		if (Begun)
		{
			return false;
		}
		Begun = true;
		return true;
	}

	/// <summary>The session there is gives way to one about to be loaded.</summary>
	public void GiveWay()
	{
		(Session, Waits) = (null, true);
	}

	/// <summary>A session made and shown: the steps act on it from here.</summary>
	public void TakeOver(TSession session)
	{
		(Session, Waits) = (session, false);
	}

	/// <summary>The next session could not be made: nothing comes to wait for, and the steps left run to their end without one.</summary>
	public void Fail()
	{
		Waits = false;
	}

	/// <summary>
	/// Whether a session takes a developer switch: every one where the steps have not begun, and after that those alone that
	/// only write to the log. The others were carried out before the first step, and done again would move the playback off the
	/// place it was sent to.
	/// </summary>
	public bool Takes(string argument)
	{
		return !Begun || argument == "--hash" || argument.StartsWith("--perf=", StringComparison.Ordinal);
	}
}
