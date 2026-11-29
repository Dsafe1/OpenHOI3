using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A build queue line's cancel with Ctrl, against <c>reversing/findings/FINDINGS-buildingqueue.md</c>, section A.5.1:
/// the lines of the same kind with no more progress than the one pressed.
/// </summary>
public class BuildQueueCancelTests
{
	private static readonly CCountryTag Germany = new("GER");
	private static readonly CBuilding AntiAir = new(4, "anti_air", 10, "", CFixedPoint.Zero);
	private static readonly CBuilding Industry = new(0, "industry", 10, "industry", CFixedPoint.One);
	private static readonly CSubUnitType Infantry = new("infantry_brigade", EUnitBranch.Land);
	private static readonly CSubUnitType Artillery = new("artillery_brigade", EUnitBranch.Land);

	private static int _id;

	private static CConstruction Building(CBuilding building, long progress) =>
		new(Germany) { Id = ++_id, Building = building, Progress = new CFixedPoint(progress) };

	private static CConstruction Convoy(bool escorts, long progress) =>
		new(Germany) { Id = ++_id, IsConvoy = true, IsEscorts = escorts, Progress = new CFixedPoint(progress) };

	private static CConstruction Unit(long progress, params CSubUnitType[] brigades)
	{
		var line = new CConstruction(Germany) { Id = ++_id, Progress = new CFixedPoint(progress) };
		foreach (CSubUnitType type in brigades)
		{
			line.Brigades.Add(new CBrigadeOrder(type));
		}
		return line;
	}

	[Fact]
	public void TheSameBuildingWithNoMoreProgressInAnyProvince()
	{
		CConstruction pressed = Building(AntiAir, 3000);
		CConstruction behind = Building(AntiAir, 1000);
		CConstruction level = Building(AntiAir, 3000);
		CConstruction ahead = Building(AntiAir, 3001);
		CConstruction factory = Building(Industry, 0);
		var queue = new List<CConstruction> { ahead, behind, factory, pressed, level };
		Assert.Equal(new[] { behind, pressed, level }, CBuildQueueCancel.Matching(queue, pressed));
	}

	[Fact]
	public void AConvoyLineTakesOnlyItsOwnOfTransportsOrEscorts()
	{
		CConstruction pressed = Convoy(escorts: true, 500);
		CConstruction transports = Convoy(escorts: false, 0);
		CConstruction escorts = Convoy(escorts: true, 0);
		CConstruction factory = Building(Industry, 0);
		Assert.Equal(new[] { pressed, escorts }, CBuildQueueCancel.Matching(new[] { pressed, transports, escorts, factory }, pressed));
	}

	[Fact]
	public void AUnitLineTakesTheSameBrigadeTypesInTheSameOrder()
	{
		CConstruction pressed = Unit(2000, Infantry, Infantry, Artillery);
		CConstruction same = Unit(0, Infantry, Infantry, Artillery);
		CConstruction reordered = Unit(0, Artillery, Infantry, Infantry);
		CConstruction shorter = Unit(0, Infantry, Infantry);
		CConstruction convoy = Convoy(escorts: false, 0);
		Assert.Equal(new[] { pressed, same },
			CBuildQueueCancel.Matching(new[] { pressed, same, reordered, shorter, convoy }, pressed));
	}

	[Fact]
	public void TheLineAloneWhereNothingElseMatches()
	{
		CConstruction pressed = Building(AntiAir, 0);
		Assert.Equal(new[] { pressed }, CBuildQueueCancel.Matching(new[] { Building(Industry, 0), pressed }, pressed).ToArray());
	}

	[Fact]
	public void TheTextsAreTheOriginalsWithTheCountForSeveral()
	{
		var texts = new Dictionary<string, string>
		{
			["CONFIRM_CANCEL_CONSTRUCTION_TITLE"] = "Cancel Construction?",
			["CONFIRM_CANCEL_CONSTRUCTION_DESC"] = "Are you sure you wish to cancel this construction?",
			["CANCEL_MULTI_CONSTRUCTIONS_PROMPT"] = "Are you sure that you want to cancel §Y$NUM$§! constructions?",
		};
		string Localise(string key) => texts[key];
		Assert.Equal("Cancel Construction?", CBuildQueueCancel.ConfirmTitle(Localise));
		Assert.Equal("Are you sure you wish to cancel this construction?", CBuildQueueCancel.ConfirmDescription(Localise));
		Assert.Equal("Are you sure that you want to cancel §Y4§! constructions?", CBuildQueueCancel.MultiPrompt(Localise, 4));
	}
}
