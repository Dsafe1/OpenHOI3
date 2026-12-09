namespace OpenHOI3.Interface.Wiki;

/// <summary>How a filter's choices are drawn (<see cref="CWikiFilterGroup"/>): a row of buttons, or a list that drops down.</summary>
public enum EWikiFilterStyle
{
	/// <summary>Each choice a small button in a row, the one chosen marked: for a few short choices.</summary>
	Chips,
	/// <summary>A box naming the choice made that drops down the choices: for many, or long ones.</summary>
	Menu,
}
