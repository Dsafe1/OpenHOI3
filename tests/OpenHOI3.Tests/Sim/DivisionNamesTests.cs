using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Multiplayer;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>A player's own names for a design's divisions, against <c>docs/mechanics/builders.md</c>, section 14.</summary>
public class DivisionNamesTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly string[] Two = { "infantry_brigade", "infantry_brigade" };

	private static CGameState State(out CCountry germany, bool enhanced = true)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1, Manpower = CFixedPoint.FromInt(1000) };
		CDivisionTemplate.Pad(germany.Templates);
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		infantry.Stats.Values.Set(CSubUnitStats.BuildCostIc, CFixedPoint.FromInt(2));
		infantry.Stats.Values.Set(CSubUnitStats.BuildTime, CFixedPoint.FromInt(100));
		var defines = new CDefines();
		defines.Set(CManpower.MilitarySection, CUnitAvailability.BrigadesInDivision, CFixedPoint.FromInt(4));
		var texts = new CUnitNameTexts
		{
			Division = "$NUM$$ORDER$ $TYPE$ Division", Brigade = "$NUM$ $TYPE$ Brigade", Ordinals = new[] { "th", "st", "nd", "rd" },
		};
		texts.ShortNames["infantry_brigade"] = "Inf";
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { germany }, defines: defines)
		{
			SubUnitTypes = new Dictionary<string, CSubUnitType> { ["infantry_brigade"] = infantry },
			NameTexts = texts,
		};
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		return state;
	}

	private static string Order(CGameState state, string scheme, int size = 1)
	{
		var order = new COrderUnitCommand(Ger, Two.Select(type => (type, "")), size: size, nameScheme: scheme);
		Assert.True(order.MayExecute(state));
		order.Execute(state);
		return state.Country(Ger)!.Constructions[^1].Name;
	}

	[Theory]
	[InlineData("#. Sturm-Division", "1. Sturm-Division", "2. Sturm-Division")]
	[InlineData("$NUM$$ORDER$ Guards", "1st Guards", "2nd Guards")]
	[InlineData("$ROMAN$. $TYPE$", "I. Inf", "II. Inf")]
	[InlineData("Panzer Lehr", "Panzer Lehr", "Panzer Lehr 2")]
	[InlineData("  ", "1st Inf Division", "2nd Inf Division")]
	public void ATextNamesTheDivisionsOrderedAndCountsThem(string scheme, string first, string second)
	{
		CGameState state = State(out _);
		Assert.Equal(first, Order(state, scheme));
		Assert.Equal(second, Order(state, scheme));
	}

	[Fact]
	public void ALostDivisionsNumberComesBackOnlyOnceTheCountIsSetBack()
	{
		CGameState state = State(out CCountry germany);
		foreach (string name in new[] { "1. D", "2. D", "3. D" })
		{
			Assert.Equal(name, Order(state, "#. D"));
		}
		germany.Constructions.RemoveAt(1);
		Assert.Equal("4. D", Order(state, "#. D"));
		Assert.Equal(5, CDivisionNames.Counter(germany, "#. D"));

		var reset = new CSetDivisionNamesCommand(Ger, CSetDivisionNamesCommand.NoTemplate, "#. D", 1);
		Assert.True(COrderCheck.MayGive(reset, Ger));
		Assert.False(COrderCheck.MayGive(reset, Pol));
		CCommand sent = CWire.Read(CWire.Write(reset), state);
		Assert.True(sent.MayExecute(state));
		sent.Execute(state);
		Assert.Equal(1, CDivisionNames.Counter(germany, "#. D"));
		// The gap, and then past those that are there.
		Assert.Equal("2. D", Order(state, "#. D"));
		Assert.Equal("5. D", Order(state, "#. D"));
	}

	[Fact]
	public void TheTextIsKeptWithTheTemplateWithoutWhatItMayNotHold()
	{
		CGameState state = State(out CCountry germany);
		Assert.Equal("#. Sturm", CDivisionNames.Clean(" #. \"Sturm\"{\n}§ "));
		// Windows-1252's letters where Latin-1 has controls, as the box holds them: a S with a caron, an oe, a dash.
		Assert.Equal("#. \u008Akoda \u009C \u0096", CDivisionNames.Clean("#. \u008Akoda\u007F \u009C \u0096\t"));
		CCommand sent = CWire.Read(CWire.Write(new CSetDivisionNamesCommand(Ger, 3, "#. Sturm", 5)), state);
		Assert.True(sent.MayExecute(state));
		sent.Execute(state);
		Assert.Equal("#. Sturm", germany.Templates[3].NameScheme);
		Assert.Equal("5. Sturm", Order(state, "#. Sturm"));
		// The brigades saved anew leave the names, and a count not named stays.
		new CSetTemplateCommand(Ger, 3, Two).Execute(state);
		new CSetDivisionNamesCommand(Ger, 3, "#. Sturm", CSetDivisionNamesCommand.CountAsItIs).Execute(state);
		Assert.Equal("#. Sturm", germany.Templates[3].NameScheme);
		Assert.Equal("6. Sturm", Order(state, "#. Sturm"));
		Assert.False(new CSetDivisionNamesCommand(Ger, 3, "\"", 0).MayExecute(state));
		Assert.False(new CSetDivisionNamesCommand(Ger, 12, "D", 0).MayExecute(state));
		Assert.False(new CSetDivisionNamesCommand(Ger, 3, "D", -1).MayExecute(state));
		Assert.Equal(CDivisionNames.MostCharacters, CDivisionNames.Clean(new string('a', 100)).Length);
	}

	[Fact]
	public void AFaithfulGameKnowsNothingOfIt()
	{
		CGameState state = State(out CCountry germany, enhanced: false);
		Assert.Equal("1st Inf Division", Order(state, "#. D"));
		Assert.False(new CSetDivisionNamesCommand(Ger, 0, "#. D", 1).MayExecute(state));
		Assert.Empty(germany.DivisionNameCounters);
	}

	[Fact]
	public void EachDivisionOfALineTakesTheNextNumber()
	{
		CGameState state = State(out CCountry germany);
		Assert.Equal("1. D", Order(state, "#. D", size: 3));
		Assert.Equal("2. D", Order(state, "#. D"));
		CConstruction line = germany.Constructions[0];
		line.Progress = line.Duration;
		CBuildQueue.Deliver(state, germany, line);
		Assert.Equal("1. D", germany.Deployments[0].Name);
		Assert.Equal("3. D", line.Name);
	}

	[Fact]
	public void ASaveHoldsTheTextsTheCountsAndWhatALineIsNamedBy()
	{
		CGameState state = State(out CCountry germany);
		var writer = new CSaveTextWriter();
		CSaveDivisionNames.Write(writer, state, germany);
		Assert.Equal("", writer.Text);

		germany.Templates[3].NameScheme = "#. Sturm = D";
		Order(state, "#. Sturm = D", size: 2);
		Order(state, "Panzer Lehr");
		CSaveDivisionNames.Write(writer, state, germany);
		CGameState loadedState = State(out CCountry loaded);
		loaded.DivisionNameCounters["old"] = 7;
		var warnings = new List<string>();
		CSaveDivisionNames.Read(loaded, ClausewitzParser.Parse(writer.Text), warnings.Add);
		Assert.Empty(warnings);
		Assert.Equal("#. Sturm = D", loaded.Templates[3].NameScheme);
		Assert.Equal(germany.DivisionNameCounters, loaded.DivisionNameCounters);

		CSaveDivisionNames.Read(loaded, ClausewitzParser.Parse(
			"openhoi_division_names={ template={ place=40 names=\"x\" } counter={ names=\"#\" next=-3 } }"), warnings.Add);
		Assert.Single(warnings);
		Assert.Equal(1, loaded.DivisionNameCounters["#"]);

		var queue = new CSaveTextWriter();
		CSaveLines.WriteQueue(queue, state, germany);
		Assert.Contains("openhoi_name_scheme=\"#. Sturm = D\"", queue.Text);
	}

	[Fact]
	public void TheBoxShowsTheNextNameAndTakesNothing()
	{
		CGameState state = State(out CCountry germany);
		CSubUnitType infantry = state.SubUnitTypes["infantry_brigade"];
		var design = new[] { infantry, infantry };
		germany.UnitNames["infantry_brigade"] = new CUnitNameList(new[] { "Grossdeutschland", "Hermann" });
		Assert.Equal((0, ""), CDivisionNaming.Next(state, germany, "#. D", Array.Empty<CSubUnitType>()));
		// The country's own, from its list and then by number: what is shown is what the order then takes.
		foreach (string name in new[] { "Grossdeutschland", "Hermann", "1st Inf Division" })
		{
			Assert.Equal(name, CDivisionNaming.Next(state, germany, "", design).Name);
			Assert.Equal(name, CDivisionNaming.Next(state, germany, "", design).Name);
			Assert.Equal(name, Order(state, ""));
		}
		Assert.Equal("7 Inf Brigade", CDivisionNaming.Next(state, germany, "", new[] { infantry }).Name);
		Assert.Equal((1, "1. D"), CDivisionNaming.Next(state, germany, "#. D", design));
		Assert.Equal((9, "9. D"), CDivisionNaming.Next(state, germany, "#. D", design, first: 9));
		Assert.Equal("1. D", Order(state, "#. D"));
		Assert.Equal((2, "2. D"), CDivisionNaming.Next(state, germany, "#. D", design, first: 1));
		Assert.Equal("Next: 2. D", CDivisionNaming.NextLine(_ => "Next: $NAME$", "2. D"));
	}

	[Theory]
	[InlineData("", 0)]
	[InlineData("0", 0)]
	[InlineData("17", 17)]
	[InlineData("99999999999", 0)]
	public void TheNumberTypedIsRead(string typed, int number) => Assert.Equal(number, CDivisionNaming.First(typed));

	[Fact]
	public void ADivisionOfOneBrigadeTakesTheTextToo()
	{
		CGameState state = State(out CCountry germany);
		new COrderUnitCommand(Ger, new[] { ("infantry_brigade", "") }, size: 2, nameScheme: "#. Wache").Execute(state);
		CConstruction line = germany.Constructions[0];
		Assert.Equal("1. Wache", line.Name);
		line.Progress = line.Duration;
		CBuildQueue.Deliver(state, germany, line);
		Assert.Equal("1. Wache", germany.Deployments[0].Name);
		Assert.Equal("2. Wache", line.Name);
	}
}
