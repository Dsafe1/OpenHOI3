namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// One layer of a map scene (<c>docs/mechanics/wiki.md</c>, section 5a): fills, borders, or a list of paths, arrows,
/// markers or labels (<see cref="CWikiMapItems{T}"/>). A renderer draws the kinds it knows and skips the rest, so a page
/// may add a kind of layer before every renderer draws it.
/// </summary>
public abstract class CWikiMapLayer
{
}
