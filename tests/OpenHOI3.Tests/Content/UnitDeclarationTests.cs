using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// What a unit's file says the unit is to the AI, against <c>docs/mechanics/units.md</c>, section 10.1: the keys of an
/// enhanced game, each one value, and which type stands for a named one.
/// </summary>
public class UnitDeclarationTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-unitkeys-" + Guid.NewGuid().ToString("N"));

	private readonly List<string> _warnings = new();

	public void Dispose()
	{
		try
		{
			Directory.Delete(_root, recursive: true);
		}
		catch (IOException)
		{
		}
		GC.SuppressFinalize(this);
	}

	private void Write(string relative, string content)
	{
		string path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllBytes(path, Encoding.Latin1.GetBytes(content));
	}

	private void Enhanced() => Write("common/openhoi_enhanced.txt", "");

	private Dictionary<string, CSubUnitType> Read()
	{
		_warnings.Clear();
		return CSubUnitTypeReader.Read(CDirectorySettings.At(_root), Array.Empty<string>(), _warnings.Add)
			.ToDictionary(type => type.Key, StringComparer.OrdinalIgnoreCase);
	}

	private const string Units = """
		marine_brigade = { type = land }
		naval_infantry_brigade = {
			type = land
			openhoi_counts_as = marine_brigade
		}
		commando_brigade = {
			type = land
			openhoi_counts_as = marine_brigade
			openhoi_garrison_rating = 40
			openhoi_invasion_rating = 87.5
		}
		transport_ship = { type = naval transport = yes transport_capability = 40 }
		landing_craft = {
			type = naval
			transport = yes
			transport_capability = 60
			openhoi_counts_as = transport_ship
			openhoi_standard = yes
		}
		""";

	[Fact]
	public void In_an_enhanced_game_a_type_counts_as_the_named_type_its_file_says()
	{
		Enhanced();
		Write("units/units.txt", Units);
		Dictionary<string, CSubUnitType> types = Read();
		Assert.Empty(_warnings);
		Assert.Equal(ENamedType.MarineBrigade, types["marine_brigade"].Named);
		Assert.Equal(ENamedType.MarineBrigade, types["naval_infantry_brigade"].Named);
		Assert.Equal(ENamedType.TransportShip, types["landing_craft"].Named);
		// What it is by its own key is untouched: no rule but the AI's sees what a type counts as.
		Assert.Null(types["naval_infantry_brigade"].OwnNamed);
		Assert.Equal(ENamedType.MarineBrigade, types["marine_brigade"].OwnNamed);
	}

	[Fact]
	public void A_type_is_marked_an_attachment_by_a_yes()
	{
		Enhanced();
		Write("units/units.txt", """
			division_staff = { type = land openhoi_attachment = yes }
			line_brigade = { type = land openhoi_attachment = no }
			odd_brigade = { type = land openhoi_attachment = maybe }
			""");
		Dictionary<string, CSubUnitType> types = Read();
		Assert.True(types["division_staff"].IsAttachment);
		Assert.False(types["line_brigade"].IsAttachment);
		Assert.False(types["odd_brigade"].IsAttachment);
		Assert.Contains("neither yes nor no", Assert.Single(_warnings));
	}

	[Fact]
	public void A_type_that_gives_no_rating_has_the_rating_of_what_it_counts_as_and_one_that_does_has_its_own()
	{
		Enhanced();
		Write("units/units.txt", Units);
		Dictionary<string, CSubUnitType> types = Read();
		// A marine's, the original's: 75 as a garrison and 100 for an invasion.
		Assert.Equal(75, CUnitRatings.GarrisonScore(types["naval_infantry_brigade"]));
		Assert.Equal(100.0, CUnitRatings.InvasionScore(types["naval_infantry_brigade"]));
		Assert.Equal(40, CUnitRatings.GarrisonScore(types["commando_brigade"]));
		Assert.Equal(87.5, CUnitRatings.InvasionScore(types["commando_brigade"]));
	}

	[Fact]
	public void The_type_marked_the_standard_stands_for_the_named_type_and_else_the_one_under_its_key()
	{
		Enhanced();
		Write("units/units.txt", Units);
		Dictionary<string, CSubUnitType> types = Read();
		Dictionary<ENamedType, CSubUnitType> standards = CNamedTypes.Standards(types.Values.OrderBy(type => type.DatabaseIndex), _warnings.Add);
		Assert.Empty(_warnings);
		Assert.Same(types["landing_craft"], standards[ENamedType.TransportShip]);
		// Nothing is marked among the three that count as marines: the one under the key.
		Assert.Same(types["marine_brigade"], standards[ENamedType.MarineBrigade]);
		Assert.False(standards.ContainsKey(ENamedType.AssaultShip));

		var state = new CGameState(new CDate(1936, 1, 1), new[] { new OpenHOI3.Sim.Provinces.CProvince(0, "", isSea: false) },
			Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			SubUnitTypes = types,
			NamedStandards = standards,
		};
		Assert.Same(types["landing_craft"], CNamedTypes.Find(state, ENamedType.TransportShip));
		Assert.Null(CNamedTypes.Find(state, ENamedType.AssaultShip));
	}

	[Fact]
	public void A_second_standard_and_a_standard_that_counts_as_nothing_are_reported_and_dropped()
	{
		Enhanced();
		Write("units/units.txt", """
			a_ship = { type = naval openhoi_counts_as = destroyer openhoi_standard = yes }
			b_ship = { type = naval openhoi_counts_as = destroyer openhoi_standard = yes }
			c_ship = { type = naval openhoi_standard = yes }
			""");
		Dictionary<string, CSubUnitType> types = Read();
		Dictionary<ENamedType, CSubUnitType> standards = CNamedTypes.Standards(types.Values.OrderBy(type => type.DatabaseIndex), _warnings.Add);
		Assert.Same(types["a_ship"], standards[ENamedType.Destroyer]);
		Assert.Equal(2, _warnings.Count);
		Assert.Contains("b_ship", _warnings[0]);
		Assert.Contains("c_ship", _warnings[1]);
	}

	[Fact]
	public void What_a_key_may_not_say_is_reported_and_does_nothing()
	{
		Enhanced();
		Write("units/units.txt", """
			odd_brigade = {
				type = land
				openhoi_counts_as = no_such_brigade
				openhoi_garrison_rating = many
				openhoi_invasion_rating = { 5 }
				openhoi_standard = perhaps
				openhoi_something_else = 1
			}
			flying_boat = {
				type = air
				openhoi_counts_as = destroyer
			}
			""");
		Dictionary<string, CSubUnitType> types = Read();
		Assert.Equal(6, _warnings.Count);
		Assert.Null(types["odd_brigade"].Named);
		Assert.Null(types["odd_brigade"].GarrisonRating);
		Assert.Null(types["odd_brigade"].InvasionRating);
		Assert.False(types["odd_brigade"].IsStandard);
		// A wing may not count as a ship.
		Assert.Null(types["flying_boat"].Named);
		Assert.Contains(_warnings, warning => warning.Contains("another of land, sea and air"));
	}

	[Fact]
	public void In_a_game_that_is_not_enhanced_the_keys_are_reported_and_a_type_is_what_its_key_says()
	{
		Write("units/units.txt", Units);
		Dictionary<string, CSubUnitType> types = Read();
		Assert.Equal(6, _warnings.Count);
		Assert.All(_warnings, warning => Assert.Contains("enhanced game alone", warning));
		Assert.Null(types["naval_infantry_brigade"].Named);
		Assert.Null(types["commando_brigade"].GarrisonRating);
		Assert.Equal(1, CUnitRatings.GarrisonScore(types["commando_brigade"]));
		Assert.Null(types["landing_craft"].Named);
		Assert.False(types["landing_craft"].IsStandard);
	}

	[Fact]
	public void A_type_says_which_of_a_plans_wants_it_may_fill_and_how_preferred_it_is()
	{
		Enhanced();
		Write("units/units.txt", """
			infantry_brigade = { type = land }
			armor_brigade = { type = land }
			panther_brigade = {
				type = land
				openhoi_ai_armour = 150
				openhoi_ai_fast = 0
			}
			odd_brigade = {
				type = land
				openhoi_ai_armour = high
				openhoi_ai_carrier = 100
				openhoi_ai_nothing = 100
			}
			""");
		Dictionary<string, CSubUnitType> types = Read();
		Assert.Equal(150, types["panther_brigade"].AiPreferences![EAiWant.Armour]);
		Assert.Equal(0, types["panther_brigade"].AiPreferences![EAiWant.Fast]);
		// No number, a want of the sea on a brigade, and no want at all.
		Assert.Equal(3, _warnings.Count);
		Assert.Null(types["odd_brigade"].AiPreferences);

		var state = new CGameState(new CDate(1936, 1, 1), new[] { new OpenHOI3.Sim.Provinces.CProvince(0, "", isSea: false) },
			Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			SubUnitTypes = types,
		};
		Assert.Equal(new[] { "panther_brigade", "armor_brigade", "infantry_brigade" },
			CAiWants.Chain(state, EAiWant.Armour).Select(type => type.Key));
	}
}
