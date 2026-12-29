using System.Collections.Generic;
using OpenHOI3.Content.Windows;

namespace OpenHOI3.Tests.Lua;

/// <summary>Two sounds a page may set and try: what <c>CSoundEffects</c> answers in the client.</summary>
public sealed class CFakeSoundVolumes : ISoundVolumes
{
	private readonly Dictionary<string, int> _volumes = new() { ["click"] = 100, ["ding"] = 100 };
	private readonly HashSet<string> _playing = new();

	public IReadOnlyList<string> Names { get; } = new[] { "click", "ding" };

	public int Volume(string name) => _volumes[name];

	public void SetVolume(string name, int percent) => _volumes[name] = percent;

	public bool Try(string name) => _playing.Add(name);

	public void Stop(string name) => _playing.Remove(name);

	public bool IsPlaying(string name) => _playing.Contains(name);
}
