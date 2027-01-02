using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>
/// The specification's own examples (<c>docs/mechanics/uilanguage.md</c>, sections 8, 9, 10, 11.6, 12, 14.1), written out
/// as a mod would write them: they read with no report, so the registry says everything they say.
/// </summary>
public class UiSpecExampleTests
{
	internal const string Theme = """
		theme = {
			name = "black_ice"
			title = "OPENHOI_THEME_BLACK_ICE"
			default = yes
			tokens = {
				colour = {
					accent = "#B81712"   lit = "#ED291F"
					rest = "#BEC2C9"     white = "#F2EDE3"   dim = "#75787F"   off = "#4D4D54"
					good = "#85C775"     bad = "#F55C47"     warn = "#EDBD61"
					well = "#0505069E"   tile = "#121214EB"  slot = "#030304E6"   key = "#18191BF7"
					figure_up = "#85C775CC" figure_down = "#F55C47CC"
				}
				size = { gap = 16 margin = 18 pad = 10 row = 28 row_tall = 56 head = 34 cut = 12 cut_key = 5 edge = 16 }
				font = { stencil = { file = "gfx/fonts/bi_menu_foot.ttf" } mono = { file = "gfx/fonts/bi_mono.ttf" }
						 text = { file = "gfx/fonts/bi_text.ttf" } }
				text = {
					title = { font = stencil size = 22 spacing = 1.5 case = upper colour = @colour.white }
					index = { font = mono size = 11 spacing = 1 colour = @colour.lit }
					label = { font = mono size = 11 spacing = 1 case = upper colour = @colour.rest }
					body  = { font = text size = 17 colour = @colour.rest }
					figure = { font = mono size = 13 colour = @colour.white }
				}
				motion = { state = { approach = 12 } drop = { time = 0.24 ease = out_cubic } quick = { time = 0.12 }
						   figure = { time = 0.28 ease = out_cubic } }
				sound = { press = "click" lift = "sound/openhoi/menu_lift.wav" }
				number = { figure_calm = 0.5 }
			}
			ramp = { name = threat at = { 0 @colour.dim } at = { 1 @colour.warn } at = { 60 @colour.bad } }
		}

		theme = {
			name = "black_ice_amber"
			title = "OPENHOI_THEME_BLACK_ICE_AMBER"
			parent = "black_ice"
			tokens = { colour = { accent = "#C07A14" lit = "#F2A93B" } }
		}

		density = {
			name = "compact"
			title = "OPENHOI_DENSITY_COMPACT"
			below = 1600
			tokens = {
				size = { gap = 8 margin = 10 pad = 6 row = 22 row_tall = 44 head = 26 }
				text = { body = { size = 15 } title = { size = 18 } }
			}
		}
		""";

	internal const string Styles = """
		style = {
			name = "key"
			shape = { cut = { lower_right = @size.cut_key } }
			layers = {
				under = { kind = shadow offset = { 0 2 } colour = "#00000059" }
				body  = { kind = fill colour = @colour.key }
				top   = { kind = line side = top colour = "#FFFFFF0F" }
				foot  = { kind = line side = bottom colour = "alpha(@colour.lit, 0.18)" }
			}
			text = { as = @text.label align = centre fit = shrink least = 7 }
			pad = { 0 6 }
			hover    = { lift = 1.5 body = { colour = "mix(@colour.key, #261A17, 1)" } foot = { colour = "alpha(@colour.lit, 0.88)" }
						 text = { colour = @colour.white } }
			held     = { lift = -1 }
			chosen   = { body = { colour = "#2B1310FA" } foot = { colour = "alpha(@colour.lit, 0.9)" } text = { colour = @colour.white } }
			disabled = { body = { colour = "#0F0F11E6" } foot = { kind = none } text = { colour = @colour.off } }
			transition = @motion.state
			sound = { hover = @sound.lift press = @sound.press }
		}

		style = {
			name = "row_strip"
			layers = {
				warm  = { kind = fill colour = "#00000000" }
				under = { kind = line side = bottom colour = "#FFFFFF09" }
				mark  = { kind = bar side = left width = 2 inset = 2 colour = "#00000000" }
			}
			hover  = { warm = { colour = "#29120F73" } mark = { colour = @colour.lit } }
			chosen = { warm = { colour = "#2B110EBF" } mark = { colour = @colour.lit width = 3 } }
			transition = @motion.state
		}

		style = {
			name = "figure"
			text = { as = @text.figure codes = theme fit = shrink least = 10 }
			change = { kind = roll as = @motion.figure stagger = 0.045 from = right calm = @number.figure_calm
					   up   = { together = { flash = { colour = @colour.figure_up time = 0.4 }
											 lift = { of = node by = 1.5 as = @motion.quick } } }
					   down = { flash = { colour = @colour.figure_down time = 0.4 } } }
		}

		style = { name = "well" layers = { body = { kind = fill colour = @colour.well } } }
		style = { name = "head_rule" layers = { line = { kind = line side = bottom colour = @colour.lit } } }

		columns = {
			name = "nations"
			col = { name = flag width = 34 }
			col = { name = name width = fill least = 110 }
			col = { name = threat width = 48 align = right }
			col = { name = stocks width = 112 }
		}

		template = {
			name = "section"
			params = { index title }
			column = {
				style = well
				row = {
					height = @size.head  pad = { 0 12 }  gap = 12  align = centre
					label = { text = "$index$" as = @text.index }
					label = { text = "$title$" as = @text.title fit = shrink least = 14 width = fill }
					block = { name = head_more }
				}
				rule = { style = head_rule sweep = yes }
				block = { name = body }
			}
		}
		""";

