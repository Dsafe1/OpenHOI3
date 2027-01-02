namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Whom Enter and Escape answer among the offers open as popups: the one on top, if nothing lies over its keys - and never one
/// that came there by itself a moment ago, since the hand meant what was there before. *Ours*, for a mod that declares the popup.
/// See <c>docs/mechanics/agreements.md</c>, section 10.
/// </summary>
public sealed class COfferKeys
{
	/// <summary>How long what is on top has to have been there, in seconds, unless it is there by the player's own answer to the one over it.</summary>
	public const double Moment = 0.35;

	private object? _top;
	private bool _covered;
	private bool _byHand;
	private double _since = double.NegativeInfinity;

	/// <summary>The player has answered an offer: where it was the one on top the next is his at once, so that he may go through them as fast as he presses.</summary>
	public void Answered(object offer) => _byHand = ReferenceEquals(offer, _top);

	/// <summary>
	/// What a key is now. Asked every frame too, so that a change is known from when it came.
	/// </summary>
	/// <param name="top">The offer on top; null where none is open.</param>
	/// <param name="covered">Whether another window lies over its keys: an event come up since.</param>
	/// <param name="now">Seconds of real time.</param>
	public EOfferKey Of(object? top, bool covered, double now)
	{
		if (!ReferenceEquals(top, _top) || covered != _covered)
		{
			_since = _byHand && !covered ? double.NegativeInfinity : now;
			_byHand = false;
			(_top, _covered) = (top, covered);
		}
		return top is null ? EOfferKey.GoesOn : now - _since < Moment ? EOfferKey.Held : covered ? EOfferKey.GoesOn : EOfferKey.Answers;
	}
}
