using System;
using OpenHOI3.Content.BattlePlans;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Plans;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Content;

/// <summary>A battle plan's text colours in a save, as <c>docs/mechanics/battleplans.md</c>, section 12, has them.</summary>
public class BattlePlanSaveTests
{
	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void Text_colours_are_in_an_enhanced_save_and_not_in_a_faithful_one(bool enhanced)
	{
		var state = new CGameState(new CDate(1940, 5, 10), new[] { new CProvince(0, "", isSea: false) },
			new[] { new CCountry { Tag = new CCountryTag("GER"), Name = "Germany", DefinitionFile = "" } });
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		var plan = new CBattlePlan { Title = "Gelb", Country = "GER", IsLive = true };
		plan.Texts.Add(new CPlanText { Text = "Sedan", Colour = 2 });
		state.BattlePlansToSave = () => new[] { plan };

		string save = CSaveWriter.Write(state);
		CPlanText read = Assert.Single(CBattlePlanFile.Read(ClausewitzParser.Parse(save).Get("battle_plan")!).Texts);
		Assert.Equal("Sedan", read.Text);
		Assert.Equal(enhanced ? 2 : null, read.Colour);
		Assert.Equal(enhanced, save.Contains("openhoi_text_colors"));
		// The plan being played keeps its colour either way.
		Assert.Equal(2, plan.Texts[0].Colour);
	}
}
