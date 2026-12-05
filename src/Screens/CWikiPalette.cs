using System;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The Wiki's colours in one of its four looks (<c>docs/mechanics/wiki.md</c>, section 5, <i>Themes</i>): what the
/// window's own controls are drawn in - the bar, the tabs, the menu and its popups, the frame - and what its pages are.
/// <b>Classic</b> is the window as it was first drawn: its controls in the library's style, as the mod windows have it,
/// and its pages on that style's background in the Wiki's own amber, link blue and olive grey - nothing pushed for them,
/// so a figure left null here is the style's. <b>Dark</b> and <b>Light</b> are a browser's window in its dark and light
/// colours round an encyclopedia's page in its own; <b>Army</b> is the same window and page in the mod windows'
/// army_green olives, khaki and amber. The window reads every colour of a page from here, never a literal, so that one
/// look is one place.
/// </summary>
public sealed record CWikiPalette
{
	/// <summary>The look's name, as <c>wiki_theme</c> holds it.</summary>
	public required string Name { get; init; }

	/// <summary>Whether the window's controls are drawn as a browser's - round icon buttons, an address pill - else as the library draws them.</summary>
	public required bool Browser { get; init; }

	// ---- The window's controls (a Browser look's) ---------------------------------------------------------------------

	/// <summary>The window's background, its title and the tab shown.</summary>
	public required Vec4 Window { get; init; }

	/// <summary>The bar's and the tabs' strip.</summary>
	public required Vec4 Bar { get; init; }

	/// <summary>The controls' words and icons; muted, as a hint's; and where they cannot be pressed.</summary>
	public required Vec4 Ink { get; init; }
	public required Vec4 InkMuted { get; init; }
	public required Vec4 InkDisabled { get; init; }

	/// <summary>A field's and a button's ground on the bar: the address box's pill and the find bar's box.</summary>
	public required Vec4 Box { get; init; }

	/// <summary>The address box's pill under the pointer.</summary>
	public required Vec4 BoxHover { get; init; }

	/// <summary>A field's ground on a popup's surface: the new article's name.</summary>
	public required Vec4 Field { get; init; }

	/// <summary>A menu's and a popup's surface.</summary>
	public required Vec4 Menu { get; init; }

	/// <summary>The layer under the pointer, and pressed.</summary>
	public required Vec4 Hover { get; init; }
	public required Vec4 Pressed { get; init; }

	/// <summary>The frame's edge and a menu's dividers.</summary>
	public required Vec4 Outline { get; init; }

	/// <summary>The one accent: a switch on, the address box typed into, the tab of a page's own shown.</summary>
	public required Vec4 Accent { get; init; }

	/// <summary>How dark a menu's shadow is, against the dark look's.</summary>
	public required float Shadow { get; init; }

	// ---- The pages ----------------------------------------------------------------------------------------------------

	/// <summary>The page's background; null for the style's window background (Classic).</summary>
	public Vec4? Page { get; init; }

	/// <summary>The page's words; null for the style's.</summary>
	public Vec4? Text { get; init; }

	/// <summary>Muted words: a page's kind, a source line, a note, a count.</summary>
	public required Vec4 Muted { get; init; }

	/// <summary>A link, a "[?]" and what opens or shows more.</summary>
	public required Vec4 Link { get; init; }

	/// <summary>Markup of the player's notes that could not be read, shown as typed (wiki.md, section 8.1): a red link's colour.</summary>
	public required Vec4 Broken { get; init; }

	/// <summary>The headings drawn in a colour of their own: a box's, an infobox's title and bands, a fold's, a gallery box's, a table's total.</summary>
	public required Vec4 Heading { get; init; }

	/// <summary>The strip under a box's heading and a gallery box's name.</summary>
	public required Vec4 Band { get; init; }

	/// <summary>Whether a line is drawn under the strip, in the borders' colour.</summary>
	public bool BandRule { get; init; }

	/// <summary>
	/// A front page's box of the blue kind - the news, this day, every box but the featured ones - and of the green kind
	/// (<see cref="OpenHOI3.Interface.Wiki.CWikiSection.Featured"/>): each a tinted body, its own edge, a header band of its
	/// hue and the header's words. Null for a box in <see cref="BoxGround"/> under <see cref="Band"/> (Classic).
	/// </summary>
	public CBoxLook? FrontBox { get; init; }
	public CBoxLook? FeaturedBox { get; init; }

