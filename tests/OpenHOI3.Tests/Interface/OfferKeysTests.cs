using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Tests.Interface;

/// <summary>Whom Enter and Escape answer among the offers open as popups (<c>docs/mechanics/agreements.md</c>, section 10).</summary>
public class OfferKeysTests
{
	private readonly COfferKeys _keys = new();

	[Fact]
	public void The_offer_on_top_answers_once_it_has_been_there_a_moment()
	{
		Assert.Equal(EOfferKey.GoesOn, _keys.Of(null, covered: false, 10));
		Assert.Equal(EOfferKey.Held, _keys.Of("first", covered: false, 11));
		Assert.Equal(EOfferKey.Held, _keys.Of("first", covered: false, 11.3));
		Assert.Equal(EOfferKey.Answers, _keys.Of("first", covered: false, 11.4));
		// Another opened over it since is another thing to answer.
		Assert.Equal(EOfferKey.Held, _keys.Of("second", covered: false, 12));
	}

	[Fact]
	public void Those_under_one_the_player_answered_are_his_at_once_and_those_under_one_that_lapsed_are_not()
	{
		_keys.Of("first", covered: false, 0);
		Assert.Equal(EOfferKey.Answers, _keys.Of("first", covered: false, 5));
		_keys.Answered("first");
		Assert.Equal(EOfferKey.Answers, _keys.Of("second", covered: false, 5.05));
		// The second goes by itself: the key that was meant for it is not the third's.
		Assert.Equal(EOfferKey.Held, _keys.Of("third", covered: false, 6));
		Assert.Equal(EOfferKey.Answers, _keys.Of("third", covered: false, 7));
	}

	[Fact]
	public void One_answered_beside_the_pile_says_nothing_of_the_next_that_comes_on_top()
	{
		_keys.Of("top", covered: false, 0);
		_keys.Of("top", covered: false, 5);
		_keys.Answered("beside");
		Assert.Equal(EOfferKey.Held, _keys.Of("new", covered: false, 5.1));
	}

	[Fact]
	public void Under_an_event_come_up_over_it_the_keys_go_on_and_nothing_is_answered_as_it_comes_or_goes()
	{
		_keys.Of("offer", covered: false, 0);
		Assert.Equal(EOfferKey.Held, _keys.Of("offer", covered: true, 5));
		Assert.Equal(EOfferKey.GoesOn, _keys.Of("offer", covered: true, 6));
		Assert.Equal(EOfferKey.Held, _keys.Of("offer", covered: false, 7));
		Assert.Equal(EOfferKey.Answers, _keys.Of("offer", covered: false, 8));
	}

	[Fact]
	public void With_the_last_answered_the_keys_are_free_at_once()
	{
		_keys.Of("last", covered: false, 0);
		_keys.Of("last", covered: false, 5);
		_keys.Answered("last");
		Assert.Equal(EOfferKey.GoesOn, _keys.Of(null, covered: false, 5.01));
	}
}
