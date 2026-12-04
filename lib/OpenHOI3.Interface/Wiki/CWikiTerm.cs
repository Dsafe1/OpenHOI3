namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A holder's term in a post (<see cref="CWikiOffices"/>): the minister by his country's number, the hour he took it - -1
/// for one in office as the record began - and the hour he left it, -1 while he holds it.
/// </summary>
public sealed record CWikiTerm(int Minister, long From, long To);