	/// <summary>A front page's box's colours: its body, its edge and the rule under its band, the band, the band's words.</summary>
	public sealed record CBoxLook(Vec4 Ground, Vec4 Border, Vec4 Band, Vec4 Ink);

	/// <summary>
	/// Whether the infobox's title and its bands are drawn on the <see cref="Band"/>, over the box's lighter body, and a
	/// fold's label and a subheading are bold: Light and Dark, whose headings' ink is near the text's, and Army, drawn as
	/// they are. Classic tells them apart by its amber alone.
	/// </summary>
	public bool HeaderBands { get; init; }

	/// <summary>A mark: a fold's triangle, the spinner, the law in force, the tab of a note's page shown, the kind of a page of notes.</summary>
	public required Vec4 Mark { get; init; }

	/// <summary>A warning: a preview not saved, a name that cannot be taken.</summary>
	public required Vec4 Warning { get; init; }

	/// <summary>A box's ground: a front page's box, the infobox, the contents, a gallery's box.</summary>
	public required Vec4 BoxGround { get; init; }

	/// <summary>
	/// The borders, the rules under headings and the edges of maps and cards; null for the style's border and, for a
	/// rule or an edge, white faded to the share the window asks (Classic).
	/// </summary>
	public Vec4? Border { get; init; }

	/// <summary>A table's header row; a table's alternate rows; and a total row's ground, in place of its stripe - a shade in Classic.</summary>
	public Vec4? TableHeader { get; init; }
	public Vec4? Stripe { get; init; }
	public required Vec4 Total { get; init; }

	/// <summary>A tooltip's and a page preview's ground; null for the style's.</summary>
	public Vec4? Popup { get; init; }

	/// <summary>A button on a page, under the pointer and pressed; a field's ground, a slider's and a box to tick.</summary>
	public Vec4? Control { get; init; }
	public Vec4? ControlHover { get; init; }
	public Vec4? ControlPressed { get; init; }
	public Vec4? PageField { get; init; }

	/// <summary>A map's place while its picture is drawn.</summary>
	public required Vec4 MapWait { get; init; }

	/// <summary>A thin edge round a flag, so that a white one shows on a white page; null for none.</summary>
	public Vec4? FlagEdge { get; init; }

	/// <summary>Whether the page is light: a chart's grid, shades and calendar steps are drawn dark on it.</summary>
	public bool LightPage { get; init; }

	/// <summary>Whether the page's colours are pushed over the style's: Light, Dark and Army.</summary>
	public bool OwnPage => Page is not null;

	// ---- The four looks -----------------------------------------------------------------------------------------------

	private static Vec4 Hex(uint rgb, float alpha = 1f) =>
		new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

	private static readonly Vec4 Amber = new(0.886f, 0.635f, 0.149f, 1f);

	/// <summary>
	/// Dark: the window in a dark browser's neutral greys with one light blue accent, and the page in the encyclopedia's
	/// own dark colours - #101418 under #eaecf0, links #88a3e8, boxes #1b1d21 under #27292d bands, edged #54595d, and
	/// the main page's boxes in its dark green and blue.
	/// </summary>
	public static readonly CWikiPalette Dark = new()
	{
		Name = "dark",
		Browser = true,
		Window = Hex(0x202124),
		Bar = Hex(0x35363a),
		Ink = Hex(0xe8eaed),
		InkMuted = Hex(0x9aa0a6),
		InkDisabled = Hex(0x5f6368),
		Box = Hex(0x202124),
		BoxHover = Hex(0x292a2d),
		Field = Hex(0x202124),
		Menu = Hex(0x292a2d),
		Hover = Hex(0x3c4043),
		Pressed = Hex(0x4a4d51),
		Outline = Hex(0x3c4043),
		Accent = Hex(0x8ab4f8),
		Shadow = 1f,
		Page = Hex(0x101418),
		Text = Hex(0xeaecf0),
		Muted = Hex(0xa2a9b1),
		Link = Hex(0x88a3e8),
		Broken = Hex(0xfd7865),
		Heading = Hex(0xf8f9fa),
		Band = Hex(0x27292d),
		BandRule = true,
		FrontBox = new(Hex(0x141a22), Hex(0x3e4a5a), Hex(0x1f2d40), Hex(0xeaecf0)),
		FeaturedBox = new(Hex(0x14201a), Hex(0x3e5a4c), Hex(0x1f3a2d), Hex(0xeaecf0)),
		HeaderBands = true,
		Mark = Hex(0x88a3e8),
		Warning = Hex(0xe5b25d),
		BoxGround = Hex(0x1b1d21),
		Border = Hex(0x54595d),
		TableHeader = Hex(0x27292d),
		Stripe = Hex(0xffffff, 0.035f),
		Total = Hex(0x27292d),
		Popup = Hex(0x27292d),
		Control = Hex(0x27292d),
		ControlHover = Hex(0x404244),
		ControlPressed = Hex(0x54595d),
		PageField = Hex(0x101418),
		MapWait = Hex(0x27292d),
	};

