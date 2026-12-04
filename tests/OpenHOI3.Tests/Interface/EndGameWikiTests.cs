using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The end-of-game screen's way into the Wiki, as <c>docs/mechanics/endgame.md</c>, section 3, has it: a mod's own window,
/// found by its name, put in only where the game has a Wiki.
/// </summary>
public class EndGameWikiTests
{
	private const string Declaration = @"guiTypes = {
	windowType = {
		name = ""openhoi_endscreen_wiki""
		backGround = """"
		position = { x = 180 y = 325 }
		size = { x = 316 y = 40 }
		moveable = 0
		fullScreen = no
		Orientation = ""CENTER""
		guiButtonType = { name = ""wiki"" position = { x = 0 y = 0 } quadTextureSprite = ""GFX_frontend_button"" buttonText = ""OPENHOI_ENDSCREEN_WIKI"" buttonFont = ""Arial_20"" }
	}
}";

	private const string TheOriginals = @"guiTypes = { windowType = { name = ""back_end"" size = { x = 1024 y = 768 } fullscreen = yes
	guiButtonType = { name = ""Exit"" position = { x = -158 y = 325 } Orientation = ""CENTER"" buttonText = ""EXIT"" } } }";

	[Fact]
	public void AModsDeclaredWindowIsFoundWithItsButtonWhereTheGameHasAWiki()
	{
		CGuiTypes types = CGuiTypes.Parse(TheOriginals + "\n" + Declaration);

		CGuiWindowType? window = CEndGameWiki.Declared(types, wiki: true);

		Assert.NotNull(window);
		CGuiButtonType? button = window!.Find<CGuiButtonType>(CEndGameWiki.ButtonName);
		Assert.NotNull(button);
		Assert.Equal("OPENHOI_ENDSCREEN_WIKI", button!.Text);
	}

	[Fact]
	public void AGameWithNoWikiPutsInNothingThoughTheModDeclaresIt()
	{
		CGuiTypes types = CGuiTypes.Parse(TheOriginals + "\n" + Declaration);

		Assert.Null(CEndGameWiki.Declared(types, wiki: false));
	}

	[Fact]
	public void WithNothingDeclaredNothingIsAdded()
	{
		CGuiTypes types = CGuiTypes.Parse(TheOriginals);

		Assert.Null(CEndGameWiki.Declared(types, wiki: true));
	}

	[Fact]
	public void TheWindowIsFoundByItsExactNameOnly()
	{
		CGuiTypes types = CGuiTypes.Parse(Declaration.Replace("openhoi_endscreen_wiki", "openhoi_endscreen"));

		Assert.Null(CEndGameWiki.Declared(types, wiki: true));
	}

	[Fact]
	public void TheTooltipIsTheLocalisationsWhereItGivesTheKeyElseTheEnglish()
	{
		Assert.Equal(CEndGameWiki.TooltipEnglish, CEndGameWiki.Tooltip(key => key));
		Assert.Equal("Die Chronik", CEndGameWiki.Tooltip(key => key == CEndGameWiki.TooltipKey ? "Die Chronik" : key));
	}
}
