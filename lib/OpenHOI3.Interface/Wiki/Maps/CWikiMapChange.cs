namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A province changing at an hour, in a <see cref="CWikiMapChanges"/> layer: its shade, its holder - a country's tag, empty
/// for nobody - and its holder's side (numbered from 1 as the scene's <see cref="CWikiMapScene.Sides"/>, 0 none) from then.
/// </summary>
public readonly record struct CWikiMapChange(long Hour, int Province, CWikiMapShade Shade, string Holder, int Side);
