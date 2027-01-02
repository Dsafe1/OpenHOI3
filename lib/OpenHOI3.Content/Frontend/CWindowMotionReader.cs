using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// Reads a mod's <c>interface/openhoi/windows.txt</c> (<c>docs/mechanics/frontendlook.md</c>, section 8): in an enhanced
/// game alone, every <c>window_motion</c> of every layer's file, a window's motion taken from the frontmost layer that gives
/// it one. A key the engine does not know is reported and passed over, a figure out of its range reported and held to it.
/// </summary>
public static class CWindowMotionReader
{
	/// <summary>The file, relative to a layer, in the folder the original never opens.</summary>
	public const string FileName = "interface/openhoi/windows.txt";

	public const string MotionKey = "window_motion";

	public const string ViewKey = "window_view";

	public const string HushKey = "window_hush";

	/// <summary>What the folders declare; <see cref="CWindowMotions.None"/> in a faithful game and where no layer has the file.</summary>
	public static CWindowMotions Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return CWindowMotions.None;
		}
		Dictionary<string, CWindowMotionLook> table = CWindowMotions.NewTable();
		Dictionary<string, CWindowViewLook> views = CWindowMotions.NewViewTable();
		Dictionary<string, CWindowHushLook> hushes = CWindowMotions.NewHushTable();
		foreach (string folder in directories.LayerFolders(Path.GetDirectoryName(FileName)!.Replace('\\', '/')))
		{
			if (CPathCase.Find(Path.Combine(folder, Path.GetFileName(FileName))) is not { } path)
			{
				continue;
			}
			try
			{
				foreach (object look in Read(ClausewitzParser.ParseFile(path), path, warn))
				{
					Add(look, table, views, hushes);
				}
			}
			catch (Exception e) when (e is IOException or FormatException)
			{
				warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			}
		}
		return table.Count == 0 && views.Count == 0 && hushes.Count == 0 ? CWindowMotions.None : new CWindowMotions(table, views, hushes);
	}

	/// <summary>One file's text. For tests, which have no folder.</summary>
	public static CWindowMotions Parse(string text, Action<string>? warn = null)
	{
		Dictionary<string, CWindowMotionLook> table = CWindowMotions.NewTable();
		Dictionary<string, CWindowViewLook> views = CWindowMotions.NewViewTable();
		Dictionary<string, CWindowHushLook> hushes = CWindowMotions.NewHushTable();
		foreach (object look in Read(ClausewitzParser.Parse(text), "text", warn ?? CDiagnostics.Problem))
		{
			Add(look, table, views, hushes);
		}
		return new CWindowMotions(table, views, hushes);
	}

	private static void Add(object look, Dictionary<string, CWindowMotionLook> table, Dictionary<string, CWindowViewLook> views,
		Dictionary<string, CWindowHushLook> hushes)
	{
		if (look is CWindowHushLook hush)
		{
			hushes.TryAdd(hush.Window, hush);
			return;
		}
		if (look is CWindowMotionLook motion)
		{
			table.TryAdd(motion.Window, motion);
		}
		else if (look is CWindowViewLook view)
		{
			views.TryAdd(view.Window, view);
		}
	}

	private static IEnumerable<object> Read(ClausewitzNode root, string file, Action<string> warn)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var seenViews = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (ClausewitzNode node in root.Children)
		{
			if (string.Equals(node.Key, HushKey, StringComparison.OrdinalIgnoreCase) && node.IsBlock)
			{
				if (Hush(new CFrontEndLookReader.CBlock(node, file, warn)) is { } hush)
				{
					yield return hush;
				}
				continue;
			}
			if (string.Equals(node.Key, ViewKey, StringComparison.OrdinalIgnoreCase) && node.IsBlock)
			{
				if (View(new CFrontEndLookReader.CBlock(node, file, warn)) is { } view)
				{
					if (seenViews.Add(view.Window))
					{
						yield return view;
					}
					else
					{
						warn(CDiagnostics.Located(file, node.Line, $"{view.Window} is given a {ViewKey} twice in one file; the first is taken"));
					}
				}
				continue;
			}
			if (!string.Equals(node.Key, MotionKey, StringComparison.OrdinalIgnoreCase) || !node.IsBlock)
			{
				warn(CDiagnostics.Located(file, node.Line, $"'{node.Key ?? node.Value}' is not a {MotionKey}, {ViewKey} or {HushKey} block, which is all {FileName} holds"));
				continue;
			}
			if (Look(new CFrontEndLookReader.CBlock(node, file, warn)) is not { } look)
			{
				continue;
			}
			if (!seen.Add(look.Window))
			{
				warn(CDiagnostics.Located(file, node.Line, $"{look.Window} is given a {MotionKey} twice in one file; the first is taken"));
				continue;
			}
			yield return look;
		}
	}

	private static CWindowHushLook? Hush(CFrontEndLookReader.CBlock block)
	{
		var hush = new CWindowHushLook
		{
			Window = block.Text("window", ""),
			Fade = block.Float("fade", 0.6f, 0.01f, 10f),
			Back = block.Float("back", 0.8f, 0.01f, 10f),
			Echo = block.Float("echo", 0.5f, 0f, 1f),
			Level = block.Float("level", 0f, 0f, 1f),
		};
		block.Done();
		if (hush.Window.Length == 0)
		{
			block.Report($"a {HushKey} names no window, and is left out");
			return null;
		}
		return hush;
	}

	private static CWindowMotionLook? Look(CFrontEndLookReader.CBlock block)
	{
		string window = block.Text("window", "");
		var look = new CWindowMotionLook
		{
			Window = window,
			In = block.Block("in") is { } moveIn ? Move(moveIn) : null,
			Out = block.Block("out") is { } moveOut ? Move(moveOut) : null,
			Change = block.Block("change") is { } change ? Move(change) : null,
		};
		block.Done();
		if (window.Length == 0)
		{
			block.Report($"a {MotionKey} names no window, and is left out");
			return null;
		}
		return look;
	}

	private static CWindowViewLook? View(CFrontEndLookReader.CBlock block)
	{
		var view = new CWindowViewLook
		{
			Window = block.Text("window", ""),
			At = block.Pair("at", Vector2.Zero, -4000f, 4000f),
			Size = block.Pair("size", Vector2.Zero, 0f, 8000f),
			Scale = block.Float("scale", CWindowViewLook.DefaultScale, 0.25f, 4f),
			Elements = block.Words("elements"),
			In = block.Block("in") is { } moveIn ? Move(moveIn) : null,
			Out = block.Block("out") is { } moveOut ? Move(moveOut) : null,
		};
		block.Done();
		if (view.Window.Length == 0 || view.Size.X <= 0f || view.Size.Y <= 0f || view.Elements.Count == 0)
		{
			block.Report($"a {ViewKey} wants a window, a size and the elements it takes, and is left out");
			return null;
		}
		return view;
	}

	private static CWindowMoveLook Move(CFrontEndLookReader.CBlock block)
	{
		var move = new CWindowMoveLook
		{
			Time = block.Float("time", CWindowMoveLook.DefaultTime, 0.01f, 5f),
			Slide = block.Pair("slide", Vector2.Zero, -4000f, 4000f),
			Fade = block.Bool("fade", true),
			Blur = block.Float("blur", 0f, 0f, 40f),
			Delay = block.Float("delay", 0f, 0f, 5f),
			Zoom = block.Float("zoom", 1f, 0.25f, 4f),
			Stagger = block.Block("stagger") is { } stagger ? Stagger(stagger) : null,
		};
		block.Done();
		return move;
	}

	private static CWindowStaggerLook Stagger(CFrontEndLookReader.CBlock block)
	{
		var stagger = new CWindowStaggerLook
		{
			Step = block.Float("step", 0.05f, 0f, 2f),
			Time = block.Float("time", 0.3f, 0.01f, 5f),
			Slide = block.Pair("slide", Vector2.Zero, -4000f, 4000f),
		};
		block.Done();
		return stagger;
	}
}
