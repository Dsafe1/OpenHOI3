using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Tests.Docs;
using OpenHOI3.UiCheck;

namespace OpenHOI3.Tests.Tools;

/// <summary>
/// <c>OpenHOI3.UiCheck</c> over a fake install it writes to a folder of its own (<c>docs/uicheck.md</c>): the enhanced
/// mode's file, a <c>.gui</c> window, a <c>.ui</c> declaration of it, the mod's words, a typeface of its own (the
/// repository's Liberation Sans under another name) and a sprite of two frames on a picture that is only a header. Each
/// run's findings, by kind and name, and its exit code.
/// </summary>
public sealed class UiCheckRunTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-uicheck-" + Guid.NewGuid().ToString("N"));

	private static string Fonts => CRepositoryFiles.PathOf("fonts");

	private static readonly CUiCheckShape[] Shapes = { new(1920, 1080, 1), new(1366, 768, 0.5) };

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	private const string Gui = """
		guiTypes = {
			windowType = {
				name = "fake_window"
				position = { x = 100 y = 100 }
				size = { x = 400 y = 300 }
				instantTextBoxType = { name = "fake_text" position = { x = 0 y = 0 } maxWidth = 200 maxHeight = 20 text = "FAKE_GUI" }
				guiButtonType = { name = "fake_button" position = { x = 0 y = 40 } spriteType = "GFX_fake_plate" }
				iconType = { name = "fake_icon" position = { x = 0 y = 80 } spriteType = "GFX_fake_plate" }
			}
		}
		""";

	private const string Look = """
		theme = {
			name = "plain"
			default = yes
			tokens = {
				size = { gap = 4 wide = 100 small = 10 key = 30 field = 200 tall = 40 }
				font = { body = { file = "gfx/fonts/fake_face.ttf" } }
				text = { body = { font = body size = 20 } }
			}
		}
		density = { name = "compact" below = 1600 tokens = { text = { body = { size = 16 } } } }
		""";

	private const string Breaking = Look + """
		window = {
			name = "fake_window"
			omit = { fake_icon }
			column = {
				gap = @size.gap
				label = { name = "fits" text = "FAKE_SHORT" as = @text.body }
				label = { name = "tight" text = "FAKE_LONG" as = @text.body width = @size.wide fit = clip }
				text = { name = "fake_text" as = @text.body width = @size.field lines = 1 }
				free = {
					width = @size.field
					height = @size.tall
					key = { name = "one" at = { 0 0 } width = @size.key height = @size.key }
					key = { name = "two" at = { 20 0 } width = @size.key height = @size.key }
				}
				button = { name = "fake_button" width = @size.small height = @size.small }
			}
		}
		""";

	private void Write(string relative, string text) => Write(relative, System.Text.Encoding.Latin1.GetBytes(text));

	private void Write(string relative, byte[] bytes)
	{
		string path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllBytes(path, bytes);
	}

	/// <summary>A PNG's mark and its header chunk, a picture of that size and nothing else: all the check reads of it.</summary>
	private static byte[] PngHeader(int width, int height)
	{
		var bytes = new byte[33];
		new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R' }
			.CopyTo(bytes, 0);
		System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(16), width);
		System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(20), height);
		return bytes;
	}

	private CUiCheckReport Run(string ui, params CUiCheckShape[] shapes)
	{
		Write("common/openhoi_enhanced.txt", "# the fake mod turns the enhanced mode on\n");
		Write("interface/openhoi/fake.gui", Gui);
		Write("interface/openhoi/ui/fake.ui", ui);
		Write("interface/fake.gfx", """
			spriteTypes = { spriteType = { name = "GFX_fake_plate" texturefile = "gfx/interface/fake_plate.png" noOfFrames = 2 } }
			""");
		Write("gfx/interface/fake_plate.png", PngHeader(64, 32));
		Write("gfx/fonts/fake_face.ttf", File.ReadAllBytes(Path.Combine(Fonts, "LiberationSans-Regular.ttf")));
		Write("localisation/openhoi/fake.csv", "#CODE;ENGLISH;FRENCH;GERMAN;;;;;;;;;;;x\n"
			+ "FAKE_SHORT;Short;;Kurz;;;;;;;;;;;x\n"
			+ "FAKE_LONG;A long line of words that will not fit;;Eine lange Zeile;;;;;;;;;;;x\n"
			+ "FAKE_GUI;Figures of the day, far too many of them for one line;;Zahlen;;;;;;;;;;;x\n");
		var report = new CUiCheckReport();
		CUiCheckInputs inputs = CUiCheckInputs.Load(CDirectorySettings.At(_root), Fonts, null, report);
		new CUiCheckRun(inputs, CUiCheckOptions.For(shapes.Length > 0 ? shapes : Shapes), report).Run();
		return report;
	}

	private static List<string> Found(CUiCheckReport report, string kind) =>
		report.Entries.Where(entry => entry.Kind == kind).Select(entry => entry.Message.Split(' ', '\'')[0]).Distinct().ToList();

	[Fact]
	public void A_window_made_to_break_the_rules_is_opened_under_every_look_and_each_finding_reported_once_with_its_looks()
	{
		CUiCheckReport report = Run(Breaking);
		Assert.Empty(report.LoadProblems);
		// Two themes? One; two densities, two shapes, the two languages the mod's words are in.
		Assert.Equal(1 * 2 * 2 * 2, report.Looks.Count);
		Assert.Equal(new[] { "english", "german" }, report.Looks.Select(look => look.Language).Distinct());
		Assert.Single(report.Windows);
		Assert.Contains("tight", Found(report, "cut off"));
		Assert.Contains("fake_text", Found(report, "cut off"));      // its .gui text, in the mod's words, cut to one line
		Assert.Contains("one", Found(report, "overlap"));
		Assert.Contains("fake_button", Found(report, "too small"));
		Assert.DoesNotContain("fits", report.Entries.Select(entry => entry.Message.Split('\'')[0]));
		CUiCheckEntry overlap = report.Entries.First(entry => entry.Kind == "overlap");
		Assert.Equal(report.Looks.Count, overlap.Contexts.Count);
		Assert.StartsWith("interface/openhoi/ui/fake.ui:", CUiCheckReport.Short(overlap.File) + ":" + overlap.Line);
		Assert.Equal(1, report.ExitCode);
		var printed = new StringWriter();
		report.Print(printed);
		Assert.Contains("overlap: one and two overlap in a free [every look]", printed.ToString());
		Assert.EndsWith("- exit 1" + Environment.NewLine, printed.ToString());
	}

	[Fact]
	public void A_window_that_keeps_every_rule_is_clean_and_ends_nought_and_on_a_small_screen_at_half_scale_its_words_wrap_at_the_floor()
	{
		const string Kept = Look + """
			window = { name = "fake_window" omit = { fake_icon fake_button } column = { gap = @size.gap
				label = { text = "FAKE_SHORT" as = @text.body }
				text = { name = "fake_text" as = @text.body width = @size.field }
			} }
			""";
		CUiCheckReport report = Run(Kept, new CUiCheckShape(1920, 1080, 1));
		Assert.Empty(report.LoadProblems);
		Assert.True(report.Entries.Count == 0, string.Join("\n", report.Entries.Select(entry => $"{entry.Kind}: {entry.Message}")));
		Assert.Equal(0, report.ExitCode);
		// 0.36 pixels a unit: 16 units are 5.7 pixels, raised to the floor of 11 - 31 units - and three lines become four.
		CUiCheckEntry wrapped = Assert.Single(Run(Kept, new CUiCheckShape(1366, 768, 0.5)).Entries);
		Assert.Equal("cut off", wrapped.Kind);
		Assert.Contains("fake_text's words are held to the least size and wrap onto 4 lines", wrapped.Message);
	}

	[Fact]
	public void What_the_reading_reports_ends_two_and_a_name_left_out_is_found_too()
	{
		CUiCheckReport report = Run(Look + """
			window = { name = "fake_window" column = { colour_of_it = 3 text = { name = "fake_text" as = @text.body width = @size.nothing } } }
			""");
		Assert.Contains(report.LoadProblems, problem => problem.Contains("colour_of_it"));
		Assert.Contains(report.LoadProblems, problem => problem.Contains("neither places nor omits fake_button, fake_icon"));
		Assert.Contains(report.Entries, entry => entry.Kind == "left out" && entry.Message.Contains("fake_icon"));
		// A token no layer gives is the look's report, once a look, where a window first used it.
		CUiCheckEntry token = Assert.Single(report.Entries, entry => entry.Kind == "report");
		Assert.Contains("nothing", token.Message);
		Assert.Equal(2, report.ExitCode);
		var printed = new StringWriter();
		report.Print(printed);
		Assert.Contains("look: ", printed.ToString());
	}

	[Fact]
	public void Words_are_measured_in_the_mods_own_typeface_with_its_kerning_and_a_sprite_by_its_header_and_frames()
	{
		Run(Look);
		var report = new CUiCheckReport();
		CUiCheckInputs inputs = CUiCheckInputs.Load(CDirectorySettings.At(_root), Fonts, new[] { CLocalisation.Language.English }, report);
		IUiCheckFace face = inputs.Typefaces.For(new CUiFontToken("body", "gfx/fonts/fake_face.ttf", ""));
		Assert.Equal(1366 / 2048.0, face.Advance('A'), 9);
		var measure = new CTypefaceMeasure(token => inputs.Typefaces.For(token));
		var style = new CUiTextStyle { Font = new CUiFontToken("body", "gfx/fonts/fake_face.ttf", ""), Size = 2048 };
		Assert.Equal(19955, measure.Width("AVATAR WAVE Today", style, 2048), 6);   // HarfBuzz's, as the reader's tests have it
		Assert.Equal(19955 + 16 * 3, measure.Width("AVATAR WAVE Today", style with { Spacing = 3 }, 2048), 6);
		Assert.True(inputs.Pictures.TryGet("GFX_fake_plate", out double w, out double h, out int frames));
		Assert.Equal((64.0, 32.0, 2), (w, h, frames));
		Assert.False(inputs.Pictures.TryGet("GFX_nothing", out _, out _, out _));
		Assert.Contains("GFX_nothing", inputs.Pictures.Missing.Keys);
	}

	[Theory]
	[InlineData(1920, 1080, 1, 1920, 1080, 1)]
	[InlineData(2560, 1080, 1, 2560, 1080, 1)]
	[InlineData(1280, 1024, 1, 1920, 1536, 2 / 3.0)]
	[InlineData(1920, 1080, 0.5, 3840, 2160, 0.5)]
	public void A_screen_is_a_canvas_as_the_client_stretches_it(int width, int height, double scale, double canvasWidth, double canvasHeight,
		double pixels)
	{
		var shape = new CUiCheckShape(width, height, scale);
		Assert.Equal(canvasWidth, shape.CanvasWidth, 6);
		Assert.Equal(canvasHeight, shape.CanvasHeight, 6);
		Assert.Equal(pixels, shape.PixelScale, 9);
	}

	[Fact]
	public void The_options_take_screens_scales_and_names_and_refuse_what_they_do_not_understand()
	{
		var error = new StringWriter();
		CUiCheckOptions options = CUiCheckOptions.Parse(new[] { "install", "mod=A|B", "shapes=1920x1080,1366x768@0.75", "scales=1",
			"window=a,b", "languages=english,german", "every" }, error)!;
		Assert.Equal("install", options.Install);
		Assert.Equal("A|B", options.Mod);
		Assert.Equal(new[] { "1920x1080", "1366x768@0.75" }, options.Shapes.Select(shape => shape.ToString()));
		Assert.Equal(new[] { CLocalisation.Language.English, CLocalisation.Language.German }, options.Languages);
		Assert.True(options.Every);
		Assert.Equal(new[] { "1920x1080", "1366x768", "2560x1080", "1680x1050", "1280x1024", "3840x2160@0.5" },
			CUiCheckOptions.Parse(Array.Empty<string>(), error)!.Shapes.Select(shape => shape.ToString()));
		Assert.Equal(10, CUiCheckOptions.Parse(new[] { "scales=1,0.5" }, error)!.Shapes.Count);
		Assert.Null(CUiCheckOptions.Parse(new[] { "shapes=wide" }, error));
		Assert.Null(CUiCheckOptions.Parse(new[] { "install", "other" }, error));
		Assert.Contains("is not understood", error.ToString());
	}

	private const string Bound = Look + """
		window = {
			name = "fake_window"
			omit = { fake_icon fake_button }
			column = {
				gap = @size.gap
				text = { name = "fake_text" sample = "Ten letters" as = @text.body width = fill }
				label = { name = "known" text = "[loc:FAKE_SHORT] [element:fake_text.plain|upper]" as = @text.body width = @size.field }
				label = { name = "figure" text = "[fact.some_very_long_name_of_a_fact]" as = @text.body width = @size.small fit = overflow }
				spacer = { name = "part" width = "node:fake_window/fake_text.width - minimap.width" height = @size.gap }
			}
		}
		""";

	/// <summary>A binding is measured as what it says, never as it is written; what only a game knows is a guess, and a note.</summary>
	[Fact]
	public void Bindings_are_written_out_as_far_as_they_are_known_and_an_anchor_of_the_engines_is_stood_in_for()
	{
		CUiCheckReport report = Run(Bound, new CUiCheckShape(1920, 1080, 1));
		Assert.Empty(Found(report, "does not fit"));
		Assert.Empty(Found(report, "cut off"));
		Assert.Empty(Found(report, "report"));
		Assert.Equal(new[] { "figure" }, Found(report, "no sample"));
	}

	[Fact]
	public void Findings_a_file_accepts_gate_nothing_and_one_more_of_a_kind_or_one_gone_is_told()
	{
		string file = Path.Combine(_root, "accepted.txt");
		CUiCheckReport first = Run(Breaking);
		Assert.Equal(1, first.ExitCode);
		int found = first.Gating;
		CUiCheckAccepted.Read(file).Write(file, first.Entries);
		// A reason written beside a line is kept as the file is written anew.
		string[] lines = File.ReadAllLines(file);
		lines[^1] += "\tso it is drawn";
		File.WriteAllLines(file, lines);
		CUiCheckAccepted.Read(file).Write(file, first.Entries);
		Assert.EndsWith("\tso it is drawn", File.ReadAllLines(file)[^1]);

		CUiCheckReport second = Run(Breaking);
		Assert.Empty(CUiCheckAccepted.Read(file).Take(second.Entries));
		Assert.Equal((0, found, 0), (second.Gating, second.Entries.Count(entry => entry.Accepted), second.ExitCode));

		// The same finding once more, and a file that has one no longer found.
		CUiCheckReport third = Run(Breaking.Replace("key = { name = \"two\"", "key = { name = \"one\" at = { 60 0 } width = @size.small height = @size.small }\nkey = { name = \"two\""));
		CUiCheckAccepted.Read(file).Take(third.Entries);
		Assert.True(third.Gating > 0);
		File.AppendAllText(file, "1\tcut off\tfake_window\tinterface/openhoi/ui/fake.ui\tnothing's words are cut at # units\n");
		Assert.Contains("0 found", Assert.Single(CUiCheckAccepted.Read(file).Take(second.Entries)));
	}
}
