using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The client's saves wanted and not yet made, in the order asked: an autosave's once the frame showing its notice is
/// drawn, and a save the menu asked for (<c>docs/mechanics/savegame.md</c>, section 11). Each is made in its turn beside
/// the frames, or - where the game is about to run on with no frame between, or to be let go - all of them at once on the
/// caller's thread (<see cref="MakeAll"/>), so that no save asked for is dropped. <c>Where</c> names a save in a failure;
/// <c>Write</c> writes its text once made.
/// </summary>
public sealed class CSavesWanted
{
	private readonly Queue<(string Where, Action<CSaveTextWriter> Write)> _wanted = new();

	/// <summary>How many are wanted and not yet taken.</summary>
	public int Count => _wanted.Count;

	/// <summary>A save wanted, after those already wanted.</summary>
	public void Want(string where, Action<CSaveTextWriter> write)
	{
		_wanted.Enqueue((where, write));
	}

	/// <summary>The next save wanted, the oldest first, taken to be made; or none.</summary>
	public bool TryTake(out (string Where, Action<CSaveTextWriter> Write) wanted)
	{
		return _wanted.TryDequeue(out wanted);
	}

	/// <summary>
	/// Every save wanted made now on this thread, in the order asked - <paramref name="before"/> run before each is made,
	/// <paramref name="make"/> making its text - and each handed to <paramref name="writing"/> to be written on its own
	/// thread as ever. A save whose text could not be made is kept as a failure there, to be said as a writing's is, and
	/// the rest are made all the same.
	/// </summary>
	public void MakeAll(Func<CSaveTextWriter> make, CSavesWriting writing, Action? before = null)
	{
		while (TryTake(out var wanted))
		{
			before?.Invoke();
			CSaveTextWriter text;
			try
			{
				text = make();
			}
			catch (Exception failed)
			{
				writing.Failed(wanted.Where, failed);
				continue;
			}
			writing.Add(wanted.Where, () => wanted.Write(text));
		}
	}
}
