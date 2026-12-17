using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// Reads a mod's <c>interface/openhoi/buttons.txt</c> (<c>docs/mechanics/frontendlook.md</c>, section 6): in an enhanced
/// game alone, every <c>button_look</c> of every layer's file, a sprite's look taken from the frontmost layer that gives
/// it one. A key the engine does not know is reported and passed over, a figure out of its range reported and held to it.
/// </summary>
public static class CButtonLookReader
{
	/// <summary>The file, relative to a layer, in the folder the original never opens.</summary>
	public const string FileName = "interface/openhoi/buttons.txt";

	public const string LookKey = "button_look";

	/// <summary>What the folders declare; <see cref="CButtonLooks.None"/> in a faithful game and where no layer has the file.</summary>
	public static CButtonLooks Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return CButtonLooks.None;
		}
		Dictionary<string, CButtonLook> table = CButtonLooks.NewTable();
		foreach (string folder in directories.LayerFolders(Path.GetDirectoryName(FileName)!.Replace('\\', '/')))
		{
			if (CPathCase.Find(Path.Combine(folder, Path.GetFileName(FileName))) is not { } path)
			{
				continue;
			}
			try
			{
				foreach (CButtonLook look in Read(ClausewitzParser.ParseFile(path), path, warn))
				{
					table.TryAdd(look.Sprite, look);
				}
			}
			catch (Exception e) when (e is IOException or FormatException)
			{
				warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			}
		}
		return table.Count == 0 ? CButtonLooks.None : new CButtonLooks(table);
	}

	/// <summary>One file's text. For tests, which have no folder.</summary>
	public static CButtonLooks Parse(string text, Action<string>? warn = null)
	{
		Dictionary<string, CButtonLook> table = CButtonLooks.NewTable();
		foreach (CButtonLook look in Read(ClausewitzParser.Parse(text), "text", warn ?? CDiagnostics.Problem))
		{
			table.TryAdd(look.Sprite, look);
		}
		return new CButtonLooks(table);
	}

	private static IEnumerable<CButtonLook> Read(ClausewitzNode root, string file, Action<string> warn)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (ClausewitzNode node in root.Children)
		{
			if (!string.Equals(node.Key, LookKey, StringComparison.OrdinalIgnoreCase) || !node.IsBlock)
			{
				warn(CDiagnostics.Located(file, node.Line, $"'{node.Key ?? node.Value}' is not a {LookKey} block, which is all {FileName} holds"));
				continue;
			}
			if (Look(new CFrontEndLookReader.CBlock(node, file, warn)) is not { } look)
			{
				continue;
			}
			if (!seen.Add(look.Sprite))
			{
				warn(CDiagnostics.Located(file, node.Line, $"{look.Sprite} is given a {LookKey} twice in one file; the first is taken"));
				continue;
			}
			yield return look;
		}
	}

	private static CButtonLook? Look(CFrontEndLookReader.CBlock block)
	{
		string sprite = block.Text("sprite", "");
		var look = new CButtonLook
		{
			Sprite = sprite,
			Glass = block.Block("glass") is { } glass ? GlassOf(glass) : null,
			Over = block.Text("over", ""),
			Chosen = block.Text("chosen", ""),
			OverIn = block.Float("over_in", CButtonLook.DefaultOverIn, 0f, 10f),
			OverOut = block.Float("over_out", CButtonLook.DefaultOverOut, 0f, 10f),
			TextColour = block.Has("text_color") ? block.Triple("text_color", Vector3.One, 0f, 1f) : null,
			OverTextColour = block.Has("over_text_color") ? block.Triple("over_text_color", Vector3.One, 0f, 1f) : null,
			ChosenTextColour = block.Has("chosen_text_color") ? block.Triple("chosen_text_color", Vector3.One, 0f, 1f) : null,
			Lightning = block.Float("lightning", 0f, 0f, 4f),
			TextAlign = block.Choice("text_align", "centre", "centre", "left", "right") switch
			{
				"left" => EButtonTextAlign.Left,
				"right" => EButtonTextAlign.Right,
				_ => EButtonTextAlign.Centre,
			},
			TextInset = block.Float("text_inset", 0f, 0f, 2000f),
		};
		block.Done();
		if (sprite.Length == 0)
		{
			block.Report($"a {LookKey} names no sprite, and is left out");
			return null;
		}
		return look;
	}

	private static CGlassLook GlassOf(CFrontEndLookReader.CBlock block)
	{
		var glass = new CGlassLook(block.Float("blur", CGlassLook.DefaultBlur, 0f, 8f),
			block.Float("darken", CGlassLook.DefaultDarken, 0f, 1f),
			block.Triple("tint", CGlassLook.DefaultTint, 0f, 1f),
			block.Float("grain", CGlassLook.DefaultGrain, 0f, 1f),
			block.Choice("shape", "picture", "picture", "over") == "over");
		block.Done();
		return glass;
	}
}
