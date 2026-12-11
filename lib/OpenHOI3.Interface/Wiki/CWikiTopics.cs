using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The articles on one subject across every country (<c>docs/mechanics/wiki.md</c>, section 4, <i>Topics</i>):
/// <c>wiki://topic/mobilisation</c>, <c>wiki://topic/neutrals</c>, <c>wiki://topic/production</c> - each its own class.
/// </summary>
public static class CWikiTopics
{
	/// <summary>The topics, in the order the lists' index gives them.</summary>
	public static readonly string[] Keys = { "mobilisation", "neutrals", "production" };

	public static CWikiAddress Address(string key) => new(EWikiKind.Topic, key);

	public static CWikiPage? Build(CWikiRecord r, string key, CWikiAccess? access = null) => key.ToLowerInvariant() switch
	{
		"mobilisation" => CWikiMobilisationPage.Build(r, access),
		"neutrals" => CWikiNeutralsPage.Build(r, access),
		"production" => CWikiProductionPage.Build(r, access),
		_ => null,
	};

	/// <summary>A topic's title, or null for a key of none.</summary>
	public static string? Title(CWikiWords w, string key) => key switch
	{
		"mobilisation" => CWikiMobilisationPage.Title(w),
		"neutrals" => CWikiNeutralsPage.Title(w),
		"production" => CWikiProductionPage.Title(w),
		_ => null,
	};

	/// <summary>Each topic as a link, for an index.</summary>
	public static List<List<CWikiRun>> Links(CWikiWords w)
	{
		var links = new List<List<CWikiRun>>();
		foreach (string key in Keys)
		{
			links.Add(new List<CWikiRun> { new(Title(w, key)!, Address(key)) });
		}
		return links;
	}
}
