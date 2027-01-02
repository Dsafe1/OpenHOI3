
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface;

namespace OpenHOI3.Tests.Interface;

/// <summary>Where an element goes, against <c>docs/mechanics/interface.md</c>, section 3.</summary>
public class GuiLayoutTests
{
	private static CGuiIconType At(int x, int y, EGuiOrientation orientation)
	{
		return new CGuiIconType { Name = "a", Position = new CGuiPoint(x, y), Orientation = orientation };
	}

	[Theory]
	[InlineData(EGuiOrientation.UpperLeft, 0f, 0f)]
	[InlineData(EGuiOrientation.UpperRight, 1f, 0f)]
	[InlineData(EGuiOrientation.LowerLeft, 0f, 1f)]
	[InlineData(EGuiOrientation.LowerRight, 1f, 1f)]
	[InlineData(EGuiOrientation.Center, 0.5f, 0.5f)]
	[InlineData(EGuiOrientation.CenterUp, 0.5f, 0f)]
	[InlineData(EGuiOrientation.CenterDown, 0.5f, 1f)]
	public void AnOrientationNamesAPointOfTheParent(EGuiOrientation orientation, float x, float y)
	{
		Assert.Equal((x, y), CGuiLayout.Anchor(orientation));
	}

	[Fact]
	public void ThePositionIsMeasuredFromThatPoint()
	{
		// A button 25 in from the right edge stays there on a wider screen.
		Assert.Equal((1895f, 58f), CGuiLayout.UpperLeft(At(-25, 58, EGuiOrientation.UpperRight), 1920, 1080));
		Assert.Equal((2535f, 58f), CGuiLayout.UpperLeft(At(-25, 58, EGuiOrientation.UpperRight), 2560, 1080));

		// A window of 1120 by 768 put at -555, -330 from the centre sits about the middle.
		Assert.Equal((405f, 210f), CGuiLayout.UpperLeft(At(-555, -330, EGuiOrientation.Center), 1920, 1080));
	}

	[Fact]
	public void Rows_that_share_a_lists_height_are_as_high_as_their_number_leaves_between_the_least_and_the_most()
	{
		// Eight laws two beside each other in 860, 4 between the lines: four lines.
		Assert.Equal(212f, CGuiLayout.RowShare(860f, 8, 2, 4f, 96f, 250f));
		// A submod's fourteen: seven lines, all in sight still.
		Assert.Equal(119f, CGuiLayout.RowShare(860f, 14, 2, 4f, 96f, 250f));
		Assert.True(7 * 119f + 6 * 4f <= 860f);
		// Thirty would be too low to read: at the least, and the list scrolls. Five are no giants.
		Assert.Equal(96f, CGuiLayout.RowShare(860f, 30, 2, 4f, 96f, 250f));
		Assert.Equal(250f, CGuiLayout.RowShare(860f, 5, 2, 4f, 96f, 250f));
		Assert.Equal(96f, CGuiLayout.RowShare(860f, 0, 2, 4f, 96f, 250f));
	}

	[Fact]
	public void AListBoxShowsAsManyLinesAsGoWholeIntoItsHeight()
	{
		// The production screen's three lists are whole numbers of their lines.
		Assert.Equal(7, CGuiLayout.ListRows(280, 40f));
		Assert.Equal(4, CGuiLayout.ListRows(176, 44f));
		Assert.Equal(6, CGuiLayout.ListRows(132, 22f));
		// The brigade builder's is not, and the half line over is no row.
		Assert.Equal(12, CGuiLayout.ListRows(300, 24f));
		// A box lower than a line has none, and neither has a line with no height.
		Assert.Equal(0, CGuiLayout.ListRows(20, 24f));
		Assert.Equal(0, CGuiLayout.ListRows(300, 0f));
	}

	[Fact]
	public void AFrameIsAFractionOfTheTextureSoItsResolutionDoesNotMatter()
	{
		// Six frames: the first starts at the left edge and each is a sixth wide.
		Assert.Equal((0f, 1f / 6f), CGuiLayout.FrameRegion(1, 6));
		Assert.Equal((5f / 6f, 1f / 6f), CGuiLayout.FrameRegion(6, 6));
		Assert.Equal((0.5f, 0.5f), CGuiLayout.FrameRegion(2, 2));
	}

