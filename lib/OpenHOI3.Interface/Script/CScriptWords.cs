using System;
using System.Globalization;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Script;

/// <summary>
/// What every line a condition or an effect writes of itself draws on: the localisation, the game,
/// the country the text is shown to, and the original's ways of writing a name and a number. See
/// <c>docs/mechanics/scripttext.md</c>, section 2.
/// </summary>
public sealed class CScriptWords
{
	public CScriptWords(Func<string, string> localise, CGameState state, CCountryTag? player)
	{
		Localise = localise;
		State = state;
		Player = player;
	}

	/// <summary>A key's text; a key no table has is the key itself, and one of no length nothing.</summary>
	public Func<string, string> Localise { get; }

	public CGameState State { get; }

	/// <summary>The country the text is shown to, which a scope of effects does not name.</summary>
	public CCountryTag? Player { get; }

	/// <summary>
	/// Whether a list a text would cut short is written whole: Alt held, where the text is shown. Asked as the text
	/// is made, and nothing where nobody says.
	/// </summary>
	public Func<bool>? ShowAll { get; init; }

	/// <summary>
	/// The day a text counts from - "until 21 January, 1937" - where it is not the game's today: the Wiki's, telling an
	/// event answered long ago as it was worded on the day.
	/// </summary>
	public CDate? Today { get; init; }

	/// <summary>
	/// The country a decision with a target is offered against (<c>events.md</c>, section 9.1), which a scope of conditions
	/// on <c>FROM</c> is then called by; null anywhere else, where it has the original's word.
	/// </summary>
	public CCountryTag? Target { get; init; }

	public const string Yellow = "§Y";
	public const string White = "§W";
	public const string Red = "§R";
	public const string Green = "§G";

	/// <summary>A key's text with its places filled.</summary>
	public string T(string key, params (string Key, string Value)[] values)
	{
		return CTextTemplate.Fill(Localise(key), values);
	}

	/// <summary>A name in yellow and back to white.</summary>
	public static string InYellow(string text)
	{
		return Yellow + text + White;
	}

	/// <summary>
	/// A name the original colours by asking for it as a key: no table has it, so it is itself.
	/// </summary>
	public string Nested(string text)
	{
		return Localise(text);
	}

	/// <summary>A country's name, or its tag where no country has it, or nothing for none.</summary>
	public string Country(CCountryTag? tag)
	{
		if (tag is null)
		{
			return "";
		}
		return State.Country(tag)?.Name ?? tag.Value.Value;
	}

	public string Province(int id)
	{
		string name = State.Province(id).Name;
		// Told as written, a province is named as the map names it - a name an event gave it since may not have been its
		// name then, which nothing records - and by its key where that is not its name now.
		string key = "PROV" + id.ToString(CultureInfo.InvariantCulture);
		return AsWritten && id > 0 && Localise(key) != name ? key : name;
	}


	/// <summary>A whole number, cut toward nought.</summary>
	public static string Whole(CFixedPoint value)
	{
		return (value.Raw / CFixedPoint.Scale).ToString(CultureInfo.InvariantCulture);
	}

	public static string Whole(long value)
	{
		return value.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>Cut to so many places.</summary>
	public static string Cut(CFixedPoint value, int places)
	{
		return CNumberText.Format(value, places);
	}

	/// <summary>As many places as it needs.</summary>
	public static string Trimmed(CFixedPoint value)
	{
		return CNumberText.Trimmed(value);
	}

	/// <summary>A share as a percentage: a hundred times the value.</summary>
	public static CFixedPoint Percent(CFixedPoint value)
	{
		return new CFixedPoint(value.Raw * 100);
	}

	/// <summary>
	/// Whether effects are told as their script writes them, of no game but their own words: the Wiki's, telling an option
	/// chosen long ago (<c>docs/mechanics/wiki.md</c>, section 4, <i>Event</i>; <c>scripttext.md</c>, section 4). A line the
	/// original leaves out where the effect would change nothing in the game as it stands is said all the same; a figure the
	/// game would scale is the script's own; and an effect whose words would need the game as it stands - the provinces or
	/// countries a block runs over, a scope or a country found from the game or from FROM, a figure read from it - is
	/// written as the script writes it (<see cref="CEffectScript.Written"/>). False for every text the game shows.
	/// </summary>
	public bool AsWritten { get; init; }

	/// <summary>The hour of <see cref="Today"/>, for a modifier's "until": the game's hour where none is given.</summary>
	public int? TodayHour { get; init; }

	/// <summary>
	/// The Wiki's own phrases, for the lines whose original words leave a reader guessing (<see cref="CEffectProse"/>): a
	/// key and its English, the localisation's text where it has the key, its places unfilled. Null for every text the game
	/// shows, which keeps the original's words.
	/// </summary>
	public Func<string, string, string>? Prose { get; init; }

	/// <summary>One of <see cref="Prose"/>'s phrases with its places filled.</summary>
	public string P(string key, string english, params (string Key, string Value)[] values)
	{
		return CTextTemplate.Fill(Prose is null ? english : Prose(key, english), values);
	}
}
