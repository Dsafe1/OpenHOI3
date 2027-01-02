using System;
using System.Globalization;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Events;

/// <summary>
/// A whole deck of events or messages closed at once, and what the player is asked before it is (<c>docs/mechanics/uilanguage.md</c>,
/// section 11.8; <c>events.md</c>, section 10): how many go, and how many wait for a choice of his and stay. The words are the mod's.
/// </summary>
/// <param name="Deck">The deck's name, as its windows' declaration gives it: <c>events</c>.</param>
public sealed record CDeckClosing(string Deck, int Closing, int Staying)
{
	/// <summary>
	/// Whether an event may be answered unseen: with one option there is nothing to choose, and with none nothing but its time running out
	/// would end it. One with a choice is his to answer. One only looked at, in a playback, asks nothing.
	/// </summary>
	public static bool MayClose(CEvent shown, bool asks) => !asks || shown.Options.Count <= 1;

	/// <summary>What is asked, a part of the mod's keys for the dialog's head and its two keys: <c>CLOSE_EVENTS</c>.</summary>
	public string Asks => "CLOSE_" + Deck.ToUpperInvariant();

	public string Head(Func<string, string> localise) => localise("OPENHOI_ASK_HEAD_" + Asks);

	/// <summary>How many go and what that does; and after it, where some stay, how many and why.</summary>
	public string Question(Func<string, string> localise)
	{
		string going = Counted(localise, "OPENHOI_ASK_SAY_" + Asks, Closing);
		return Staying == 0 ? going : going + "\n\n" + Counted(localise, "OPENHOI_ASK_STAY_" + Asks, Staying);
	}

	private static string Counted(Func<string, string> localise, string key, int count) =>
		localise(key + (count == 1 ? "_ONE" : "_MANY")).Replace("$COUNT$", count.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
}
