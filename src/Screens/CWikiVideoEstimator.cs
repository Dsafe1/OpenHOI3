using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;

namespace OpenHOI3.Screens;

/// <summary>
/// The video dialog's estimate of an MP4's size by the encoder itself (<c>docs/mechanics/video.md</c>, section 8, <i>The
/// estimate</i>): once the dialog's choices have stood still a moment, a few short windows of the film drawn off-screen and
/// packed by ffmpeg with the chosen preset's settings and the Low preset's beside (<see cref="CWikiVideoSampling"/>), beside
/// the frames as a film is made, the dialog drawing on; the game held meanwhile - its hours would change the record being
/// read - and let go after as it was. Each estimate is kept for the session by its choices, so that going back to them asks
/// nothing again.
/// </summary>
public sealed class CWikiVideoEstimator
{
	/// <summary>How long the choices stand still before samples are drawn, in seconds: a slider dragged asks once.</summary>
	public const double Settle = 0.6;

	private readonly Node _owner;
	private readonly CPace _pace;
	private readonly Func<CWikiVideoPlan, IReadOnlyList<EWikiVideoPreset>, string, CWikiVideoExport> _make;

	/// <summary>What each set of choices gave: every preset sampled, its bytes; and the frames they are for.</summary>
	private readonly Dictionary<string, Dictionary<EWikiVideoPreset, long>> _known = new();

	private string _wanted = "";
	private double _still;
	private CWikiVideoExport? _sampler;
	private Task<bool>? _running;
	private string _runningKey = "";
	private string _folder = "";
	private bool _stoppedClock;
	private int _made;

	/// <param name="make">The making node for a plan's samples, with the presets and the folder they are packed into.</param>
	public CWikiVideoEstimator(Node owner, CPace pace, Func<CWikiVideoPlan, IReadOnlyList<EWikiVideoPreset>, string, CWikiVideoExport> make)
	{
		_owner = owner;
		_pace = pace;
		_make = make;
	}

	/// <summary>Whether samples are being drawn: the game's clock is held for them.</summary>
	public bool Holds => _running is not null;

	/// <summary>Why the samples for the choices last asked for could not be made, or null: theirs alone, never another preset's.</summary>
	public string? Failure => _failed.TryGetValue(_wanted, out string? why) ? why : null;

	/// <summary>
	/// The choices an estimate hangs on, as one key: what is drawn, over which days and how fast, and the frames that
	/// makes - the span is cut to the record, so days that run past the game's own name a longer film as the game goes on,
	/// and an estimate of the shorter one is not that film's. Each preset's estimate is kept under it.
	/// </summary>
	public static string Key(CWikiVideoPlan plan) => string.Create(CultureInfo.InvariantCulture,
		$"{plan.Region}|{plan.PageView}|{plan.Zoom}|{plan.From}|{plan.To}|{plan.DaysPerSecond}|{plan.FramesPerSecond}|{plan.Shading}|{plan.Overlay}|{plan.Frames}");

	/// <summary>
	/// The choices whose samples failed, with the presets sampled, and why: not drawn again, the dialog saying why
	/// instead. By the presets too, so that one preset's failure - Quality's larger picture - does not stand for another's.
	/// </summary>
	private readonly Dictionary<string, string> _failed = new();

	/// <summary>The choices and presets the samples under way are for, as <see cref="_wanted"/> writes them.</summary>
	private string _runningWanted = "";

	/// <summary>Whether <see cref="Estimate"/> was asked since the last <see cref="EndFrame"/>.</summary>
	private bool _asked;

	/// <summary>
	/// Once a frame, after the dialog is drawn: samples nobody asked for this frame are stopped, and the clock given back -
	/// the dialog closed, another format chosen, the days no dates any more, a film being made. Asked for, they are taken
	/// in by <see cref="Estimate"/>; not asked for, nothing would take them in, and they would hold the clock for good.
	/// </summary>
	public void EndFrame()
	{
		if (!_asked && _running is not null)
		{
			Stop();
		}
		_asked = false;
		// A folder ffmpeg still held as its samples were stopped: tried again, about once a second, until it goes.
		if (_leftFolders.Count > 0 && ++_sinceTried >= 60)
		{
			_sinceTried = 0;
			_leftFolders.RemoveAll(folder => DropFolder(folder));
		}
	}

	/// <summary>The folders of samples that could not be taken away as their sampling ended, to be tried again (<see cref="EndFrame"/>).</summary>
	private readonly List<string> _leftFolders = new();
	private int _sinceTried;

	/// <summary>The samplings still to be drawn for the plan's preset: those of <see cref="CWikiVideoSampling.Samplings"/> not yet known, each cut to what is missing.</summary>
	private Queue<IReadOnlyList<EWikiVideoPreset>> Missing(CWikiVideoPlan plan, string key)
	{
		_known.TryGetValue(key, out Dictionary<EWikiVideoPreset, long>? known);
		var missing = new Queue<IReadOnlyList<EWikiVideoPreset>>();
		foreach (IReadOnlyList<EWikiVideoPreset> sampling in CWikiVideoSampling.Samplings(plan.Preset))
		{
			EWikiVideoPreset[] wanted = sampling.Where(p => known is null || !known.ContainsKey(p)).ToArray();
			if (wanted.Length > 0)
			{
				missing.Enqueue(wanted);
			}
		}
		return missing;
	}