	[Fact]
	public void CentredTextIsCentredInTheWholeBoxFromItsBorder()
	{
		// A technology's difficulty is a box 24 wide with a border of 4. Its figure, a "1"
		// that is 6 wide with 4 of ink, starts 13 in: the border, half the box, less half
		// the line.
		float start = CGuiLayout.TextStart(EGuiTextFormat.Centre, EGuiOrientation.UpperLeft, border: 4, boxWidth: 24,
			textWidth: 6);
		Assert.Equal(13f, start);

		// With the shift every glyph is drawn at, that is where the original's own screen
		// has it: the box is at 811 and the ink of the "1" runs from 825, which is in the
		// middle of the circle painted from 819 to 835.
		Assert.Equal(825f, 811 + start + CGuiLayout.GlyphShiftX);

		// And the year beside it, "1938", 32 wide in a box of 60 at 823: its ink starts
		// one in from the pen, at 843.
		float year = CGuiLayout.TextStart(EGuiTextFormat.Centre, EGuiOrientation.UpperLeft, border: 4, boxWidth: 60,
			textWidth: 32);
		Assert.Equal(843f, 823 + year + CGuiLayout.GlyphShiftX + 1);
	}

	[Fact]
	public void TheHalvesAreCutToWholeNumbersBeforeTheyAreTakenApart()
	{
		// A line 31 wide in a box of 60: thirty less fifteen, not fourteen and a half.
		Assert.Equal(15f, CGuiLayout.TextStart(EGuiTextFormat.Centre, EGuiOrientation.UpperLeft, 0, 60, 31f));
	}

	[Fact]
	public void TextSetLeftStartsAtTheBorderAndSetRightEndsAtTheBoxsEdge()
	{
		Assert.Equal(4f, CGuiLayout.TextStart(EGuiTextFormat.Left, EGuiOrientation.UpperLeft, 4, 100, 30f));
		Assert.Equal(70f, CGuiLayout.TextStart(EGuiTextFormat.Right, EGuiOrientation.UpperLeft, 4, 100, 30f));
	}

	[Fact]
	public void ABoxMeasuredFromTheUpperRightHasTheBorderAddedOnceMore()
	{
		Assert.Equal(8f, CGuiLayout.TextStart(EGuiTextFormat.Left, EGuiOrientation.UpperRight, 4, 100, 30f));
		Assert.Equal(74f, CGuiLayout.TextStart(EGuiTextFormat.Right, EGuiOrientation.UpperRight, 4, 100, 30f));
		Assert.Equal(43f, CGuiLayout.TextStart(EGuiTextFormat.Centre, EGuiOrientation.UpperRight, 4, 100, 30f));
	}

	[Fact]
	public void AFrameNumberOffTheSheetGetsTheNearestThatIsOnIt()
	{
		Assert.Equal(CGuiLayout.FrameRegion(1, 6), CGuiLayout.FrameRegion(0, 6));
		Assert.Equal(CGuiLayout.FrameRegion(6, 6), CGuiLayout.FrameRegion(9, 6));
		Assert.Equal((0f, 1f), CGuiLayout.FrameRegion(3, 0));
	}

	[Fact]
	public void A_list_of_entries_own_heights_touches_where_it_fits_and_hides_whole_what_lies_past_its_box()
	{
		// All fit: from the border down, touching.
		(bool spills, int?[] placed) = CGuiLayout.ByHeights(new[] { 40, 44, 28 }, 1200, 0, 0f);
		Assert.False(spills);
		Assert.Equal(new int?[] { 0, 40, 84 }, placed);

		// The base game's panel, 1200 high with no bar: the entries from the top that begin in the box; one beginning
		// at its foot is hidden, and so is one that begins inside and runs past it.
		(bool overflows, int?[] tops) = CGuiLayout.ByHeights(new[] { 150, 150, 150, 150, 150, 150, 150, 150, 150 }, 1200, 0, 0f);
		Assert.True(overflows);
		Assert.Equal(new int?[] { 0, 150, 300, 450, 600, 750, 900, 1050, null }, tops);
		Assert.Equal(new int?[] { 0, null }, CGuiLayout.ByHeights(new[] { 1000, 300 }, 1200, 0, 0f).Tops);

		// A bar at half of what does not fit, 600: an entry beginning above 300 is hidden whole, the rest start at the top.
		Assert.Equal(new int?[] { null, 0, 600 }, CGuiLayout.ByHeights(new[] { 600, 600, 600 }, 1200, 0, 0.5f).Tops);
	}
}
