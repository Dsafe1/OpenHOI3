using System;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The colours a saved page is written in (<c>docs/mechanics/wiki.md</c>, section 5, <i>Saving a page</i>): each a CSS
/// colour, given once in the page's style as a custom property that the rest of the style and its charts read, so that a
/// page saved looks as the window's look drew it. The window makes them from its look (<c>CWikiPalette</c>); with none
/// given a page is written in <see cref="Encyclopedia"/>, the light encyclopedia's colours it was first written in.
/// </summary>
public sealed record CWikiHtmlColours
{
	/// <summary>The look's name, as <c>wiki_theme</c> holds it; "encyclopedia" for the colours a page had before looks.</summary>
	public required string Name { get; init; }

	/// <summary>Whether the page is light: the browser's own controls and scrollbars are drawn light, else dark.</summary>
	public required bool Light { get; init; }

	/// <summary>Round the page: the window's strip, the browser's background beside a page narrower than it.</summary>
	public required string Surround { get; init; }

	/// <summary>The page's ground, its words, and muted words twice - a kind, a source, a caption; a count, a date at the foot.</summary>
	public required string Page { get; init; }
	public required string Text { get; init; }
	public required string Muted { get; init; }
	public required string Quiet { get; init; }

	/// <summary>A link and a "[?]"; markup of the notes that could not be read; a fold's mark.</summary>
	public required string Link { get; init; }
	public required string Broken { get; init; }
	public required string Mark { get; init; }

	/// <summary>The headings drawn in a colour of their own: the infobox's title, bands and labels, a fold's, a subheading, a gallery box's name, a table's total.</summary>
	public required string Heading { get; init; }

	/// <summary>The borders and the rules under headings; a fainter rule; the edge round a flag or a portrait.</summary>
	public required string Border { get; init; }
	public required string Faint { get; init; }
	public required string FlagEdge { get; init; }

	/// <summary>A box's ground - the infobox, the contents, a table, a gallery's box, the categories - and the band under a box's heading.</summary>
	public required string BoxGround { get; init; }
	public required string Band { get; init; }

	/// <summary>The infobox's title's ground: the band where the look draws it on one, else none.</summary>
	public required string TitleBand { get; init; }

	/// <summary>A table's header row, its total row and its alternate rows.</summary>
	public required string TableHeader { get; init; }
	public required string Total { get; init; }
	public required string Stripe { get; init; }

	/// <summary>A front page's box, and its featured kind: body, edge, header band, header words.</summary>
	public required (string Ground, string Edge, string Band, string Ink) Front { get; init; }
	public required (string Ground, string Edge, string Band, string Ink) Featured { get; init; }

	/// <summary>The ground of the player's notes' box.</summary>
	public required string Talk { get; init; }

	/// <summary>A chart's gridlines, its base lines, a shade's colour and how strong a shade of strength one is.</summary>
	public required string Grid { get; init; }
	public required string Base { get; init; }
	public required string Shade { get; init; }
	public required double ShadeStrength { get; init; }

	/// <summary>A chart's sides' colours, in the charts' order, and a calendar's five steps from nothing to most.</summary>
	public required string[] Sides { get; init; }
	public required string[] Levels { get; init; }

	/// <summary>
	/// The slight tints laid over an order of battle's boxes (<see cref="Charts.EWikiUnitTint"/>): a headquarters', a land
	/// unit's, a fleet's and an air wing's, each a faint wash over the box's ground.
	/// </summary>
	public string[] Tints { get; init; } = TintsOnLight;

	/// <summary>The tints on a light page, the window's hues at 18 per cent: warm gold, green, blue and sky.</summary>
	public static readonly string[] TintsOnLight = { "rgba(201,160,60,0.18)", "rgba(96,150,64,0.18)", "rgba(61,111,182,0.18)", "rgba(56,170,200,0.18)" };

	/// <summary>The sides' colours on a light page: the window's red, blue, green and amber, darker.</summary>
	public static readonly string[] SidesOnLight = { "#d33a2c", "#3366cc", "#2f9e44", "#d99b0b" };

	/// <summary>A calendar's steps on a light page: grey, then blues deepening.</summary>
	public static readonly string[] LevelsOnLight = { "#eaecf0", "#c5d3ee", "#8aa6dc", "#4a6fbf", "#203f8a" };

