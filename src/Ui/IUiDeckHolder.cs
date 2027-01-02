namespace OpenHOI3.Ui;

/// <summary>
/// What holds a card of a deck and knows what it is about - an event's window, a message's popup -, asked as the whole deck is closed
/// (<c>docs/mechanics/uilanguage.md</c>, section 11.8).
/// </summary>
public interface IUiDeckHolder
{
	/// <summary>Whether it may go without the player's having looked at it: not where it waits for a choice of his.</summary>
	bool MayClose { get; }

	/// <summary>Closed with the rest of its deck, as by its own key; nothing where it has gone or been answered meanwhile.</summary>
	void CloseWithDeck();
}
