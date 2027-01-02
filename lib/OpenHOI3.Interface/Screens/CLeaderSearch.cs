using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim.Leaders;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// An enhanced game's search in the window a leader is chosen in (<c>docs/mechanics/leaders.md</c>, section 12): two
/// windows the mod declares and the engine puts into the original's - a button that opens and shuts the search, and the
/// search, with a tick for names, one for traits, one for deployed leaders and a box to type in. While the search is
/// open and has something to look for, the list keeps only the leaders whose name, or the name of one of whose traits,
/// holds the text typed - in the order it had without the search. With deployed leaders ticked, it lists those who
/// command another unit as well, with that unit and where it is under the name, and choosing one moves him.
/// </summary>
public sealed class CLeaderSearch
{
	/// <summary>The window of the button that opens the search, put into the leader window where it is declared.</summary>
	public const string ButtonWindowName = "openhoi_leader_search_button";

	/// <summary>The button in it.</summary>
	public const string ButtonName = "search";

	/// <summary>The search, put into the leader window where it is declared, and shown while the button has it open.</summary>
	public const string WindowName = "openhoi_leader_search";

	/// <summary>The tick that has the names searched.</summary>
	public const string NamesName = "search_names";

	/// <summary>The tick that has the traits searched.</summary>
	public const string TraitsName = "search_traits";

	/// <summary>The tick that has leaders who command another unit listed too.</summary>
	public const string DeployedName = "search_deployed";

	/// <summary>The box the text is typed into.</summary>
	public const string TextName = "search_text";

	/// <summary>
	/// The window put into each row, where it is declared, that says under the name what the leader commands while
	/// deployed leaders are listed: <see cref="UnitName"/> and <see cref="LocationName"/>.
	/// </summary>
	public const string DeploymentWindowName = "openhoi_leader_deployment";

	/// <summary>The unit the row's leader commands.</summary>
	public const string UnitName = "deployed_unit";

	/// <summary>Where that unit is.</summary>
	public const string LocationName = "deployed_location";

	/// <summary>The button's tooltip, the mod's.</summary>
	public const string ButtonTipKey = "OPENHOI_LEADER_SEARCH_TIP";

	/// <summary>
	/// The window put into the leader window, where it is declared, that is shown while the list is narrowed:
	/// <see cref="ActiveTextName"/> and <see cref="ClearName"/>.
	/// </summary>
	public const string ActiveWindowName = "openhoi_leader_filter_active";

	/// <summary>The text that says what narrows the list, and to how many leaders.</summary>
	public const string ActiveTextName = "filter_text";

	/// <summary>The button that empties the search and turns every trait on.</summary>
	public const string ClearName = "filter_clear";

	/// <summary>That button's tooltip, the mod's.</summary>
	public const string ClearTipKey = "OPENHOI_LEADER_FILTER_CLEAR_TIP";

	/// <summary>The text while the search alone narrows the list, with <c>$SHOWN$</c> and <c>$ALL$</c>, the mod's.</summary>
	public const string ActiveSearchKey = "OPENHOI_LEADER_FILTER_SEARCH";

	/// <summary>The same while the trait filter alone does.</summary>
	public const string ActiveTraitsKey = "OPENHOI_LEADER_FILTER_TRAITS";

	/// <summary>The same while both do.</summary>
	public const string ActiveBothKey = "OPENHOI_LEADER_FILTER_BOTH";

	/// <summary>
	/// What <see cref="ActiveTextName"/> says: which of the two narrows the list, how many leaders it shows and how many
	/// it would show with neither; null while neither does, and the window is not shown.
	/// </summary>
	public static string? ActiveText(bool search, bool traits, int shown, int all, Func<string, string> localise)
	{
		if (!search && !traits)
		{
			return null;
		}
		string key = search && traits ? ActiveBothKey : search ? ActiveSearchKey : ActiveTraitsKey;
		return CTextTemplate.Fill(localise(key), ("SHOWN", shown.ToString(CultureInfo.InvariantCulture)),
			("ALL", all.ToString(CultureInfo.InvariantCulture)));
	}

	/// <summary>Whether the search is up; shut, it narrows nothing, and keeps what was typed for when it opens again.</summary>
	public bool Open { get; set; }

	/// <summary>What was typed.</summary>
	public string Text { get; set; } = "";

	/// <summary>Whether a leader's name is searched.</summary>
	public bool Names { get; set; } = true;

	/// <summary>Whether the names of a leader's traits are searched.</summary>
	public bool Traits { get; set; } = true;

	/// <summary>Whether leaders who command another unit are listed too.</summary>
	public bool Deployed { get; set; }

	/// <summary>
	/// Whether the search narrows the list: it is open, something other than spaces was typed, and at least one tick is
	/// on. With both ticks off there is nothing to look in, and the list is left whole.
	/// </summary>
	public bool Narrows => Open && Text.Trim().Length != 0 && (Names || Traits);

	/// <summary>
	/// Whether the list holds leaders who command another unit as well, each with what he commands under his name, and
	/// such a leader may be chosen - which takes him off that unit: the search is open and its tick is on.
	/// </summary>
	public bool ListsDeployed => Open && Deployed;

	/// <summary>The two lines under a deployed leader's name: his unit's name and where it is; both empty for one who commands nothing.</summary>
	public static (string Unit, string Location) Deployment(Sim.CGameState state, CLeader leader)
	{
		return leader.Unit is { } unit ? (unit.Name, CUnitPanelText.Location(state, unit)) : ("", "");
	}

	/// <summary>
	/// Whether a leader is kept: the text, its spaces at either end taken off, is found in his name where names are
	/// searched, or in the name of one of his traits where traits are - with no regard to capitals or accents, so that
	/// "muller" finds Müller. Every leader is kept where the search does not narrow.
	/// </summary>
	public bool Passes(CLeader leader, Func<string, string> localise)
	{
		if (!Narrows)
		{
			return true;
		}
		string text = Text.Trim();
		if (Names && Holds(leader.Name, text))
		{
			return true;
		}
		if (Traits)
		{
			foreach (CTrait trait in leader.Traits)
			{
				if (Holds(localise(trait.Key), text))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>The list with every leader the search does not keep taken out, the rest in their order.</summary>
	public void Narrow(List<CLeader> leaders, Func<string, string> localise)
	{
		if (Narrows)
		{
			leaders.RemoveAll(leader => !Passes(leader, localise));
		}
	}

	private static bool Holds(string within, string text) => CSearchMatch.Holds(within, text);
}
