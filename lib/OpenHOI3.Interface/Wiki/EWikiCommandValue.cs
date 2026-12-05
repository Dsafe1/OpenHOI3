namespace OpenHOI3.Interface.Wiki;

/// <summary>What a parameter of a URL command takes (<see cref="CWikiCommands"/>), which is what it is checked as.</summary>
public enum EWikiCommandValue
{
	/// <summary>A page's address as the Wiki writes it, with or without <c>wiki://</c>, a past day after an <c>@</c>.</summary>
	Page,

	/// <summary>A whole number from 1 - a table's, a chart's or a map's place on its page, a column, a step.</summary>
	Number,

	/// <summary>One of the parameter's choices, case aside.</summary>
	Choice,

	/// <summary>A day, <c>1939-09-01</c>.</summary>
	Date,

	/// <summary>Any words: a table's caption.</summary>
	Text,
}
