using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A story pattern (<c>docs/mechanics/wiki.md</c>, section 4b): a query over the record, with roles - a unit, a province,
/// two commanders - and limits in time, every match a <see cref="CWikiStory"/>. Its definition is printed wherever a story
/// of it is told, so a word like "return" says exactly what it means. The engine's are each a class; a mod's are Lua
/// (<see cref="CWikiModStoryPattern"/>).
/// </summary>
public abstract class CWikiStoryPattern
{
	/// <summary>Its word in an address, <c>wiki://stories/return</c>: letters, digits and dashes.</summary>
	public abstract string Key { get; }

	/// <summary>Its list's title: "Returns".</summary>
	public abstract string Name(CWikiWords w);

	/// <summary>What a match is, in a sentence or two: the rule its stories are found by, printed with each.</summary>
	public abstract string Definition(CWikiWords w);

	/// <summary>Whether its stories are told on the pages they are about, a section each; false where another chapter tells them.</summary>
	public virtual bool OnSubjectPages => true;

	/// <summary>Every match in the record, in the order they came to their point.</summary>
	public abstract List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts);

	/// <summary>
	/// Every match in the record, as <see cref="Find(CWikiRecord, CWikiStoryFacts)"/> finds them, found again only where the
	/// changes since the sifting kept in <paramref name="growth"/> reach, and what this sifting keeps put in it
	/// (<see cref="CWikiStoryGrowth"/>). A pattern that keeps nothing sifts the record whole.
	/// </summary>
	public virtual List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts, CWikiStoryGrowth growth) => Find(r, facts);

	/// <summary>
	/// The kinds of page its stories are about (<see cref="CWikiStory.Subjects"/>), so that a page of another kind does not
	/// sift it for the stories it tells; null for any kind. A story naming a page of a kind not listed would go untold on
	/// it - <c>WikiStoriesTests</c> checks the engine's.
	/// </summary>
	public virtual IReadOnlyCollection<EWikiKind>? SubjectKinds => null;

	/// <summary>
	/// Whether its stories are trivia - a streak, a run - told in the Trivia chapter of the pages they are about rather than
	/// in their body (<see cref="CWikiTrivia"/>): what reads as sport stays out of a page's body.
	/// </summary>
	public virtual bool Trivia => false;
}
