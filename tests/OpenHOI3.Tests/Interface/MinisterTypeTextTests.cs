using System.Collections.Generic;
using OpenHOI3.Interface.Modifiers;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// What a minister personality does, against <c>reversing/findings/FINDINGS-topbartooltip.md</c>, section 10: its
/// modifier's values, then a decay line for each category it changes - BlackICE's <c>school_of_manoeuvre</c>, Ludwig
/// Beck's as chief of staff, among them.
/// </summary>
public class MinisterTypeTextTests
{
	private static readonly Dictionary<string, string> Texts = new()
	{
		["MODIFIER_COMBAT_MOVEMENT_SPEED"] = "Movement Speed",
		["MODIFIER_ORG_REGAIN"] = "Organisation Regain",
		["DECAY"] = "Decay",
		["mobile_practical"] = "Mobile Practical",
		["infantry_practical"] = "Infantry Practical",
		["land_doctrine_practical"] = "Land Doctrine Practical",
	};

	private static readonly CTechnologyCategory[] Categories =
	{
		new("infantry_practical", false), new("mobile_practical", false), new("land_doctrine_practical", false),
	};

	private static string Localise(string key) => Texts.GetValueOrDefault(key, key);

	private static CMinisterType Type(params (string Kind, string Value)[] values)
	{
		var modifier = new CModifier("school_of_manoeuvre");
		foreach ((string kind, string value) in values)
		{
			modifier.Set(kind, CFixedPoint.Parse(value));
		}
		return new CMinisterType(modifier);
	}

	[Fact]
	public void TheValuesThenABreakThenADecayLine()
	{
		CMinisterType type = Type(("combat_movement_speed", "0.2"), ("org_regain", "0.1"));
		type.Decay["mobile_practical"] = CFixedPoint.Parse("-0.075");
		Assert.Equal("Movement Speed: §G+20.0%§W\nOrganisation Regain: §G+10.0%§W\nMobile Practical Decay: §G-7.5%§W\n",
			CMinisterTypeText.AllValues(Localise, Categories, type));
	}

	[Fact]
	public void DecayLinesFollowTheCategoriesOrderAndARiseIsRedWithAPlus()
	{
		CMinisterType type = Type();
		type.Decay["land_doctrine_practical"] = CFixedPoint.Parse("0.1");
		type.Decay["infantry_practical"] = CFixedPoint.Parse("-0.25");
		Assert.Equal("Infantry Practical Decay: §G-25.0%§W\nLand Doctrine Practical Decay: §R+10.0%§W\n",
			CMinisterTypeText.AllValues(Localise, Categories, type));
	}

	[Fact]
	public void NoDecayLeavesTheValuesAsTheyWere()
	{
		CMinisterType type = Type(("org_regain", "0.1"));
		type.Decay["mobile_practical"] = CFixedPoint.Zero;
		Assert.Equal("Organisation Regain: §G+10.0%§W", CMinisterTypeText.AllValues(Localise, Categories, type));
	}
}
