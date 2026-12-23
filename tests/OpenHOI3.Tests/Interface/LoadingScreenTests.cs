using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Loading;

namespace OpenHOI3.Tests.Interface;

/// <summary>The loading screen's picture, layout and font: <c>docs/mechanics/loadingscreen.md</c>.</summary>
public class LoadingScreenTests
{
	[Fact]
	public void TheFontReadsTheLoadingLineOnceBeforeDisplayPunctuation()
	{
		int reads = 0;
		string shown = CLoadingLayout.DisplayLine("start", line =>
		{
			reads++;
			Assert.Equal("start", line);
			return "Préparation\u0085";
		});
		Assert.Equal("Préparation…", shown);
		Assert.Equal(1, reads);
	}

	[Fact]
	public void ALoadingLineCanUseTheInterfacesMultibyteReader()
	{
		const string held = "\u00D6\u00D0\u00CE\u00C4 50%";
		Assert.Equal("中文 50%", CLoadingLayout.DisplayLine(held, OpenHOI3.Content.Charsets.CGbkText.Decode));
		Assert.Equal(held, CLoadingLayout.DisplayLine(held, null));
	}

	[Theory]
	[InlineData("Loading...", "Loading...")]
	[InlineData("Création du monde\u0085", "Création du monde…")]
	[InlineData("", "")]
	public void LinesWithoutAReaderKeepTheDefaultCharacterSet(string line, string shown)
	{
		Assert.Equal(shown, CLoadingLayout.DisplayLine(line, null));
	}

	[Fact]
	public void PicturesStepFromTheFirstAndHoldAtTheLast()
	{
		var pictures = new CLoadingPictures(3, firstOnly: false);
		Assert.Equal(0, pictures.Shown);
		pictures.Step();
		Assert.Equal(1, pictures.Shown);
		pictures.Step();
		pictures.Step();
		pictures.Step();
		Assert.Equal(2, pictures.Shown);
	}

	[Fact]
	public void AfterTheFirstMenuOnlyTheFirstPictureShows()
	{
		var pictures = new CLoadingPictures(6, firstOnly: true);
		pictures.Step();
		pictures.Step();
		Assert.Equal(0, pictures.Shown);
		Assert.Equal(-1, new CLoadingPictures(0, firstOnly: false).Shown);
	}

	[Fact]
	public void ThePictureIsASquareAsWideAsTheScreenCentred()
	{
		(Vector2 at, Vector2 size) = CLoadingLayout.Picture(1920f, 1080f);
		Assert.Equal(new Vector2(1920f, 1920f), size);
		// 420 cut from the top and as much from the bottom.
		Assert.Equal(new Vector2(0f, -420f), at);
	}

	[Fact]
	public void TheStripStandsFourAboveTheBottomAndTheTextBoxEightAbove()
	{
		(Vector2 stripAt, Vector2 stripSize) = CLoadingLayout.Strip(1920f, 1080f);
		Assert.Equal(new Vector2(660f, 972f), stripAt);
		Assert.Equal(1080f - 4f, stripAt.Y + stripSize.Y);
		(Vector2 textAt, Vector2 textSize) = CLoadingLayout.Text(1920f, 1080f);
		Assert.Equal(new Vector2(0f, 972f), textAt);
		Assert.Equal(1080f - 8f, textAt.Y + textSize.Y);
		Assert.Equal(1920f, textSize.X);
	}

	[Fact]
	public void AnAutosaveIsHeldUntilAFrameHasShownItsNotice()
	{
		var held = new CHeldAutosaves();
		Assert.False(held.Waiting);
		held.FrameDrawn();
		Assert.Empty(held.Take());

		string[] own = { "autosave.hoi3" };
		string[] extra = { "autosave_premonth.hoi3" };
		held.Ask(extra);
		held.Ask(own);
		// Asked, and no frame drawn since: the notice is up, and nothing is written yet.
		Assert.True(held.Waiting);
		Assert.Empty(held.Take());
		Assert.True(held.Waiting);
		// The frame with the notice drawn: both are written as the next begins, in the order asked, and once.
		held.FrameDrawn();
		Assert.Equal(new[] { extra, own }, held.Take());
		Assert.False(held.Waiting);
		Assert.Empty(held.Take());

		// A frame drawn before the asking shows no notice and counts for nothing.
		held.FrameDrawn();
		held.Ask(own);
		Assert.Empty(held.Take());
		// Where the game is run on with no frame between, it is written at once.
		Assert.Equal(new[] { own }, held.Take(whetherShownOrNot: true));
		Assert.False(held.Waiting);
	}

	[Fact]
	public void ATrueTypeFontIsReadByItsNameTheLaterWinning()
	{
		var fonts = new Dictionary<string, CTrueTypeFont>();
		CTrueTypeFontReader.Read(ClausewitzParser.Parse(
			"bitmapfonts = { bitmapfont = { name = \"vic_18\" } } fonts = { font = { name = \"Loading_Font\" fontname = \"Arial\" height = 32 charset = \"ANSI\" color = 0xffffffff } }"),
			fonts);
		CTrueTypeFontReader.Read(ClausewitzParser.Parse("fonts = { font = { name = \"Loading_Font\" fontname = \"Tahoma\" height = 24 color = 0xff00ff00 } }"),
			fonts);

		CTrueTypeFont font = Assert.Single(fonts).Value;
		Assert.Equal("Tahoma", font.FontName);
		Assert.Equal(24, font.Height);
		Assert.Equal(1f, font.Color.G);
		Assert.Equal(0f, font.Color.R);
	}
}
