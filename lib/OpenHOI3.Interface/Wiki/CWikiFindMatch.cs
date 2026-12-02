using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A place a text was found on a page (<see cref="CWikiFind"/>): the part whose text holds it - a list of runs, a page,
/// a section, a block, a fold, an infobox row, an entry or a run, by reference - and which of its texts; where in that
/// text it starts and how long it is, in the text's own characters (a list of runs read as their texts one after
/// another, a run shown as a flag alone counting for nothing); and what has to be open for it to be seen, outermost
/// first: the folds it is in, the timeline or list whose capped rest it is in, the table it is a row of (with
/// <see cref="Row"/>; whether the row is past the cap hangs on the table's sort, which is the window's), and the entry
/// or run whose longer text it is in.
/// </summary>
public sealed record CWikiFindMatch(object Holder, EWikiFindIn In, int Start, int Length, IReadOnlyList<object> Opens, int Row = -1);
