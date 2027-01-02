using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Script;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;

namespace OpenHOI3.Screens;

/// <summary>
/// A row of the Strategic Effects window, a <c>modifier_entry</c>: a triggered modifier's name, every value of it and
/// its strip, drawn plain where the country has it and greyed where not, and its conditions met out of those counted,
/// as a figure and a bar. Its "?", <c>modifier_info</c>, says the modifier's <c>trigger</c> block. In an enhanced
/// game's second view the row shows an event modifier instead: its name and values, and under the name the mod's
/// window of when it runs out. See <c>docs/mechanics/strategiceffects.md</c>, sections 3, 5 and 7.
/// </summary>
public sealed class CStrategicEffectsEntry
{
	/// <summary>The parts of a row that say a triggered modifier's own and nothing of an event modifier.</summary>
	private static readonly string[] TriggeredParts =
		{ "modifier_strip", CStrategicEffectsText.InfoName, "modifier_progress", "modifier_progress_overlay", "modifier_status" };

	/// <summary>An expiry within a week: the fonts' red escape's colour, the colorcodes' <c>R</c>.</summary>
	private static readonly Color WeekColour = new(179 / 255f, 32 / 255f, 32 / 255f);

	/// <summary>An expiry within a month: an orange that reads on the row's grey.</summary>
	private static readonly Color MonthColour = new(214 / 255f, 110 / 255f, 10 / 255f);

	private readonly CGuiContext _context;
	private readonly Func<string, string> _localise;
	private readonly bool _enhanced;
	private readonly CCountry _player;
	private CTriggeredModifier? _shown;

	/// <summary>What the shown modifier's values went by when they were written.</summary>
	private CFixedPoint _shownScale;

	private CTimedModifier? _shownTimed;
	private bool? _present;
	private CGuiWindow? _expiry;

	/// <summary>An enhanced game's list of the values, where the mod declares it; made with the row.</summary>
	private readonly CGuiListBox? _effectList;

	private CStrategicEffectsEntry(CGuiContext context, CGuiWindow window, Func<CScriptWords> words, CCountry player,
		bool enhanced)
	{
		_context = context;
		_player = player;
		Window = window;
		_localise = context.Localisation.Localise;
		_enhanced = enhanced;
		// An enhanced game's values in a list that scrolls, in modifier_effect's place (section 8).
		if (enhanced && context.Types.FindWindow(CModifierCardText.EffectsWindowName) is not null
			&& context.Types.FindWindow(CModifierCardText.EffectLineWindowName) is not null
			&& CGuiWindow.Create(context, CModifierCardText.EffectsWindowName) is { } effects
			&& effects.FindListBox(CModifierCardText.EffectListName) is { } list)
		{
			window.AddChild(effects);
			_effectList = list;
			if (window.TryFindElement("modifier_effect") is { } plain)
			{
				plain.Visible = false;
			}
		}
		// Only the "?" answers: the row hands on the element that is its modifier_info and no other.
		if (window.TryFindIcon(CStrategicEffectsText.InfoName) is { } info)
		{
			info.Tooltip = () => _shown is null ? new CTooltip() : new CTooltip
			{
				Text = CStrategicEffectsText.Tooltip(words(), _shown, player),
			};
		}
	}

	public CGuiWindow Window { get; }

