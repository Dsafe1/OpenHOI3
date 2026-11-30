using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The game options' port row (<c>docs/mechanics/gameoptions.md</c>, section 3): a box of digits, five at most, and what
/// Apply stores of it.
/// </summary>
public class PortRowTests
{
	private static CEditText PortBox(string text)
	{
		return new CEditText(s => s.Length * 10f, 100f, true)
		{
			Text = text,
			Accepts = CPortRow.Accepts,
			MostCharacters = CPortRow.MostDigits,
		};
	}

	[Fact]
	public void The_box_takes_digits_alone_and_lets_the_rest_go_on()
	{
		CEditText box = PortBox("19");
		Assert.True(box.Type('3', shift: false, ctrl: false));
		Assert.False(box.Type('a', shift: false, ctrl: false));
		Assert.False(box.Type('-', shift: false, ctrl: false));
		Assert.Equal(2, box.Paste("9x0"));
		Assert.Equal("19390", box.Text);
	}

	[Fact]
	public void The_box_holds_five_digits_and_still_erases_and_takes_enter()
	{
		CEditText box = PortBox("19390");
		Assert.True(box.Type('1', shift: false, ctrl: false));
		Assert.Equal("19390", box.Text);
		Assert.True(box.Type(CEditText.Backspace, shift: false, ctrl: false));
		Assert.Equal("1939", box.Text);
		Assert.True(box.Type(CEditText.Enter, shift: false, ctrl: false));
	}

	[Theory]
	[InlineData("19555", 19555)]
	[InlineData(" 2000 ", 2000)]
	[InlineData("1", 1)]
	[InlineData("65535", 65535)]
	[InlineData("65536", 19390)]
	[InlineData("0", 19390)]
	[InlineData("", 19390)]
	[InlineData("12a", 19390)]
	[InlineData("-5", 19390)]
	public void Apply_stores_a_port_and_keeps_the_old_for_anything_else(string typed, int stored)
	{
		Assert.Equal(stored, CPortRow.Parse(typed, 19390));
	}

	[Fact]
	public void The_box_shows_the_port_as_a_bare_number()
	{
		Assert.Equal("19390", CPortRow.Text(19390));
	}
}
