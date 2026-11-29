using OpenHOI3.Interface.Input;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A button's shortcut as the original reads one (<c>reversing/findings/FINDINGS-editbox.md</c>, section 7.1): a single
/// character is the typed character, its case counting; nineteen names, matched with case, are keys.
/// </summary>
public class ShortcutTests
{
	[Fact]
	public void ASingleLetterIsTheTypedLetterInItsCase()
	{
		// The province view's rows: N for the naval base, n for the anti-aircraft guns.
		CShortcut naval = CShortcut.Parse("N");
		CShortcut antiAir = CShortcut.Parse("n");
		Assert.True(naval.IsTyped('N'));
		Assert.False(naval.IsTyped('n'));
		Assert.True(antiAir.IsTyped('n'));
		Assert.False(antiAir.IsTyped('N'));
		Assert.NotEqual(naval, antiAir);
	}

	[Fact]
	public void AnyOneCharacterIsAShortcutPunctuationToo()
	{
		Assert.True(CShortcut.Parse("<").IsTyped('<'));
		Assert.True(CShortcut.Parse("+").IsTyped('+'));
		Assert.True(CShortcut.Parse(".").IsTyped('.'));
		Assert.True(CShortcut.Parse("7").IsTyped('7'));
		// Nothing typed - a letter with Ctrl held - is no character's.
		Assert.False(CShortcut.Parse("b").IsTyped(0));
	}

	[Fact]
	public void SpaceAndEnterAreCharactersAndTheRestOfTheNamesKeys()
	{
		Assert.Equal(new CShortcut(EShortcutKey.None, ' '), CShortcut.Parse("SPACE"));
		Assert.Equal(new CShortcut(EShortcutKey.None, CShortcut.Enter), CShortcut.Parse("ENTER"));
		Assert.Equal(EShortcutKey.Escape, CShortcut.Parse("ESCAPE").Key);
		Assert.Equal(EShortcutKey.PageDown, CShortcut.Parse("PAGE_DOWN").Key);
		Assert.Equal(EShortcutKey.F8, CShortcut.Parse("F8").Key);
		Assert.Equal(EShortcutKey.Delete, CShortcut.Parse("DEL").Key);
		Assert.Equal(EShortcutKey.Left, CShortcut.Parse("LEFT").Key);
		Assert.False(CShortcut.Parse("F1").IsCharacter);
	}

	[Fact]
	public void ANameIsMatchedWithCaseAndOnlyTheOriginalsNamesAreKeys()
	{
		Assert.True(CShortcut.Parse("escape").IsNone);
		Assert.True(CShortcut.Parse("Enter").IsNone);
		Assert.True(CShortcut.Parse("TAB").IsNone);
		Assert.True(CShortcut.Parse("RETURN").IsNone);
		Assert.True(CShortcut.Parse("F9").IsNone);
		Assert.True(CShortcut.Parse("F12").IsNone);
		Assert.True(CShortcut.Parse("").IsNone);
		Assert.True(CShortcut.Parse(null).IsNone);
	}

	[Fact]
	public void EveryShortcutButEscapeRepeatsWhileHeld()
	{
		Assert.False(CShortcut.Parse("ESCAPE").Repeats);
		Assert.True(CShortcut.Parse("n").Repeats);
		Assert.True(CShortcut.Parse("F3").Repeats);
	}
}