	public static CStrategicEffectsEntry? Create(CGuiContext context, Func<CScriptWords> words, CCountry player, bool enhanced)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, CStrategicEffectsText.RowName);
		return window is null ? null : new CStrategicEffectsEntry(context, window, words, player, enhanced);
	}

	/// <summary>
	/// <c>modifier_name</c> set: in an enhanced game a word too wide for the box broken into pieces that fit, as an
	/// unlocalised key is one word the font would leave whole (section 8).
	/// </summary>
	private void ShowName(string text)
	{
		if (Window.FindTextBox("modifier_name") is not { } name)
		{
			return;
		}
		name.Text = _enhanced && !Window.IsDeclared ? CLongWordBreak.Break(text, name.MaxWidth, name.Measure) : text;
	}

	/// <summary>The values: in the list where the mod declares one, a line a row, else in <c>modifier_effect</c>.</summary>
	private void ShowEffect(string text)
	{
		if (_effectList is null)
		{
			if (Window.FindTextBox("modifier_effect") is { } effect)
			{
				effect.Text = text;
			}
			return;
		}
		_effectList.Clear();
		foreach (string line in CModifierCardText.Lines(text))
		{
			if (CGuiWindow.CreateEntry(_context, CModifierCardText.EffectLineWindowName) is not { } row)
			{
				return;
			}
			if (row.FindTextBox(CModifierCardText.EffectLineName) is { } box)
			{
				box.Text = line;
			}
			_effectList.Add(row);
		}
	}

	/// <summary>
	/// The row made to show one modifier: its name, effect and strip only where it showed another, its look where that
	/// changed, and its figure and bar each time.
	/// </summary>
	public void Show(CStrategicEffectRow row)
	{
		if (_shown != row.Entry)
		{
			_shown = row.Entry;
			_shownTimed = null;
			ShowTriggeredParts(true);
			ShowName(CStrategicEffectsText.Name(_localise, row.Entry));
			ShowValues(row);
			Window.TryFindIcon("modifier_strip")?.SetFrame(CStrategicEffectsText.Frame(row.Entry));
		}
		else if (_shownScale != row.Scale)
		{
			ShowValues(row);
		}
		if (_present != row.Present)
		{
			_present = row.Present;
			EButtonLook look = row.Present ? EButtonLook.Up : EButtonLook.Disabled;
			Window.TryFindIcon("modifier_entry_bg")?.SetLook(look);
			Window.TryFindIcon("modifier_strip")?.SetLook(look);
		}
		if (Window.FindTextBox("modifier_status") is { } status)
		{
			status.Text = CStrategicEffectsText.Status(row);
		}
		Window.TryFindIcon("modifier_progress")?.SetProgress(CStrategicEffectsText.Progress(row));
	}

	private void ShowValues(CStrategicEffectRow row)
	{
		_shownScale = row.Scale;
		ShowEffect(CStrategicEffectsText.Effect(_localise, row.Entry, _player));
	}

	/// <summary>
	/// The row made to show an event modifier the country holds: its name and values, drawn plain, the parts that say a
	/// triggered modifier's put away, and the mod's expiry window under the name - its date coloured each time, as the
	/// day comes near.
	/// </summary>
	public void ShowTimed(CGameState state, CTimedModifier given)
	{
		if (_shownTimed != given)
		{
			_shownTimed = given;
			_shown = null;
			ShowTriggeredParts(false);
			if (_present != true)
			{
				_present = true;
				Window.TryFindIcon("modifier_entry_bg")?.SetLook(EButtonLook.Up);
			}
			ShowName(CEventEffectsText.Name(_localise, given));
			ShowEffect(CEventEffectsText.Effect(_localise, given));
			if (Expiry() is { } expiry)
			{
				expiry.Visible = true;
				if (expiry.FindTextBox(CEventEffectsText.ExpiresLabelName) is { } label)
				{
					label.Text = CEventEffectsText.Label(_localise, given);
				}
				if (expiry.FindTextBox(CEventEffectsText.ExpiresDateName) is { } date)
				{
					date.Text = CEventEffectsText.Date(_localise, given);
				}
			}
		}
		if (_expiry?.TryFindElement(CEventEffectsText.ExpiresDateName) is CGuiTextBox shownDate)
		{
			EExpiryUrgency urgency = CEventEffectsText.Urgency(state, given);
			_expiry.Publish("expires", urgency switch { EExpiryUrgency.Week => "week", EExpiryUrgency.Month => "month", _ => "later" });
			shownDate.Colour = urgency switch
			{
				EExpiryUrgency.Week => WeekColour,
				EExpiryUrgency.Month => MonthColour,
				_ => null,
			};
		}
	}

	/// <summary>The mod's expiry window in this row, made as it is first wanted; none where the mod declares none.</summary>
	private CGuiWindow? Expiry()
	{
		if (_expiry is null && _context.Types.FindWindow(CEventEffectsText.ExpiryWindowName) is not null
			&& CGuiWindow.Create(_context, CEventEffectsText.ExpiryWindowName) is { } expiry)
		{
			Window.AddChild(expiry);
			_expiry = expiry;
		}
		return _expiry;
	}

	/// <summary>The strip, the "?", the bar and the tally shown for a triggered modifier and the expiry not, or the other way.</summary>
	private void ShowTriggeredParts(bool triggered)
	{
		foreach (string part in TriggeredParts)
		{
			if (Window.TryFindElement(part) is { } element)
			{
				element.Visible = triggered;
			}
		}
		if (_expiry is not null)
		{
			_expiry.Visible = !triggered;
		}
	}
}
