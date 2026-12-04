using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A mod's story pattern (<c>docs/mechanics/wiki.md</c>, section 6.10): an article of <c>script/openhoi/wiki/</c> with
/// <c>extends = "stories"</c>, whose Lua does the sifting and answers its stories; here its name, its rule as it
/// answered it, and no finding of its own - its stories are gathered on the frame's thread (<see cref="CWikiStoryMods"/>).
/// </summary>
public sealed class CWikiModStoryPattern : CWikiStoryPattern
{
	private readonly string _name;
	private readonly string _definition;

	public CWikiModStoryPattern(string file, string name, string definition)
	{
		Key = "mod-" + file.Replace('/', '-');
		_name = name;
		_definition = definition;
	}

	public override string Key { get; }

	public override string Name(CWikiWords w) => _name;

	public override string Definition(CWikiWords w) => _definition;

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts) => new();
}
