namespace OpenHOI3.Sim.Commands;

/// <summary>
/// The game seeded again while it runs, for testing by hand: a game's rolls follow from its seed and the order they are
/// made in, which a save keeps, so a battle played again from one save goes the same way each time. The seed is chosen
/// where the order is given and carried in it, so every machine playing the game, and a recording played back, seeds the
/// same; it is the host's alone to give (<see cref="IHostOrder"/>).
///
/// Both of the game's generators start again from it - the game's own and the AI's (<see cref="CGameState.Seed"/>) - and
/// with them every roll made from then on, the AI's runs side by side and the scripts' draws among them. A save made
/// after holds the new seed and the draws since, and goes on from there. Ours: the original has no such order
/// (<c>docs/mechanics/modwindows.md</c>, section 6.6.1).
/// </summary>
public sealed class CReseedCommand : CCommand, IHostOrder
{
	private readonly uint _seed;

	public CReseedCommand(uint seed)
	{
		_seed = seed;
	}

	/// <summary>The seed the game is given.</summary>
	public uint Seed => _seed;

	public override bool MayExecute(CGameState state)
	{
		return true;
	}

	public override void Execute(CGameState state)
	{
		state.Seed = _seed;
	}
}
