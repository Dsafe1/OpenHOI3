using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenHOI3.Interface.Remote;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Interface;

/// <summary>What the control link reads and makes (<c>docs/controllink.md</c>, sections 3 and 4), with no engine.</summary>
public sealed class RemoteTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static CGameState Game()
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "Germany.txt", Manpower = CFixedPoint.FromInt(12) };
		germany.ResearchQueue.Add("infantry");
		germany.TechnologyLevels["infantry"] = 3;
		germany.HomeProduced[EGoods.Metal] = new CFixedPoint(1500);
		var france = new CCountry { Tag = new CCountryTag("FRA"), Name = "France", DefinitionFile = "France.txt" };
		return new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) }, new[] { germany, france });
	}

	private static JsonNode? Read(string path, int depth = 1, int most = 50) => CStateReader.Read(Game(), path, depth, most);

	private static JsonElement With(string json) => JsonDocument.Parse(json).RootElement;

	[Fact]
	public void A_path_goes_by_names_places_keys_and_tags()
	{
		Assert.Equal("Berlin", (string?)Read("Provinces[1].Name"));
		Assert.Equal("Germany", (string?)Read("countries[ger].name"));
		Assert.Equal("Berlin", (string?)Read("Provinces[Berlin].Name"));
		Assert.Equal(3, (long)Read("Countries[GER].TechnologyLevels[infantry]")!);
		Assert.Equal(1.5m, (decimal)Read("Countries[GER].HomeProduced[Metal]")!);
		Assert.Equal(12m, (decimal)Read("Countries[GER].Manpower")!);
	}

	[Fact]
	public void Every_one_of_a_list_is_asked_at_once()
	{
		Assert.Equal("[\"Germany\",\"France\"]", Read("Countries[*].Name")!.ToJsonString());
	}

	[Fact]
	public void A_long_list_is_cut_and_says_how_long_it_is()
	{
		JsonNode cut = Read("Countries[*].Name", most: 1)!;
		Assert.Equal(2, (int)cut[CStateReader.CountKey]!);
		Assert.Single(cut["items"]!.AsArray());
	}

	[Fact]
	public void What_lies_deeper_is_given_by_its_label()
	{
		JsonNode germany = Read("Countries[GER]", depth: 2)!;
		Assert.Equal("GER", (string?)germany["Tag"]);
		Assert.Equal("infantry", (string?)germany["ResearchQueue"]![0]);
		Assert.Equal("Berlin", (string?)Read("Provinces", depth: 1)![1]!["Name"]);
	}

	[Fact]
	public void A_name_nothing_has_is_said_with_what_there_is()
	{
		Assert.Contains("ResearchQueue", Assert.Throws<ArgumentException>(() => Read("Countries[GER].Reserch")).Message);
		Assert.Throws<ArgumentException>(() => Read("Countries[XYZ]"));
		Assert.Throws<ArgumentException>(() => Read("Provinces[2]"));
	}

	[Fact]
	public void A_command_is_made_by_its_parameters_names()
	{
		var law = Assert.IsType<CChangeLawCommand>(CCommandMaker.Make("ChangeLaw",
			With("""{"country":"ger","law":"open_society","group":"civil_law","payCost":false}"""), Game()));
		Assert.Equal((Ger, "open_society", "civil_law", false, true), (law.Country, law.Law, law.Group, law.PayCost, law.PostMessage));
	}

	[Fact]
	public void A_command_made_so_changes_the_game()
	{
		CGameState state = Game();
		CCommand command = CCommandMaker.Make("CSetNeutralityCommand", With("""{"country":"GER","neutrality":12.5}"""), state);
		Assert.True(command.MayExecute(state));
		command.Execute(state);
		Assert.Equal(new CFixedPoint(12500), state.Country(Ger)!.Neutrality);
	}

	[Fact]
	public void What_does_not_fit_is_told()
	{
		Assert.Contains("country: tag", Assert.Throws<ArgumentException>(() => CCommandMaker.Make("ChangeLaw", With("{}"), Game())).Message);
		Assert.Contains("XYZ", Assert.Throws<ArgumentException>(() => CCommandMaker.Make("ChangeLaw",
			With("""{"country":"XYZ","law":"a","group":"b"}"""), Game())).Message);
		Assert.Throws<ArgumentException>(() => CCommandMaker.Make("NoSuch", With("{}"), Game()));
	}

	[Fact]
	public void Every_command_but_a_few_can_be_made_from_text()
	{
		string[] lines = CCommandMaker.List().ToArray();
		Assert.True(lines.Length > 80);
		Assert.True(lines.Count(line => line.EndsWith("from text")) < 15, string.Join("\n", lines.Where(line => line.EndsWith("from text"))));
	}

	[Fact]
	public void A_list_of_shares_is_handed_over_as_a_span()
	{
		string line = CCommandMaker.List().First(one => one.Contains("[number]") && !one.EndsWith("from text"));
		string name = line[..line.IndexOf('(')];
		string shares = line[(line.IndexOf('(') + 1)..^1].Split(", ").First(part => part.EndsWith("[number]")).Split(':')[0];
		string country = line[(line.IndexOf('(') + 1)..^1].Split(", ").First(part => part.EndsWith(": tag")).Split(':')[0];
		Assert.NotNull(CCommandMaker.Make(name, With($$"""{"{{country}}":"GER","{{shares}}":[0.5,0.5,0,0,0]}"""), Game()));
	}

	[Fact]
	public async Task Lines_are_cut_at_their_ends_and_a_long_one_is_refused()
	{
		var lines = new CLineReader(new MemoryStream(Encoding.UTF8.GetBytes("one\r\n\nthrée\nunended")), 100);
		Assert.Equal("one", await lines.Next());
		Assert.Equal("", await lines.Next());
		Assert.Equal("thrée", await lines.Next());
		Assert.Null(await lines.Next());
		var endless = new CLineReader(new MemoryStream(new byte[10000]), 5000);
		await Assert.ThrowsAsync<IOException>(() => endless.Next());
	}
}
