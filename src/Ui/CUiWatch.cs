using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Ui;

namespace OpenHOI3.Ui;

/// <summary>
/// Reload on save (<c>docs/mechanics/uilanguage.md</c>, section 20.4), the developer switch <c>--uiwatch</c>: every layer's
/// <c>interface/openhoi/ui/</c>, its shaders with it, watched for a <c>.ui</c> or a <c>.shade</c> file written, made or
/// removed; the files read again on the main thread a moment after the last change - an editor writes a file in several
/// steps - by the live switch's steps (<see cref="CUiClient.Reload"/>). Nothing of the game is read.
/// </summary>
public static class CUiWatch
{
	/// <summary>How long after the last change the files are read again, in milliseconds.</summary>
	private const int Settle = 250;

	private static readonly List<FileSystemWatcher> Watchers = new();
	private static int _changes;

	/// <summary>Whose files they are now: the game played last, a later one's taking the place of an earlier one's.</summary>
	private static System.WeakReference<CUiClient>? _client;

	public static void Start(CUiClient client, CDirectorySettings directories)
	{
		_client = new System.WeakReference<CUiClient>(client);
		if (Watchers.Count > 0)
		{
			return;
		}
		foreach (string folder in directories.LayerFolders(CUiLoader.Folder))
		{
			if (!Directory.Exists(folder))
			{
				continue;
			}
			var watcher = new FileSystemWatcher(folder) { IncludeSubdirectories = true, EnableRaisingEvents = false };
			watcher.Changed += (_, e) => Changed(e.FullPath);
			watcher.Created += (_, e) => Changed(e.FullPath);
			watcher.Deleted += (_, e) => Changed(e.FullPath);
			watcher.Renamed += (_, e) => Changed(e.FullPath);
			watcher.EnableRaisingEvents = true;
			Watchers.Add(watcher);
			GD.Print($"--uiwatch: watching {folder}");
		}
	}

	private static void Changed(string path)
	{
		if (!path.EndsWith(CUiLoader.Extension, StringComparison.OrdinalIgnoreCase)
			&& !path.EndsWith(".shade", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		int change = System.Threading.Interlocked.Increment(ref _changes);
		System.Threading.Tasks.Task.Delay(Settle).ContinueWith(_ =>
		{
			if (System.Threading.Volatile.Read(ref _changes) == change)
			{
				Callable.From(() =>
				{
					GD.Print($"--uiwatch: {Path.GetFileName(path)} changed; the interface files are read again.");
					if (_client is not null && _client.TryGetTarget(out CUiClient? client))
					{
						client.Reload();
					}
				}).CallDeferred();
			}
		});
	}
}
