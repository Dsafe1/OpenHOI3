using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Content.Windows;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Sound;
using OpenHOI3.Sim;

namespace OpenHOI3.Screens;

/// <summary>
/// The Audio tab's list of how loud each sound of the game is, where a mod declares it (<see cref="CSoundVolumesRow"/>,
/// <c>docs/mechanics/gameoptions.md</c>, section 3): a row for each of the mod's groups, opened to the sounds in it; a slider,
/// heard as it moves, and a key back to the full volume in each, and a key that plays the sound.
/// </summary>
public sealed partial class CSoundVolumesView : Node
{
	/// <summary>A row: the group it is of, the sound where it is one's, and what the screen writes in it.</summary>
	private sealed record CRow(CGuiWindow Window, CSoundGroup Group, string? Sound, CGuiScrollbar? Slider, CGuiTextBox? Value, CGuiButton? Reset);

	private readonly List<CRow> _rows = new();
	private readonly HashSet<CSoundGroup> _open = new();
	private readonly ISoundVolumes _sounds;
	private readonly CSoundVolumeRows _volumes;
	private readonly CGuiWindow _window;
	private readonly CGuiListBox? _list;
	private readonly CGuiButton? _resetAll;

	private CSoundVolumesView(CGuiContext context, CGuiWindow window, ISoundVolumes sounds, IReadOnlyList<CSoundGroup> groups)
	{
		Name = "SoundVolumes";
		_window = window;
		_sounds = sounds;
		_volumes = new CSoundVolumeRows(sounds, groups);
		_list = window.FindListBox(CSoundVolumesRow.List);
		_resetAll = window.TryFindButton(CSoundVolumesRow.ResetAll);
		if (_resetAll is not null)
		{
			_resetAll.Pressed += () => Changed(_volumes.ResetAll);
		}
		foreach (CSoundGroup group in _volumes.Groups)
		{
			Add(context, group, null);
			foreach (string sound in group.Sounds)
			{
				Add(context, group, sound);
			}
		}
		ListOpen();
		ShowVolumes();
	}

	/// <summary>The part made in the Audio tab; null where no file declares it, the mod gives no groups, or there is no sound.</summary>
	public static CSoundVolumesView? Make(CGuiContext context, CGuiWindow audio)
	{
		if (context.Sounds is not { Looks.Groups: { Count: > 0 } groups } sounds || context.Types.FindWindow(CSoundVolumesRow.WindowName) is null
			|| CGuiWindow.Create(context, CSoundVolumesRow.WindowName) is not { } window)
		{
			return null;
		}
		audio.AddChild(window);
		var view = new CSoundVolumesView(context, window, sounds, groups);
		window.AddChild(view);
		return view;
	}

	/// <summary>The options opened, or applied: the volumes now are what leaving them goes back to.</summary>
	public void Remember()
	{
		_volumes.Remember();
		_window.Publish(CSoundVolumesRow.SilentFact, "no");
		ShowVolumes();
	}

	/// <summary>The options left without Apply.</summary>
	public void PutBack()
	{
		_volumes.PutBack();
		StopTried();
	}

	/// <summary>The sound tried last, which is not to go on once the options are shut.</summary>
	private string? _tried;

	public void StopTried()
	{
		if (_tried is { } sound)
		{
			_sounds.Stop(sound);
			_tried = null;
		}
	}

	private void Add(CGuiContext context, CSoundGroup group, string? sound)
	{
		if (_list is null || CGuiWindow.CreateEntry(context, sound is null ? CSoundVolumesRow.GroupEntry : CSoundVolumesRow.SoundEntry) is not { } entry)
		{
			return;
		}
		if (entry.FindTextBox(CSoundVolumesRow.Name) is { } name)
		{
			name.Text = sound is null ? context.Localisation.Localise(group.Title) : CSoundVolumeRows.Title(sound, context.Localisation.Find);
		}
		CGuiScrollbar? slider = entry.FindScrollbar(CSoundVolumesRow.Slider);
		if (slider is not null)
		{
			slider.SetRange(CFixedPoint.Zero, CFixedPoint.FromInt(Content.Settings.CEnhancedSettings.FullSoundVolume));
			slider.Moved += value => Changed(() => Set((int)Math.Round(value.Raw / (double)CFixedPoint.Scale)));
		}
		CGuiButton? reset = entry.TryFindButton(CSoundVolumesRow.Reset);
		if (reset is not null)
		{
			reset.Pressed += () => Changed(() => Set(Content.Settings.CEnhancedSettings.FullSoundVolume));
		}
		if (sound is null && entry.TryFindButton(CSoundVolumesRow.Open) is { } open)
		{
			open.Pressed += () =>
			{
				if (!_open.Remove(group))
				{
					_open.Add(group);
				}
				ListOpen();
			};
		}
		if (sound is not null && entry.TryFindButton(CSoundVolumesRow.Try) is { } play)
		{
			play.Pressed += () =>
			{
				bool stops = _sounds.IsPlaying(sound);
				StopTried();
				if (stops)
				{
					_sounds.Stop(sound);
					return;
				}
				bool heard = _sounds.Try(sound);
				_tried = heard ? sound : null;
				_window.Publish(CSoundVolumesRow.SilentFact, heard ? "no" : "yes");
			};
		}
		_rows.Add(new CRow(entry, group, sound, slider, entry.TryFindElement(CSoundVolumesRow.Value) as CGuiTextBox, reset));
		_list.Add(entry);

		void Set(int percent)
		{
			if (sound is null)
			{
				_volumes.Set(group, percent);
			}
			else
			{
				_volumes.Set(sound, percent);
			}
		}
	}

	private void Changed(Action change)
	{
		change();
		ShowVolumes();
	}

	/// <summary>The groups' rows, and the sounds' of those that are open.</summary>
	private void ListOpen()
	{
		var listed = new HashSet<ulong>();
		foreach (CRow row in _rows)
		{
			bool open = _open.Contains(row.Group);
			if (row.Sound is null)
			{
				row.Window.Publish(CSoundVolumesRow.OpenFact, open ? "yes" : "no");
			}
			if (row.Sound is null || open)
			{
				listed.Add(row.Window.GetInstanceId());
			}
		}
		_list?.Filter(Callable.From<Control, bool>(entry => listed.Contains(entry.GetInstanceId())));
	}

	private void ShowVolumes()
	{
		foreach (CRow row in _rows)
		{
			int percent = row.Sound is { } sound ? _volumes.Volume(sound) : _volumes.Volume(row.Group);
			if (row.Slider is { Held: false } slider)
			{
				slider.Value = CFixedPoint.FromInt(percent);
			}
			if (row.Value is not null)
			{
				row.Value.Text = $"{percent}%";
			}
			bool full = row.Sound is null ? _volumes.IsFull(row.Group) : percent == Content.Settings.CEnhancedSettings.FullSoundVolume;
			if (row.Reset is not null)
			{
				row.Reset.Disabled = full;
			}
			row.Window.Publish(CSoundVolumesRow.ChangedFact, full ? "no" : "yes");
		}
		if (_resetAll is not null)
		{
			_resetAll.Disabled = _volumes.AllFull;
		}
	}

	/// <summary>Each frame it is seen: which sound is heard, whatever plays it.</summary>
	public override void _Process(double delta)
	{
		if (!_window.IsVisibleInTree())
		{
			return;
		}
		foreach (CRow row in _rows)
		{
			if (row.Sound is { } sound && row.Window.Visible)
			{
				row.Window.Publish(CSoundVolumesRow.PlayingFact, _sounds.IsPlaying(sound) ? "yes" : "no");
			}
		}
	}
}
