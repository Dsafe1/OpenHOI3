using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// One of a mod's choices switched on or off in an enhanced game while it runs, as <see cref="CSetFixCommand"/>
/// switches a fix: the rules the game carries are changed, and with them what a save of it writes, what its hash ends
/// in and what machines playing it together compare (<c>docs/enhanced.md</c>, <i>The shape</i>). It is the host's
/// alone to give (<see cref="IHostOrder"/>).
///
/// Refused in a faithful game, which has no choices, and for a name that is no choice. A rule asked from then on
/// answers by the new state; a figure made once a day or once a month follows at its next making, and a battle at sea
/// past its first round keeps the surprise it rolled.
/// </summary>
public sealed class CSetChoiceCommand : CCommand, IHostOrder
{
	private readonly string _choice;
	private readonly bool _on;

	public CSetChoiceCommand(string choice, bool on)
	{
		_choice = choice;
		_on = on;
	}

	public override bool MayExecute(CGameState state)
	{
		return state.Rules.Enhanced && CChoices.Named(_choice) is not null;
	}

	public override void Execute(CGameState state)
	{
		state.Rules.Set(CChoices.Named(_choice)!.Value, _on);
	}
}
