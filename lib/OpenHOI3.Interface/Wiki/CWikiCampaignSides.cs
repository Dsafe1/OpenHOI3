using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A campaign's two sides as its page and its map name them (<c>docs/mechanics/wiki.md</c>, section 4, <i>Campaign</i>),
/// by the rule a war's page names its sides by (<see cref="CWikiBelligerents"/>): a side of more than one country by its
/// faction where every country of it was in that faction at the hour its result was settled and none of the other side's
/// was - as its Result names the winner (<see cref="CWikiCampName.Faction"/>), so that a page reading "Victory for the Axis"
/// never says "Italy's side" beside it - else by its leader in the campaign; a side of one country by the country.
/// </summary>
public sealed class CWikiCampaignSides
{
	private readonly CWikiRecord _r;
	private readonly string _faction1, _faction2;

	public CWikiCampaignSides(CWikiRecord r, List<string> side1, string lead1, List<string> side2, string lead2, long hour)
	{
		_r = r;
		Side1 = side1;
		Side2 = side2;
		Lead1 = lead1;
		Lead2 = lead2;
		Hour = hour;
		_faction1 = CWikiCampName.Faction(r, side1, hour, side2);
		_faction2 = CWikiCampName.Faction(r, side2, hour, side1);
	}

	/// <summary>The countries of each side, its leader first.</summary>
	public List<string> Side1 { get; }
	public List<string> Side2 { get; }

	/// <summary>Each side's leader in the campaign.</summary>
	public string Lead1 { get; }
	public string Lead2 { get; }

	/// <summary>The hour the sides' factions are read at: the hour its result was settled (<see cref="CWikiCampaignResult.COutcome.Hour"/>).</summary>
	public long Hour { get; }

	public List<string> Side(int side) => side == 1 ? Side1 : Side2;

	private string Lead(int side) => side == 1 ? Lead1 : Lead2;

	/// <summary>The faction a side is named by, its key; empty where it is named by its leader or its one country.</summary>
	public string Faction(int side) => side == 1 ? _faction1 : _faction2;

	/// <summary>A side of one country: that country, else its leader where the side has none listed.</summary>
	private string Alone(int side) => Side(side).Count == 1 ? Side(side)[0] : Lead(side);

	/// <summary>
	/// A side in running text: "the Axis' side", "Italy's side", or the country alone where it fought alone - "Greece". A
	/// side, as a war's page has it, so that "it" follows whether a faction's name is plural or not.
	/// </summary>
	public List<CWikiRun> Name(int side, bool capital = false)
	{
		if (Side(side).Count <= 1)
		{
			return CWikiWarPage.Named(_r, Alone(side), capital);
		}
		if (Faction(side).Length > 0)
		{
			List<CWikiRun> runs = CWikiWarSide.Possessive(_r, (Lead(side), Faction(side)));
			return capital ? CWikiLinks.Capitalised(runs) : runs;
		}
		return _r.Words.Runs("WIKI_COUNTRYS_SIDE", "$C$'s side", ("C", CWikiWarPage.Named(_r, Lead(side), capital)));
	}

	/// <summary>The same as plain text: for a note.</summary>
	public string Text(int side) => string.Concat(Name(side).Select(run => run.Text));

	/// <summary>A side as a chart's legend, a map's key or a table's total names it: "Axis", "Italy and allies", or the country alone.</summary>
	public string Label(int side)
	{
		if (Side(side).Count <= 1)
		{
			return _r.Country(Alone(side));
		}
		return Faction(side).Length > 0 ? CWikiWords.Capital(CWikiWarSide.FactionName(_r.Words, Faction(side)))
			: _r.Words.Text("WIKI_SIDE_AND_ALLIES", "$C$ and allies", ("C", _r.Country(Lead(side))));
	}

	/// <summary>A side as the object of a map key's phrase: "the Axis", "the United Kingdom and allies", "Greece".</summary>
	public string Noun(int side)
	{
		if (Side(side).Count <= 1)
		{
			return CWikiWarPage.NameText(_r, Alone(side));
		}
		return Faction(side).Length > 0 ? _r.Words.Text("WIKI_THE_FACTION", "the $F$", ("F", CWikiWarSide.FactionName(_r.Words, Faction(side))))
			: _r.Words.Text("WIKI_SIDE_AND_ALLIES", "$C$ and allies", ("C", CWikiWarPage.NameText(_r, Lead(side))));
	}
}
