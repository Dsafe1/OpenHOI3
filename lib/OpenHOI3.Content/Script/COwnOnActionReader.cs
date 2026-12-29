using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.Script;

/// <summary>
/// Reads <c>common/openhoi_on_actions.txt</c>, the on_actions of this engine's own, in the form of the original's file and
/// beside its on_actions: <c>docs/mechanics/events.md</c>, section 8.2. A file of ours because the original never opens it;
/// read in an enhanced game alone.
/// </summary>
public static class COwnOnActionReader
{
	/// <summary>The file, relative to a layer.</summary>
	public const string FileName = "common/openhoi_on_actions.txt";

	/// <summary>The on_actions of this engine's own.</summary>
	public static readonly string[] Known = { CCutOffProvinces.OnEncircled, CCutOffProvinces.OnSieged };

	/// <summary>The game's on_actions with the file's added.</summary>
	public static void Read(CDirectorySettings directories, CScriptContext context, CGameState state)
	{
		string path = directories.Resolve(FileName);
		if (!File.Exists(path))
		{
			return;
		}
		context.Problems.File = Path.GetRelativePath(directories.GameRoot, path).Replace('\\', '/');
		var all = state.OnActions.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
		foreach ((string onAction, IReadOnlyList<int> ids) in COnActionReader.Read(CScriptParser.ParseFile(path, context.Problems), context, state.Events, Known))
		{
			all[onAction] = ids;
		}
		state.OnActions = all;
	}
}
