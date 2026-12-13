using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// A faction's members in a save: written in their order, the leader first, and seated again in the file's order by a
/// load, so that a game saved and loaded keeps its leaders (<c>docs/mechanics/savegame.md</c>, section 14).
/// </summary>
public class FactionSaveTests
{
	private static readonly CCountryTag Rom = new("ROM");
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Ita = new("ITA");
	private static readonly CCountryTag Jap = new("JAP");

	/// <summary>Romania before Germany in the countries' order, as a country joining late may stand.</summary>
	private static CGameState State()
	{
		CCountry Country(CCountryTag tag) => new() { Tag = tag, Name = tag.Value, DefinitionFile = "" };
		var provinces = new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) };
		return new CGameState(new CDate(1936, 1, 1), provinces, new[] { Country(Rom), Country(Ger), Country(Ita), Country(Jap) });
	}

	/// <summary>The Axis of Germany, Italy and Japan, joined in that order.</summary>
	private static CGameState Axis()
	{
		CGameState state = State();
		foreach (CCountryTag tag in new[] { Ger, Ita, Jap })
		{
			CFactionMembership.Join(state, state.Country(tag)!, "axis");
		}
		return state;
	}

	private static CCountryTag[] Members(CGameState state) =>
		CCountryLists.FactionMembers(state, "axis").Select(member => member.Tag).ToArray();

	/// <summary>The game written and its <c>faction</c> block read into a fresh one, as a load does.</summary>
	private static CGameState SavedAndLoaded(CGameState state)
	{
		ClausewitzNode node = ClausewitzParser.Parse(CSaveWriter.Write(state)).Get("faction")!;
		CGameState loaded = State();
		CSaveLoader.ClearUnread(loaded);
		CSaveLoader.ReadFactions(loaded, node);
		return loaded;
	}

	[Fact]
	public void A_member_put_at_the_front_is_written_first_and_leads_after_the_load()
	{
		CGameState state = Axis();
		// Germany goes into exile, and Japan, the biggest of the others, is put at the front (war.md, section 14).
		CFactionMembership.MoveToFront(state, state.Country(Jap)!);
		Assert.Equal(Jap, COfferRules.Leader(state, "axis"));

		Assert.Contains("axis=\r\n{\r\n\tprogress=0.000\r\n\tcountry=\"JAP\"\r\n\tcountry=\"GER\"\r\n\tcountry=\"ITA\"\r\n}", CSaveWriter.Write(state));
		CGameState loaded = SavedAndLoaded(state);
		Assert.Equal(new[] { Jap, Ger, Ita }, Members(loaded));
		Assert.Equal(Jap, COfferRules.Leader(loaded, "axis"));
	}

	[Fact]
	public void A_late_joiner_earlier_in_the_countries_order_stays_at_the_back()
	{
		CGameState state = Axis();
		CFactionMembership.Join(state, state.Country(Rom)!, "axis");

		CGameState loaded = SavedAndLoaded(state);
		// Written in the countries' order, Romania would have led after the load.
		Assert.Equal(new[] { Ger, Ita, Jap, Rom }, Members(loaded));
		Assert.Equal(Ger, COfferRules.Leader(loaded, "axis"));
	}

	[Fact]
	public void A_leader_that_left_and_came_back_stays_behind_and_a_second_round_trip_keeps_the_order()
	{
		CGameState state = Axis();
		CFactionMembership.Leave(state, state.Country(Ger)!);
		CFactionMembership.Join(state, state.Country(Ger)!, "axis");
		Assert.Equal(Ita, COfferRules.Leader(state, "axis"));

		CGameState loaded = SavedAndLoaded(state);
		Assert.Equal(new[] { Ita, Jap, Ger }, Members(loaded));
		Assert.Equal(new[] { Ita, Jap, Ger }, Members(SavedAndLoaded(loaded)));
	}

	[Fact]
	public void After_a_load_a_joiner_sits_behind_and_one_put_at_the_front_before_every_member()
	{
		CGameState state = Axis();
		CFactionMembership.MoveToFront(state, state.Country(Jap)!);
		CGameState loaded = SavedAndLoaded(state);

		CFactionMembership.Join(loaded, loaded.Country(Rom)!, "axis");
		Assert.Equal(new[] { Jap, Ger, Ita, Rom }, Members(loaded));
		CFactionMembership.MoveToFront(loaded, loaded.Country(Ita)!);
		Assert.Equal(new[] { Ita, Jap, Ger, Rom }, Members(loaded));
	}

	[Fact]
	public void A_load_drops_the_seats_the_history_gave_and_seats_the_saves_members_alone()
	{
		CGameState state = Axis();
		// The world a save is loaded over: Romania seated by its history's late join, ahead of nobody the save names.
		CGameState loaded = State();
		loaded.Country(Rom)!.Faction = "axis";
		loaded.Country(Rom)!.FactionSeat = ++loaded.LastFactionSeat;
		CSaveLoader.ClearUnread(loaded);
		CSaveLoader.ReadFactions(loaded, ClausewitzParser.Parse(CSaveWriter.Write(state)).Get("faction")!);

		Assert.Equal(new[] { Ger, Ita, Jap }, Members(loaded));
		Assert.Equal(0, loaded.Country(Rom)!.FactionSeat);
		Assert.Equal(3, loaded.LastFactionSeat);
	}
}
