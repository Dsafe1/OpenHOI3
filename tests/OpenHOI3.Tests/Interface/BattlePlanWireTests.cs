using System.Linq;
using OpenHOI3.Content.BattlePlans;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Interface.BattlePlans;
using OpenHOI3.Sim.Plans;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Battle plans between machines, against <c>reversing/findings/FINDINGS-battleplans.md</c>, section 9: the changed plans of
/// the player's own sent with their place, applied by place on the other machines, and deleted by place.
/// </summary>
public class BattlePlanWireTests
{
	private const string Sample = "title=\"Fall Gelb\"\r\ncountry=\"GER\"\r\narrows_count=1\r\ncontrol_points=\r\n{\r\n0 0 5000 0 10000 2500 }\r\ntext=\"7. Panzer\"\r\n"
		+ "matrix_transforms=\r\n{\r\n3281167 1630639 }\r\nignore_smoothing=\r\n{\r\n-1 }\r\ntype=\r\n{\r\nba_1 }\r\ncolor=\r\n{\r\n2 }\r\n"
		+ "icons_count=0\r\ntexts_count=0\r\nis_battle_plan_shared=yes\r\nborders_count=0\r\n";

	private static CBattlePlan Plan() => CBattlePlanFile.Read(ClausewitzParser.Parse(Sample));

	[Fact]
	public void OnlyTheChangedPlansOfTheCountryGoAndAreMarkedUnchanged()
	{
		var book = new CBattlePlanBook();
		CBattlePlan first = Plan();
		CBattlePlan second = Plan();
		second.IsDirty = false;
		CBattlePlan third = Plan();
		book.Add(first);
		book.Add(second);
		book.Add(third);
		var other = Plan();
		other.Country = "ITA";
		book.Add(other);

		var lines = CBattlePlanWire.DueSends(book, "GER");
		Assert.Equal(2, lines.Count);
		Assert.StartsWith("s GER 0 ", lines[0]);
		Assert.StartsWith("s GER 2 ", lines[1]);
		Assert.False(first.IsDirty);
		Assert.False(third.IsDirty);
		Assert.Empty(CBattlePlanWire.DueSends(book, "GER"));
	}

	[Fact]
	public void APlanSentArrivesWholeAtTheEndAndShown()
	{
		var sender = new CBattlePlanBook();
		CBattlePlan sent = Plan();
		sent.IsVisible = false;
		sender.Add(sent);
		string line = CBattlePlanWire.DueSends(sender, "GER").Single();

		var receiver = new CBattlePlanBook();
		Assert.True(CBattlePlanWire.Apply(receiver, line));
		CBattlePlan got = receiver.Of("GER").Single();
		Assert.Equal("Fall Gelb", got.Title);
		Assert.True(got.IsShared);
		Assert.True(got.IsVisible);
		Assert.False(got.IsDirty);
		Assert.Equal("7. Panzer", got.Arrows.Single().Label);
		Assert.Equal(3, got.Arrows.Single().Points.Count);
	}

	[Fact]
	public void APlanSentAgainReplacesTheOneAtItsPlaceKeepingItsShowing()
	{
		var sender = new CBattlePlanBook();
		CBattlePlan plan = Plan();
		sender.Add(plan);
		var receiver = new CBattlePlanBook();
		CBattlePlanWire.Apply(receiver, CBattlePlanWire.DueSends(sender, "GER").Single());
		CBattlePlan kept = receiver.Of("GER").Single();
		kept.IsVisible = false;

		plan.Title = "Fall Rot";
		plan.IsShared = false;
		plan.Arrows.Clear();
		plan.IsDirty = true;
		Assert.True(CBattlePlanWire.Apply(receiver, CBattlePlanWire.DueSends(sender, "GER").Single()));
		Assert.Same(kept, receiver.Of("GER").Single());
		Assert.Equal("Fall Rot", kept.Title);
		Assert.False(kept.IsShared);
		Assert.Empty(kept.Arrows);
		Assert.False(kept.IsVisible);
	}

	[Fact]
	public void ADeletionTakesThePlanAtItsPlaceOut()
	{
		var book = new CBattlePlanBook();
		CBattlePlan first = Plan();
		CBattlePlan second = Plan();
		book.Add(first);
		book.Add(second);
		Assert.True(CBattlePlanWire.Apply(book, CBattlePlanWire.Delete("GER", 0)));
		Assert.Same(second, book.Of("GER").Single());
		Assert.False(CBattlePlanWire.Apply(book, CBattlePlanWire.Delete("GER", 5)));
	}

	[Fact]
	public void ALineThatCannotBeReadChangesNothing()
	{
		var book = new CBattlePlanBook();
		Assert.False(CBattlePlanWire.Apply(book, "s GER 0 not-base64!"));
		Assert.False(CBattlePlanWire.Apply(book, "s GER"));
		Assert.False(CBattlePlanWire.Apply(book, "x GER 0"));
		Assert.Empty(book.Of("GER"));
	}
}
