using System;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// What the game is doing while a war is left or land changes owner, for the playthrough record to tell how
/// (<see cref="CPlaythrough.Settling"/>): disposed, it is done. Read by nothing in the game.
/// </summary>
public readonly struct CPlaythroughSettling : IDisposable
{
	private readonly CPlaythrough? _record;

	internal CPlaythroughSettling(CPlaythrough record)
	{
		_record = record;
	}

	public void Dispose() => _record?.EndSettling();
}