	/// <summary>The sides' colours as the window paints them in every look (<c>CWikiChartPainter</c>): red, blue, green and amber.</summary>
	public static readonly string[] WindowSides = { "#f27366", "#80b3f2", "#8cd973", "#f2c252" };

	/// <summary>A calendar's steps as the window paints them on a dark page: a faint square, then blues brightening.</summary>
	public static readonly string[] WindowLevelsOnDark = { "rgba(255,255,255,0.07)", "#334d80", "#426bb8", "#6394e6", "#a8ccff" };

	/// <summary>The same on a light page: a faint grey square, then blues deepening.</summary>
	public static readonly string[] WindowLevelsOnLight = { "rgba(0,0,0,0.06)", "#c7d9f5", "#8fb0eb", "#5480d6", "#294fa8" };

	/// <summary>
	/// The light encyclopedia's colours a saved page was written in before it took the window's look: a white page on a
	/// light grey, #202122 words, links #3366cc, boxes #f8f9fa edged #a2a9b1 under a tan band. What a page is written in
	/// with no look given - the savegame tool's.
	/// </summary>
	public static readonly CWikiHtmlColours Encyclopedia = new()
	{
		Name = "encyclopedia",
		Light = true,
		Surround = "#f6f6f6",
		Page = "#ffffff",
		Text = "#202122",
		Muted = "#54595d",
		Quiet = "#72777d",
		Link = "#3366cc",
		Broken = "#d73333",
		Mark = "#3366cc",
		Heading = "#202122",
		Border = "#a2a9b1",
		Faint = "#eaecf0",
		FlagEdge = "#c8ccd1",
		BoxGround = "#f8f9fa",
		Band = "#e6dcc0",
		TitleBand = "transparent",
		TableHeader = "#eaecf0",
		Total = "#eaecf0",
		Stripe = "transparent",
		Front = ("transparent", "#a2a9b1", "#f1e5c4", "#202122"),
		Featured = ("transparent", "#a2a9b1", "#f1e5c4", "#202122"),
		Talk = "#fef6e7",
		Grid = "#e2e4e8",
		Base = "#54595d",
		Shade = "#a2a9b1",
		ShadeStrength = 0.14,
		Sides = SidesOnLight,
		Levels = LevelsOnLight,
	};

	/// <summary>A colour as CSS writes it: <c>#rrggbb</c> where it is opaque, else <c>rgba(r,g,b,a)</c>.</summary>
	public static string Css(Vector4 colour)
	{
		static int Byte(float f) => (int)MathF.Round(Math.Clamp(f, 0f, 1f) * 255f);
		int r = Byte(colour.X), g = Byte(colour.Y), b = Byte(colour.Z);
		return colour.W >= 0.999f
			? string.Create(CultureInfo.InvariantCulture, $"#{r:x2}{g:x2}{b:x2}")
			: string.Create(CultureInfo.InvariantCulture, $"rgba({r},{g},{b},{Math.Round(Math.Clamp(colour.W, 0f, 1f), 3)})");
	}

	/// <summary>The colours as the style's first rule: the browser's scheme, and each a custom property the rest reads.</summary>
	public string Root()
	{
		var root = new StringBuilder(1024);
		root.Append(":root{color-scheme:").Append(Light ? "light" : "dark");
		void Set(string name, string value) => root.Append(";--").Append(name).Append(':').Append(value);
		Set("surround", Surround);
		Set("page", Page);
		Set("text", Text);
		Set("muted", Muted);
		Set("quiet", Quiet);
		Set("link", Link);
		Set("broken", Broken);
		Set("mark", Mark);
		Set("heading", Heading);
		Set("border", Border);
		Set("faint", Faint);
		Set("flag-edge", FlagEdge);
		Set("box", BoxGround);
		Set("band", Band);
		Set("title-band", TitleBand);
		Set("th", TableHeader);
		Set("total", Total);
		Set("stripe", Stripe);
		Set("front", Front.Ground);
		Set("front-edge", Front.Edge);
		Set("front-band", Front.Band);
		Set("front-ink", Front.Ink);
		Set("featured", Featured.Ground);
		Set("featured-edge", Featured.Edge);
		Set("featured-band", Featured.Band);
		Set("featured-ink", Featured.Ink);
		Set("talk", Talk);
		Set("grid", Grid);
		Set("base", Base);
		return root.Append("}\n").ToString();
	}
}