	/// <summary>
	/// Light: the window in a light browser's - a light grey strip, white for the tab shown and the fields, a blue accent -
	/// and the page in the encyclopedia's light colours: #202122 on white, links #3366cc, boxes #f8f9fa under #eaecf0
	/// bands, edged #a2a9b1, and the main page's boxes in its green and blue.
	/// </summary>
	public static readonly CWikiPalette Light = new()
	{
		Name = "light",
		Browser = true,
		Window = Hex(0xffffff),
		Bar = Hex(0xf1f3f4),
		Ink = Hex(0x202124),
		InkMuted = Hex(0x5f6368),
		InkDisabled = Hex(0xbdc1c6),
		// White on the strip: the strip's own grey would not show the pill at all.
		Box = Hex(0xffffff),
		BoxHover = Hex(0xf8f9fa),
		Field = Hex(0xf1f3f4),
		Menu = Hex(0xffffff),
		Hover = Hex(0xe8eaed),
		Pressed = Hex(0xdadce0),
		Outline = Hex(0xdadce0),
		Accent = Hex(0x1a73e8),
		Shadow = 0.5f,
		Page = Hex(0xffffff),
		Text = Hex(0x202122),
		Muted = Hex(0x54595d),
		Link = Hex(0x3366cc),
		Broken = Hex(0xd73333),
		Heading = Hex(0x101418),
		Band = Hex(0xeaecf0),
		BandRule = true,
		FrontBox = new(Hex(0xf5faff), Hex(0xa3b0bf), Hex(0xcedff2), Hex(0x202122)),
		FeaturedBox = new(Hex(0xf5fffa), Hex(0xa3bfb1), Hex(0xcef2e0), Hex(0x202122)),
		HeaderBands = true,
		Mark = Hex(0x3366cc),
		Warning = Hex(0x886425),
		BoxGround = Hex(0xf8f9fa),
		Border = Hex(0xa2a9b1),
		TableHeader = Hex(0xeaecf0),
		Stripe = Hex(0xf8f9fa),
		Total = Hex(0xeaecf0),
		Popup = Hex(0xffffff),
		Control = Hex(0xeaecf0),
		ControlHover = Hex(0xdadde3),
		ControlPressed = Hex(0xc8ccd1),
		PageField = Hex(0xffffff),
		MapWait = Hex(0xeaecf0),
		FlagEdge = Hex(0xc8ccd1),
		LightPage = true,
	};

	/// <summary>
	/// Classic: the window and its pages as first drawn - the library's style, the Wiki's amber, link blue (0.60, 0.76, 1)
	/// and olive grey (0.62, 0.64, 0.52), its boxes white at 4 per cent. The controls' figures are the dark look's and unused.
	/// </summary>
	public static readonly CWikiPalette Classic = Dark with
	{
		Name = "classic",
		Browser = false,
		Page = null,
		Text = null,
		Muted = new Vec4(0.62f, 0.64f, 0.52f, 1f),
		Link = new Vec4(0.60f, 0.76f, 1f, 1f),
		Broken = new Vec4(1f, 0.42f, 0.38f, 1f),
		Heading = Amber,
		Band = Amber with { W = 0.16f },
		BandRule = false,
		FrontBox = null,
		FeaturedBox = null,
		HeaderBands = false,
		Mark = Amber,
		Warning = Amber,
		BoxGround = new Vec4(1f, 1f, 1f, 0.04f),
		Border = null,
		TableHeader = null,
		Stripe = null,
		Total = new Vec4(1f, 1f, 1f, 0.07f),
		Popup = null,
		Control = null,
		ControlHover = null,
		ControlPressed = null,
		PageField = null,
		MapWait = new Vec4(0.12f, 0.13f, 0.16f, 1f),
		FlagEdge = null,
		LightPage = false,
	};