	/// <summary>
	/// The estimate for <paramref name="preset"/> under the plan's choices, or null while it is still to be drawn - asked
	/// for each frame the dialog is drawn: samples of what is not yet known begin once the choices have stood still
	/// <see cref="Settle"/> seconds and no hours run, any for other choices stopped.
	/// </summary>
	public long? Estimate(CWikiVideoPlan plan, EWikiVideoPreset preset, double delta, bool gameBusy)
	{
		_asked = true;
		string key = Key(plan);
		string wanted = key + "|" + string.Join(",", CWikiVideoSampling.Sampled(plan.Preset));
		// Another set of choices: anything for the last stopped, and the new waited on until they stand still.
		if (wanted != _wanted)
		{
			_wanted = wanted;
			_still = 0;
			if (_running is not null && _runningKey != key)
			{
				Stop();
			}
		}
		Collect();
		if (_running is null && !_failed.ContainsKey(wanted) && Missing(plan, key).Count > 0)
		{
			_still += delta;
			if (_still >= Settle && !gameBusy && Sampleable(plan))
			{
				Begin(plan, key);
			}
		}
		return Known(plan, preset);
	}

	/// <summary>The estimate kept for <paramref name="preset"/> under the plan's choices, or null where there is none yet; nothing is begun.</summary>
	public long? Known(CWikiVideoPlan plan, EWikiVideoPreset preset) =>
		_known.TryGetValue(Key(plan), out Dictionary<EWikiVideoPreset, long>? known) && known.TryGetValue(preset, out long bytes) ? bytes : null;

	/// <summary>Whether the plan's choices make a film to sample: frames to draw, a zoom in bounds, and a region that is one.</summary>
	public static bool Sampleable(CWikiVideoPlan plan) =>
		plan.Frames > 0 && plan.Zoom >= CWikiVideoFit.LeastZoom && plan.Zoom <= CWikiVideoFit.MostZoom
		&& plan.DaysPerSecond <= CWikiVideoPlan.MostDaysPerSecond && plan.FramesPerSecond <= CWikiVideoPlan.MostFramesPerSecond
		&& (plan.Region != CWikiVideoPlan.PageRegion || plan.PageView is not null);

	/// <summary>The samples begun: the clock held where it ran, and the making node added under the dialog's owner.</summary>
	private void Begin(CWikiVideoPlan plan, string key)
	{
		_runningWanted = _wanted;
		_samplings = Missing(plan, key);
		GD.Print($"Wiki video: estimating the size of {key} for {string.Join(", ", _samplings.SelectMany(s => s))}");
		_stoppedClock = _pace.PauseByItself();
		_runningKey = key;
		_runningPlan = plan;
		Next();
	}

	/// <summary>The next sampling of those the choices ask (<see cref="CWikiVideoSampling.Samplings"/>), each in a folder of its own.</summary>
	private void Next()
	{
		_folder = Path.Combine(Path.GetTempPath(), string.Create(CultureInfo.InvariantCulture, $"openhoi3-estimate-{System.Environment.ProcessId}-{++_made}"));
		_sampler = _make(_runningPlan!, _samplings.Dequeue(), _folder);
		_owner.AddChild(_sampler);
		_running = _sampler.Run();
	}

	private CWikiVideoPlan? _runningPlan;
	private Queue<IReadOnlyList<EWikiVideoPreset>> _samplings = new();

	/// <summary>The samples taken in once done: each preset's estimate kept, the folder let go; the next sampling begun, or the clock given back.</summary>
	private void Collect()
	{
		if (_running is not { IsCompleted: true } running || _sampler is not { } sampler)
		{
			return;
		}
		if (running.Status == TaskStatus.RanToCompletion && running.Result)
		{
			if (!_known.TryGetValue(_runningKey, out Dictionary<EWikiVideoPreset, long>? known))
			{
				_known[_runningKey] = known = new Dictionary<EWikiVideoPreset, long>();
			}
			foreach ((EWikiVideoPreset preset, List<CMp4Frames> windows) in sampler.Sampled)
			{
				known[preset] = CWikiVideoSampling.Estimate(windows, sampler.Frames);
			}
			if (_samplings.Count > 0)
			{
				sampler.QueueFree();
				DropFolder(_folder);
				Next();
				return;
			}
		}
		else if (!sampler.Cancelled)
		{
			// Not asked again for the same choices and presets: the dialog says why instead.
			_failed[_runningWanted] = sampler.Failure ?? running.Exception?.GetBaseException().Message ?? "";
		}
		End();
	}

	/// <summary>Samples being drawn stopped - the choices changed, the dialog closed, or Save pressed - and the clock given back.</summary>
	public void Stop()
	{
		if (_sampler is { } sampler)
		{
			sampler.Cancel();
			if (_running is { IsCompleted: false })
			{
				// Let go as the game's leaving lets a making go: its writer and picture freed with the node.
				sampler.QueueFree();
			}
		}
		End();
	}

	private void End()
	{
		if (_sampler is { } sampler && GodotObject.IsInstanceValid(sampler) && !sampler.IsQueuedForDeletion())
		{
			sampler.QueueFree();
		}
		_sampler = null;
		_running = null;
		// Stopped half way, its ffmpeg may still hold a sample open, and the folder cannot go yet: kept to be tried again.
		if (!DropFolder(_folder))
		{
			_leftFolders.Add(_folder);
		}
		_folder = "";
		if (_stoppedClock)
		{
			_stoppedClock = false;
			_pace.ResumeAfter(true);
		}
	}

	/// <summary>
	/// An estimate's folder of samples taken away, whatever is left in it; nothing where it is not there. False where it
	/// is there still - a file in it held open - for whoever means to try again.
	/// </summary>
	public static bool DropFolder(string folder)
	{
		if (folder.Length == 0)
		{
			return true;
		}
		try
		{
			if (Directory.Exists(folder))
			{
				Directory.Delete(folder, recursive: true);
			}
			return true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			// Left: a folder of samples nobody plays, in the system's temporary folder.
			return false;
		}
	}
}
