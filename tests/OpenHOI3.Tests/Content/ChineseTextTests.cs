using System;
using System.IO;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Charsets;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// A game whose interface files declare the character set GB2312 is drawn as Chinese, against
/// <c>docs/mechanics/interface.md</c>, section 6, <i>Text of another character set</i>: the game holds every text a
/// character a byte, as the original does, and only what draws a text reads two bytes as one character. A text here is
/// written as the files hold it: a character a byte.
/// </summary>
public sealed class ChineseTextTests : IDisposable
{
	// The bytes of some Chinese characters in GBK, each byte a character as the readers hold a file.
	private const string Year = "Äê";             // U+5E74
	private const string Middle = "ÖÐ";           // U+4E2D
	private const string Writing = "ÎÄ";          // U+6587
	private const string Study = "Ñ§";            // U+5B66, its second byte the colour escape's
	private const string Sea = "º£";              // U+6D77, its second byte the counter escape's
	private const string Comma = "£¬";            // U+FF0C, its first byte the counter escape's

	private readonly string _root;

	public ChineseTextTests()
	{
		_root = Path.Combine(Path.GetTempPath(), "openhoi3-gbk-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(Path.Combine(_root, "localisation"));
		Directory.CreateDirectory(Path.Combine(_root, "interface"));
	}

	public void Dispose()
	{
		try
		{
			Directory.Delete(_root, recursive: true);
		}
		catch (IOException)
		{
		}
	}

	private void Write(string relative, string content)
	{
		File.WriteAllBytes(Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar)), Encoding.Latin1.GetBytes(content));
	}

	private void DeclareChinese()
	{
		Write("interface/core.gfx", "fonts = {\n\tfont = {\n\t\tname = \"FPS_Font\"\n\t\tfontname = \"NSimSun\"\n\t\theight = 14\n\t\tcharset = \"GB2312\"\n\t}\n}\n");
	}

	// ---- the walk, which is how a text is read to be drawn

	[Fact]
	public void TwoBytesThatAreAPairAreTheirCharacter()
	{
		Assert.Equal("GBK [年]", CGbkText.Decode("GBK [" + Year + "]"));
		Assert.Equal("中文", CGbkText.Decode(Middle + Writing));
	}

	[Fact]
	public void TheGamesOwnEscapesAreKeptAmongTheChinese()
	{
		// The colour's sign before its letter, and the sign that puts the colour back.
		Assert.Equal("§Y中文§!", CGbkText.Decode("§Y" + Middle + Writing + "§!"));
		// The counter's sign before its name.
		Assert.Equal("£infantry 中", CGbkText.Decode("£infantry " + Middle));
	}

	[Fact]
	public void AnEscapesByteInsideACharacterIsThatCharactersOwn()
	{
		Assert.Equal("学Y", CGbkText.Decode(Study + "Y"));
		Assert.Equal("海，中", CGbkText.Decode(Sea + Comma + Middle));
	}

	[Fact]
	public void AWesternTextNobodyTranslatedIsLeftAsItIs()
	{
		// An accented letter and the letter after it are a pair of GBK's too; with no pair of two high bytes it is not Chinese.
		foreach (string western in new[] { "Küstenflieger Gruppe 106", "Armée de Paris HQ", "Plain", "" })
		{
			Assert.Same(western, CGbkText.Decode(western));
		}
	}

	[Fact]
	public void ARareCharacterWhoseSecondByteIsALetterIsReadAmongChinese()
	{
		// U+9555 is E9 46: an e acute and an F, in a text that is Chinese for certain.
		Assert.Equal("中镕", CGbkText.Decode(Middle + "éF"));
	}

	[Fact]
	public void TheFourBytesAnEditorWroteAWesternLetterInAreThatLetter()
	{
		Assert.Equal("Zerstörer", CGbkText.Decode("Zerst\u00810\u008B2rer"));
	}

	[Fact]
	public void AByteThatBeginsNoPairStaysAsItWas()
	{
		// A multiplication sign before a figure, after a Chinese character.
		Assert.Equal("中 ×2", CGbkText.Decode(Middle + " ×2"));
		// A character already read is passed over.
		Assert.Equal("年中", CGbkText.Decode("年" + Middle));
	}

	[Fact]
	public void ATextReadOnceIsTheSameReadAgain()
	{
		// What a widget read is handed on to others that read it again: a name with its dot, a coloured word, a name left
		// in its own spelling with its letter in GBK's bytes.
		foreach (string bytes in new[] { "°²ÄÝ¡¤¸¥À¼¿Ë", "§Y" + Middle + Writing + "§!", "SS-Kradsch¨¹tzen-Abt. 1930ÐÍ", "Küstenflieger" })
		{
			string once = CGbkText.Decode(bytes);
			Assert.Equal(once, CGbkText.Decode(once));
		}
		Assert.Equal("安妮·弗兰克", CGbkText.Decode("°²ÄÝ¡¤¸¥À¼¿Ë"));
	}

	// ---- who declares it

	[Fact]
	public void AFontEntrysCharsetSaysTheGameIsChinese()
	{
		Assert.Equal(ECharset.ChineseSimplified, CCharset.Named("GB2312"));
		Assert.Equal(ECharset.Western, CCharset.Named("ANSI"));
		Assert.Equal(ECharset.Western, CCharset.Named(""));

		ClausewitzNode chinese = ClausewitzParser.Parse("fonts = { font = { name = \"a\" charset = \"ANSI\" } font = { name = \"b\" charset = \"GB2312\" } }");
		Assert.Equal(ECharset.ChineseSimplified, CCharset.Of(chinese));
		ClausewitzNode western = ClausewitzParser.Parse("fonts = { font = { name = \"a\" charset = \"ANSI\" } }\nbitmapfonts = { bitmapfont = { name = \"c\" } }");
		Assert.Equal(ECharset.Western, CCharset.Of(western));
	}

	// ---- what the game holds

	[Fact]
	public void ADeclaredGamesTablesAreHeldAsTheirBytesAsAnyGamesAre()
	{
		DeclareChinese();
		Write("localisation/00_test.csv",
			"FE_EXIT;GBK [" + Year + "];;;;;;;;;;;;;x\n"
			+ "DIVISION_NAME;µÚ$NUM$$TYPE$Ê¦;;;;;;;;;;;;;x\n"
			+ "WESTERN;Küstenflieger;;;;;;;;;;;;;x\n");

		Assert.Equal(ECharset.ChineseSimplified, CCharset.Of(CDirectorySettings.At(_root)));
		CLocalisation localisation = CLocalisation.Load(CDirectorySettings.At(_root), warn: _ => { });

		// A character a byte: what a unit is named from, a save is written with and a script is handed.
		Assert.Equal("GBK [" + Year + "]", localisation.Localise("FE_EXIT"));
		Assert.Equal("µÚ$NUM$$TYPE$Ê¦", localisation.Localise("DIVISION_NAME"));
		Assert.Equal("Küstenflieger", localisation.Localise("WESTERN"));
		// And read to be drawn.
		Assert.Equal("GBK [年]", CGbkText.Decode(localisation.Localise("FE_EXIT")));
		Assert.Equal("第1步兵师", CGbkText.Decode(localisation.Localise("DIVISION_NAME").Replace("$NUM$", "1").Replace("$TYPE$", "²½±ø")));
	}

	[Fact]
	public void WhatWouldChangeATextsFirstLettersCaseLeavesAPairAlone()
	{
		// 年 is C4 EA: lowered, its first byte would be E4 and the pair another character.
		Assert.True(CWideText.BeginsWithPair(Year + " 1936"));
		Assert.False(CWideText.BeginsWithPair("Ägypten"));
		Assert.False(CWideText.BeginsWithPair("Plain"));
		Assert.False(CWideText.BeginsWithPair(""));
	}

	// ---- a font's descriptor

	[Fact]
	public void AChineseDescriptorNamesItsTypefaceInChineseAndGivesItsCharactersWidth()
	{
		CFontDescriptor descriptor = CFontDescriptor.Parse(
			"info face=\"ËÎÌå\" size=14 bold=0 italic=0 charset=\"GB2312\" stretchH=100\n"
			+ "common lineHeight=16 base=14 scaleW=1024 scaleH=2048 pages=1\n"
			+ "char id=49 x=0 y=0 width=6 height=14 xoffset=0 yoffset=0 xadvance=6 page=0\n"
			+ "char id=72 x=0 y=0 width=7 height=14 xoffset=0 yoffset=0 xadvance=7 page=0\n"
			+ "char id=41889 x=0 y=0 width=6 height=14 xoffset=0 yoffset=0 xadvance=6 page=0\n"
			+ "char id=50410 x=0 y=0 width=13 height=14 xoffset=0 yoffset=0 xadvance=13 page=0\n"
			+ "char id=54992 x=0 y=0 width=13 height=14 xoffset=0 yoffset=0 xadvance=13 page=0\n");

		Assert.Equal(ECharset.ChineseSimplified, descriptor.Charset);
		Assert.Equal("宋体", descriptor.Face);
		Assert.Equal(13, descriptor.WideAdvance);
		// Each character where the font puts it: a figure by its number, a Chinese character by its two bytes (年 is
		// C4 EA, 50410), one the font has not got nought.
		Assert.Equal(6, descriptor.WrittenAdvance('1'));
		Assert.Equal(13, descriptor.WrittenAdvance('年'));
		Assert.Equal(0, descriptor.WrittenAdvance('德'));
	}

	[Fact]
	public void AChineseDescriptorFindsASignBelowTheIdeographsByItsTwoBytes()
	{
		// · is A1 A4, 41380; — is A1 AA, 41386. Neither is a square: each is the font's own glyph.
		CFontDescriptor descriptor = CFontDescriptor.Parse(
			"info face=\"SimSun\" size=14 bold=0 italic=0 charset=\"GB2312\"\ncommon lineHeight=16 base=14\n"
			+ "char id=41380 x=0 y=0 width=4 height=3 xoffset=4 yoffset=6 xadvance=13 page=0\n"
			+ "char id=50410 x=0 y=0 width=13 height=14 xoffset=0 yoffset=0 xadvance=13 page=0\n");

		Assert.False(descriptor.IsStandIn('·'));
		Assert.Equal(new CFontGlyph(4, 3, 4, 6, 13), descriptor.Glyph('·'));
		Assert.Equal(13, descriptor.Advance('·'));
		// The ideographs are the square they always were, and a sign the font lacks is one too.
		Assert.True(descriptor.IsStandIn('年'));
		Assert.True(descriptor.IsStandIn('—'));
		Assert.Equal(13, descriptor.Advance('—'));
		// A byte of a held text below 0x80 is its own number.
		Assert.False(descriptor.IsStandIn('A'));
	}

	[Fact]
	public void AWesternDescriptorGivenAStandInFindsADashOrAQuoteByItsByte()
	{
		// A Western map font in a Chinese game: its glyphs numbered by Windows-1252's bytes, 151 the em dash, 147 the
		// opening curly quote.
		CFontDescriptor descriptor = CFontDescriptor.Parse(
			"info face=\"Arial\" size=14 bold=0 italic=0 charset=\"ANSI\"\ncommon lineHeight=16 base=13\n"
			+ "char id=72 x=0 y=0 width=9 height=10 xoffset=0 yoffset=3 xadvance=10 page=0\n"
			+ "char id=147 x=0 y=0 width=4 height=4 xoffset=0 yoffset=2 xadvance=5 page=0\n"
			+ "char id=151 x=0 y=0 width=12 height=1 xoffset=0 yoffset=7 xadvance=12 page=0\n");
		descriptor.WideStandIn = 13;

		Assert.False(descriptor.IsStandIn('—'));
		Assert.Equal(12, descriptor.Advance('—'));
		Assert.Equal(5, descriptor.Advance('“'));
		// The same byte as the text holds it is the same glyph.
		Assert.Equal(12, descriptor.Advance('\u0097'));
		// A Chinese character, and a Greek letter the font has no glyph for, are given the square.
		Assert.True(descriptor.IsStandIn('中'));
		Assert.True(descriptor.IsStandIn('α'));
		Assert.Equal(13, descriptor.Advance('α'));
		// A character of a held text's own range is never a square, glyph or none.
		Assert.False(descriptor.IsStandIn('é'));
		Assert.Null(descriptor.Glyph('é'));
	}

	[Fact]
	public void AWesternDescriptorWithNoStandInIsAsItWasForEveryCharacter()
	{
		CFontDescriptor descriptor = CFontDescriptor.Parse(
			"info face=\"Arial\" size=14 bold=0 italic=0 charset=\"ANSI\"\ncommon lineHeight=16 base=13\n"
			+ "char id=151 x=0 y=0 width=12 height=1 xoffset=0 yoffset=7 xadvance=12 page=0\n");

		Assert.False(descriptor.IsStandIn('中'));
		Assert.Null(descriptor.Glyph('中'));
		Assert.Equal(12, descriptor.Advance('\u0097'));
	}

	[Fact]
	public void GbksOwnSectionSignIsDrawnAsTheSignAndIsNoEscape()
	{
		// § in GBK is A1 EC: read among Chinese it is the sign that is never an escape, the 1 after it a figure.
		string decoded = CGbkText.Decode(Middle + "¡ì1" + Writing);
		Assert.Equal("中" + CGbkText.DrawnSection + "1文", decoded);
		Assert.Equal(decoded, CColouredText.Strip(decoded));
		Assert.Equal("中§1文", CWindows1252.ToDisplay(decoded));
		Assert.Equal(0xA1EC, CGbkText.Code(CGbkText.DrawnSection));
		// The game's own escape, its sign a byte of its own before a letter, is the escape still.
		Assert.Equal("§Y中", CGbkText.Decode("§Y" + Middle));
	}

	[Fact]
	public void AHeldBytesWindows1252CharacterBothWays()
	{
		Assert.Equal('“', CHeldByte.Unicode('\u0093'));
		Assert.Equal('—', CHeldByte.Unicode('\u0097'));
		Assert.Equal('é', CHeldByte.Unicode('é'));
		// 0x81 has no character in Windows-1252 and stays the byte.
		Assert.Equal('\u0081', CHeldByte.Unicode('\u0081'));
		Assert.Equal(0x93, CHeldByte.Byte('“'));
		Assert.Equal(0xE9, CHeldByte.Byte('é'));
		Assert.Equal(-1, CHeldByte.Byte('α'));
		Assert.Equal(-1, CHeldByte.Byte('中'));
	}

	[Fact]
	public void AWesternDescriptorIsAsItWas()
	{
		CFontDescriptor descriptor = CFontDescriptor.Parse(
			"info face=\"Arial\" size=14 bold=0 italic=0 charset=\"ANSI\"\ncommon lineHeight=16 base=13\n"
			+ "char id=72 x=0 y=0 width=9 height=10 xoffset=0 yoffset=3 xadvance=10 page=0\n");

		Assert.Equal(ECharset.Western, descriptor.Charset);
		Assert.Equal("Arial", descriptor.Face);
		Assert.Equal(0, descriptor.WideAdvance);
	}
}
