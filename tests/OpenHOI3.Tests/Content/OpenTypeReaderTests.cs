using System;
using System.IO;
using OpenHOI3.Content.Gui;
using OpenHOI3.Tests.Docs;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// A typeface file's metrics as the interface language's check measures with them (<c>COpenTypeReader</c>;
/// <c>docs/uicheck.md</c>, section 4): a file written byte by byte, and the repository's own shipped typefaces against the
/// widths HarfBuzz shapes them to - the shaper Godot's text is laid out by - for texts with no ligature in them.
/// </summary>
public class OpenTypeReaderTests
{
	[Fact]
	public void The_em_the_line_the_advances_and_the_characters_are_read_and_a_glyph_past_hmtx_takes_its_last_advance()
	{
		COpenTypeFace face = COpenTypeReader.Read(COpenTypeFixture.Font(gpos: false));
		Assert.Equal(1000, face.UnitsPerEm);
		Assert.Equal(800, face.Ascender);
		Assert.Equal(-200, face.Descender);
		Assert.Equal(1.0, face.LineHeight);
		Assert.Equal(4, face.GlyphCount);
		Assert.Equal(COpenTypeFixture.A, face.Glyph('A'));
		Assert.Equal(COpenTypeFixture.V, face.Glyph('V'));
		Assert.Equal(COpenTypeFixture.O, face.Glyph('o'));          // by its range offset into the glyph array
		Assert.Equal(0, face.Glyph('x'));                           // none: the missing glyph
		Assert.False(face.Has('x'));
		Assert.Equal(600, face.AdvanceOf('A'));
		Assert.Equal(700, face.AdvanceOf('o'));                     // past the three metrics, the last one's
		Assert.Equal(500, face.AdvanceOf('x'));
	}

	[Fact]
	public void The_old_kern_table_is_read_where_there_is_no_GPOS()
	{
		COpenTypeFace face = COpenTypeReader.Read(COpenTypeFixture.Font(gpos: false));
		Assert.Equal(EOpenTypeKerning.Kern, face.Kerning);
		Assert.Equal(-80, face.Pair(COpenTypeFixture.A, COpenTypeFixture.V));
		Assert.Equal(0, face.Pair(COpenTypeFixture.V, COpenTypeFixture.A));
		Assert.Equal((600 + 700 - 80) * 20 / 1000.0, face.Width("AV", 20), 9);
	}

	[Fact]
	public void Under_GPOS_the_kern_features_pairs_by_glyphs_and_by_classes_apply_inside_an_extension_and_the_kern_table_is_not_read()
	{
		COpenTypeFace face = COpenTypeReader.Read(COpenTypeFixture.Font(gpos: true));
		Assert.Equal(EOpenTypeKerning.Gpos, face.Kerning);
		Assert.Equal(2, face.Lookups.Count);
		Assert.Equal(-50, face.Pair(COpenTypeFixture.A, COpenTypeFixture.V));    // by glyphs; the kern table's -80 not read
		Assert.Equal(-30, face.Pair(COpenTypeFixture.V, COpenTypeFixture.O));    // by classes, both glyphs' advances
		Assert.Equal(0, face.Pair(COpenTypeFixture.V, COpenTypeFixture.A));      // covered, class 0 against class 0
		Assert.Equal(600 + 700 + 700 - 50 - 30, face.Width("AVo", 1000), 9);
	}

	[Fact]
	public void What_is_not_a_typeface_or_ends_too_soon_is_refused_with_the_reason()
	{
		Assert.Contains("too short", Assert.Throws<FormatException>(() => COpenTypeReader.Read(new byte[4])).Message);
		Assert.Contains("WOFF", Assert.Throws<FormatException>(() => COpenTypeReader.Read("wOFF\0\0\0\0\0\0\0\0"u8.ToArray())).Message);
		byte[] cut = COpenTypeFixture.Font(gpos: true)[..200];
		Assert.Contains("past the end", Assert.Throws<FormatException>(() => COpenTypeReader.Read(cut)).Message);
		string? said = null;
		Assert.Null(COpenTypeReader.Load(Path.Combine(Path.GetTempPath(), "no such typeface " + Guid.NewGuid() + ".ttf"), problem => said = problem));
		Assert.Contains("could not be read", said);
	}

	/// <summary>Widths in the typeface's units HarfBuzz 15.1 shaped, with its default features, for texts with no ligature.</summary>
	[Theory]
	[InlineData("LiberationSans-Regular.ttf", "AVATAR WAVE Today", 21055, 19955)]
	[InlineData("LiberationSans-Regular.ttf", "Production", 9791, 9791)]
	[InlineData("FiraSans-Regular.ttf", "AVATAR WAVE Today", 9152, 8940)]
	[InlineData("FiraSans-Regular.ttf", "To War: Yugoslavia, Tokyo, Kyoto", 14794, 14537)]
	[InlineData("BarlowCondensed-SemiBold.ttf", "To War: Yugoslavia, Tokyo, Kyoto", 11776, 11553)]
	[InlineData("EBGaramond-Variable.ttf", "AVATAR WAVE Today", 9883, 9048)]
	public void A_shipped_typeface_measures_as_HarfBuzz_shapes_it_where_no_ligature_is_formed(string file, string text, int advances, int shaped)
	{
		COpenTypeFace face = COpenTypeReader.Read(File.ReadAllBytes(CRepositoryFiles.PathOf("fonts/" + file)));
		long sum = 0;
		foreach (char c in text)
		{
			sum += face.AdvanceOf(c);
		}
		Assert.Equal(advances, sum);
		Assert.Equal(shaped, face.Width(text, face.UnitsPerEm), 6);
	}

	[Fact]
	public void Liberation_Sans_is_read_with_the_metrics_it_was_drawn_to_and_its_kerning_from_GPOS()
	{
		COpenTypeFace face = COpenTypeReader.Read(File.ReadAllBytes(CRepositoryFiles.PathOf("fonts/LiberationSans-Regular.ttf")));
		Assert.Equal(2048, face.UnitsPerEm);
		Assert.Equal(1854, face.Ascender);
		Assert.Equal(-434, face.Descender);
		Assert.Equal(1366, face.AdvanceOf('A'));                    // Arial's, whose widths it was drawn to
		Assert.Equal(EOpenTypeKerning.Gpos, face.Kerning);
		Assert.True(face.Pair(face.Glyph('A'), face.Glyph('V')) < 0);
	}
}
