using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Input;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>An Escape puts away what lies on top, one thing a press (uilanguage.md, section 16).</summary>
public class EscapeOrderTests
{
	private sealed class Shown
	{
		public string Name = "";
		public bool Up = true;
		public EEscapeAnswer Answers = EEscapeAnswer.Taken;
		public List<Shown> Inside = new();
	}

	private static Shown Window(string name, params Shown[] inside) => new() { Name = name, Inside = inside.ToList() };

	private static Shown Holder(params Shown[] inside) => new() { Answers = EEscapeAnswer.Passed, Inside = inside.ToList() };

	/// <summary>One Escape: what was put away by it, or what else came of it.</summary>
	private static string Press(Shown all)
	{
		string gone = "";
		EEscapeAnswer answer = CEscapeOrder.Ask(all, one => one.Inside.Where(inside => inside.Up).ToList(), one =>
		{
			if (one.Answers == EEscapeAnswer.Taken)
			{
				one.Up = false;
				gone = one.Name;
			}
			return one.Answers;
		});
		return answer == EEscapeAnswer.Taken ? gone : answer.ToString();
	}

	[Fact]
	public void AChoiceInAPageGoesBeforeThePageAndTheMenuComesLast()
	{
		Shown all = Holder(Window("politics", Window("minister"), Holder()));

		Assert.Equal(new[] { "minister", "politics", "Passed" }, new[] { Press(all), Press(all), Press(all) });
	}

	[Fact]
	public void AWindowBesideThePageGoesBeforeIt()
	{
		// The window of an action, of the convoys or of a new division stands in the page's holder after the page.
		Shown all = Holder(Holder(Window("diplomacy", Holder()), Holder(Window("trade"))), Holder());

		Assert.Equal(new[] { "trade", "diplomacy", "Passed" }, new[] { Press(all), Press(all), Press(all) });
	}

	[Fact]
	public void TheLastDrawnOfTwoGoesFirst()
	{
		Shown all = Holder(Window("deployment"), Window("leader", Window("search")), Window("traits"));

		Assert.Equal(new[] { "traits", "search", "leader", "deployment" }, new[] { Press(all), Press(all), Press(all), Press(all) });
	}

	[Fact]
	public void NothingUnderWhatHoldsTheKeyIsPutAway()
	{
		Shown held = Holder();
		held.Answers = EEscapeAnswer.Held;
		Shown all = Holder(Window("page"), held);

		Assert.Equal("Held", Press(all));
		Assert.True(all.Inside[0].Up);
	}
}