	/// <summary>
	/// Army: the window and its pages in the mod windows' army_green colours (<see cref="CModWindows"/>), drawn as Light
	/// and Dark are - the window's back #1e2216 under khaki #e2dec4, the strip between its panel and frame olives, hover
	/// and press the frame #3a4228 and olive #58643a, edges the border olive #606842, one amber accent #e2a226 - round a
	/// page on that back: amber headings, links a muted sky blue #9cc3e6 (8.8:1 on the page), boxes the frame olive under
	/// bands a step stronger, and the main page's boxes in a cool olive and, the featured, a warm olive-brown.
	/// </summary>
	public static readonly CWikiPalette Army = new()
	{
		Name = "army",
		Browser = true,
		Window = Hex(0x262c1c),
		Bar = Hex(0x303722),
		Ink = Hex(0xe2dec4),
		InkMuted = Hex(0x8c8e70),
		InkDisabled = Hex(0x62644c),
		// The back's darker olive on the strip, so that the pill shows.
		Box = Hex(0x1e2216),
		BoxHover = Hex(0x222618),
		Field = Hex(0x1e2216),
		Menu = Hex(0x262c1c),
		Hover = Hex(0x3a4228),
		Pressed = Hex(0x58643a),
		Outline = Hex(0x606842),
		Accent = Amber,
		Shadow = 1f,
		Page = Hex(0x1e2216),
		Text = Hex(0xe2dec4),
		// Lighter than the controls' muted khaki, to read in a box as well as on the page.
		Muted = Hex(0xa4a688),
		Link = Hex(0x9cc3e6),
		Broken = Hex(0xf0876e),
		Heading = Amber,
		Band = Hex(0x4c5634),
		BandRule = true,
		FrontBox = new(Hex(0x2f3a2c), Hex(0x5a6a52), Hex(0x3f4d3a), Hex(0xe2dec4)),
		FeaturedBox = new(Hex(0x3a3420), Hex(0x75663c), Hex(0x52482a), Hex(0xe2dec4)),
		HeaderBands = true,
		Mark = Amber,
		Warning = Hex(0xf08a4b),
		BoxGround = Hex(0x3a4228),
		Border = Hex(0x606842),
		TableHeader = Hex(0x3a4228),
		Stripe = Hex(0x58643a, 0.3f),
		Total = Hex(0x3a4228),
		Popup = Hex(0x303722),
		Control = Hex(0x3a4228),
		ControlHover = Hex(0x4c5634),
		ControlPressed = Hex(0x58643a),
		PageField = Hex(0x1e2216),
		MapWait = Hex(0x3a4228),
	};

	/// <summary>The four, in the menu's order.</summary>
	public static readonly CWikiPalette[] All = { Classic, Light, Dark, Army };

	/// <summary>The look of a name, as <c>wiki_theme</c> holds it; the dark one for any other.</summary>
	public static CWikiPalette Named(string name) => Array.Find(All, look => look.Name == name) ?? Dark;

	/// <summary>
	/// A rule's colour at the share of white the Classic look draws it with: in the others the borders' colour, solid for
	/// a heading's rule (0.35) and fainter in proportion for a fainter one.
	/// </summary>
	public Vec4 RuleInk(float alpha) => Border is { } line ? line with { W = Math.Min(1f, alpha / 0.35f) } : new Vec4(1f, 1f, 1f, alpha);

	/// <summary>An edge round a map, a legend's swatch or a card: the borders' colour, or white at the share given (Classic).</summary>
	public Vec4 EdgeInk(float alpha) => Border ?? new Vec4(1f, 1f, 1f, alpha);
}