	internal const string Row = """
		window = {
			name = "diplomatic_country_entry"
			height = @size.row
			grid = {
				columns = nations  align = centre  style = row_strip
				button = { name = "country_button" hit = parent }
				icon   = { name = "country_icon" col = flag draw = own fit = contain hit = none }
				text   = { name = "name" col = name as = @text.body codes = strip fit = shrink least = 11 hit = none }
				text   = { name = "threat" col = threat as = @text.figure codes = strip align = right hit = none
						   colour = "[element:threat.plain|ramp:threat]" }
				row    = { col = stocks gap = 1 hit = none
					icon = { name = "icon_energy" draw = own }   icon = { name = "icon_metal" draw = own }
				}
			}
		}

		window = {
			name = "country_info"
			use = { template = section index = "01" title = "OPENHOI_DIP_NATIONS" height = fill
				body = { list = { name = "country_listbox" columns = nations scroll = glide rail = well height = fill } }
			}
		}

		patch = {
			window = "country_info"
			when = { density = compact }
			set = { node = "country_listbox" row_height = @size.row }
		}
		""";

	[Fact]
	public void The_specifications_examples_read_with_no_report()
	{
		// Read by the engine they are written for: a list's glide and rail are specified and not yet built.
		var fixture = new UiFixture();
		CUiSet set = fixture.Load(null, CUiRegistry.Standard.WithVersion(CUiVersion.Later), Theme + Styles + Row);
		fixture.NoProblems();
		Assert.Equal(2, set.Themes.Count);
		Assert.Same(set.Themes["black_ice"], set.DefaultTheme);
		Assert.Equal(5, set.Styles.Count);
		Assert.Equal(2, set.Windows.Count);
		Assert.Single(set.Patches);

		CUiStyle key = set.Styles["KEY"];
		Assert.Equal(new[] { "under", "body", "top", "foot" }, key.Layers.Select(layer => layer.Name));
		Assert.Equal(new[] { "shadow", "fill", "line", "line" }, key.Layers.Select(layer => layer.Kind));
		Assert.Equal(new[] { "hover", "held", "chosen", "disabled" }, key.States.Select(state => state.State));
		CUiValue foot = key.Layers[3].Props.Get("colour")!;
		Assert.Equal(EUiValueForm.Expression, foot.Form);
		Assert.Equal("alpha", foot.Expression!.Name);

		CUiNode grid = Assert.Single(set.Windows["diplomatic_country_entry"].Content);
		Assert.Equal("grid", grid.Kind.Name);
		Assert.Equal(5, grid.Children.Count);
		CUiValue threat = grid.Children[3].Props.Get("colour")!;
		Assert.Equal(EUiValueForm.Binding, threat.Form);
		Assert.Equal("threat", Assert.Single(Assert.Single(threat.Bindings).Formats).Name);
	}
}
