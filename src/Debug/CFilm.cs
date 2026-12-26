using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Godot;

namespace OpenHOI3.Debug;

/// <summary>
/// <c>film:/folder/name,1.2,0.03</c> of <c>--click=</c>: what is on the screen from there on, a picture every so many seconds
/// for so many, while the steps after it are played - how a motion looks is judged frame by frame. The pictures are kept as
/// they come and written once the last is taken, so that writing one does not stand in the motion's way:
/// <c>/folder/name_0000ms.png</c>, by the time since the film began.
/// </summary>
public static class CFilm
{
	/// <summary>The films of this run, those a script waits for before the program ends.</summary>
	private static readonly List<Task> Running = new();

	/// <param name="what">The file's path and name without an ending, the seconds, and the seconds from picture to picture (0.03).</param>
	public static void Begin(Node host, string what)
	{
		string[] parts = what.Split(',');
		double Figure(int at, double without) => parts.Length > at ? double.Parse(parts[at], CultureInfo.InvariantCulture) : without;
		Running.Add(Take(host.GetTree(), parts[0], Figure(1, 1), Figure(2, 0.03)));
	}

	/// <summary>Every film begun is written.</summary>
	public static async Task Written()
	{
		await Task.WhenAll(Running);
		Running.Clear();
	}

	private static async Task Take(SceneTree tree, string path, double seconds, double every)
	{
		var frames = new List<(int Ms, Image Image)>();
		var clock = System.Diagnostics.Stopwatch.StartNew();
		double next = 0;
		while (clock.Elapsed.TotalSeconds < seconds)
		{
			await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
			double now = clock.Elapsed.TotalSeconds;
			if (now >= next)
			{
				frames.Add(((int)(now * 1000), tree.Root.GetTexture().GetImage()));
				next = now + every;
			}
		}
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		foreach ((int ms, Image image) in frames)
		{
			image.SavePng($"{path}_{ms:0000}ms.png");
		}
		GD.Print($"--click film: {frames.Count} pictures at {path}");
	}
}
