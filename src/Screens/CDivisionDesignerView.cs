using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The division designer: the window <c>division_designer</c> and, beside it, the
/// <c>brigade_picker</c> its brigades are chosen from. A division is put together from
/// the land brigades the country may build, its figures added up as it grows, and
/// ordered so many at a time. See <c>docs/mechanics/builders.md</c>, sections 3 to 5.
/// </summary>
public partial class CDivisionDesignerView : CBuilderWindow
{
	private const string PickerWindow = "brigade_picker";
	private const string PickerEntry = "brigade_entry_2";
	private const string DesignEntry = "brigade_entry";
	private const string CompletionEntry = "on_complete_entry";
	private const string TemplateButton = "divdesign_button";
	private const string Indicator = "combined_arms_indicator_";
	private const string ListButtonSprite = "GFX_divdesigner_listbutton";
	private const string CounterPrefix = "GFX_counter_";

	/// <summary>The files have a button for each of a country's twelve templates.</summary>
	private const int MostTemplates = CDivisionTemplate.Slots;

	private readonly List<CSubUnitType> _design = new();
	private readonly Dictionary<string, bool> _smallestFirst = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, CGuiTextBox> _figures = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<CGuiIcon?> _indicators = new();
	private readonly List<CGuiButton?> _templates = new();
	private CGuiWindow? _picker;
	private CGuiListBox? _pickerList;
	private CGuiListBox? _designList;
	private CGuiOverlappingBox? _completion;
	private CGuiButton? _reserves;
	private CGuiButton? _saveTemplate;
	private CGuiTextBox? _allowed;
	private CGuiTextBox? _combinedArms;
	private string _sortBy = CBuilderLists.Priority;
	private bool _sortSmallestFirst;
	private int _template = -1;

	/// <summary>How often what the next division is called is looked up again, in seconds: a long list is gone through for it.</summary>
	private const double NextNameSeconds = 0.25;

	/// <summary>
	/// The player's own names for the divisions of the design on show, or nothing for the country's (builders.md, section
	/// 14): the chosen template's, or with none chosen what the player set.
	/// </summary>
	private string _nameScheme = "";

	/// <summary>The mod's box with the next division's name; null where there is none.</summary>
	private CGuiTextBox? _nextName;
	private string _nextNameShown = "";

	/// <summary>What the name was last looked up for: the design, the text set, and what stands in the window while it is up; and after how many commands.</summary>
	private (int Design, string Scheme, bool FirstSet, string? Text, string? First) _nextNameFor = (-1, "", false, null, null);
	private long _nextNameAt = -1;
	private double _nextNameAge;

	/// <summary>The mod's window the names are set up in; null where there is none.</summary>
	private CGuiWindow? _namesEditor;
	private CGuiTextBox? _namesText;
	private CGuiTextBox? _namesFirst;
	private CGuiTextBox? _namesPreview;

	/// <summary>Whether the player has set the number: until then its box follows the count of the text typed.</summary>
	private bool _firstSet;

	private string _shownBrigades = "\0";

	protected override string WindowName => "division_designer";

	protected override IEnumerable<CGuiWindow> Windows() => _picker is null ? base.Windows() : base.Windows().Append(_picker);

	/// <summary>The fact each template's key is told by, whether it holds a design (builders.md, section 5).</summary>
	private static readonly string[] TemplateFacts = Enumerable.Range(1, MostTemplates).Select(slot => "template_" + slot.ToString(CultureInfo.InvariantCulture)).ToArray();

	protected override void Build(CGuiWindow window)
	{
		_picker = CGuiWindow.Create(Context, PickerWindow);
		if (_picker is not null)
		{
			// Over the designer, whose art is a tint across the whole window and would
			// otherwise lie on the picker and take its clicks.
			AddChild(_picker);
			_pickerList = _picker.FindListBox("queue");
			foreach (string button in SortButtons())
			{
				if (_picker.FindButton(button) is { } sort)
				{
					sort.Pressed += () => SortBy(button);
				}
			}
		}

		_designList = window.FindListBox("brigade_queue");
		_completion = window.FindBox("on_complete_box");
		_reserves = window.FindButton("as_reserves");
		_saveTemplate = window.FindButton("save_template");
		_allowed = window.FindTextBox("allowed_value");
		_combinedArms = window.FindTextBox("combined_arms_bonus_value");
		window.FindIcon("total_sof")?.SetFrame(1);

		foreach ((string element, string _) in new CDesignTotals(Array.Empty<CSubUnit>()).Figures())
		{
			if (window.FindTextBox(element) is { } box)
			{
				_figures[element] = box;
			}
		}
		for (int group = 1; group <= Simulation.State.CombinedArmsGroups.Count; group++)
		{
			_indicators.Add(window.TryFindIcon(Indicator + group.ToString(CultureInfo.InvariantCulture)));
		}

		// A button for each template the country has, which is twelve: its file's, and after them the empty ones a
		// design may be kept in. An empty one's button empties the design as any other puts its own in.
		for (int index = 0; index < MostTemplates; index++)
		{
			CGuiButton? button = window.TryFindButton(TemplateButton + (index + 1).ToString(CultureInfo.InvariantCulture));
			_templates.Add(button);
			if (button is null || index >= Player.Templates.Count)
			{
				continue;
			}
			int template = index;
			button.SetText(Context.Localisation.Localise(Player.Templates[index].Name));
			button.Pressed += () => LoadTemplate(template);
		}
		if (_saveTemplate is not null)
		{
			_saveTemplate.Pressed += () =>
			{
				if (_template >= 0)
				{
					Simulation.Post(new CSetTemplateCommand(Player.Tag, _template, _design.Select(type => type.Key)));
				}
			};
		}

		SetTooltips(window);
		AddNaming(window);
	}

	/// <summary>An enhanced game's box with the next division's name and the window behind its button, where the mod declares them.</summary>
	private void AddNaming(CGuiWindow window)
	{
		if (!Simulation.State.Rules.Enhanced || Context.Types.FindWindow(CDivisionNaming.WindowName) is null
			|| CGuiWindow.Create(Context, CDivisionNaming.WindowName) is not { } box)
		{
			return;
		}
		window.AddChild(box);
		_nextName = box.FindTextBox(CDivisionNaming.NextElement);
		if (_nextName is not null)
		{
			// The whole of a name too long for the box.
			_nextName.Tooltip = () => new CTooltip { Text = _nextNameShown };
		}

		CGuiButton? edit = box.FindButton(CDivisionNaming.EditName);
		if (Context.Types.FindWindow(CDivisionNaming.EditorName) is null
			|| CGuiWindow.Create(Context, CDivisionNaming.EditorName) is not { } editor)
		{
			if (edit is not null)
			{
				edit.Visible = false;
			}
			return;
		}
		// Over the picker, as the picker is over the designer; and it goes with them.
		AddChild(editor);
		editor.ShowQuietly(false);
		_namesEditor = editor;
		BuildNamesEditor(editor);
		Closed += CloseNamesEditor;
		if (edit is not null)
		{
			edit.Tooltip = () => new CTooltip { Text = Context.Localisation.Localise(CDivisionNaming.EditTipKey) };
			edit.Pressed += OpenNamesEditor;
		}
	}

	private void BuildNamesEditor(CGuiWindow editor)
	{
		_namesText = editor.FindTextBox(CDivisionNaming.TextName);
		_namesFirst = editor.FindTextBox(CDivisionNaming.FirstName);
		_namesPreview = editor.FindTextBox(CDivisionNaming.NextElement);
		CGuiButton? reset = editor.FindButton(CDivisionNaming.ResetName);
		Func<CTooltip> firstTip = () => new CTooltip { Text = Context.Localisation.Localise(CDivisionNaming.FirstTipKey) };
		if (_namesText is not null)
		{
			_namesText.GivesUpKeyboard = true;
			_namesText.Entered += AcceptNames;
			if (_namesText.Editor is { } text)
			{
				text.MostCharacters = CDivisionNames.MostCharacters;
				text.AlsoRefused = CDivisionNames.Refused;
			}
		}
		if (_namesFirst is not null)
		{
			_namesFirst.GivesUpKeyboard = true;
			_namesFirst.Entered += AcceptNames;
			_namesFirst.Typed += () => _firstSet = true;
			_namesFirst.Tooltip = firstTip;
			if (_namesFirst.Editor is { } number)
			{
				number.MostCharacters = CDivisionNaming.MostDigits;
				number.Accepts = char.IsAsciiDigit;
			}
		}
		if (reset is not null)
		{
			reset.Tooltip = firstTip;
			reset.Pressed += () =>
			{
				_firstSet = true;
				Set(_namesFirst, "1");
			};
		}
		if (editor.FindButton(CDivisionNaming.AcceptName) is { } accept)
		{
			accept.Pressed += AcceptNames;
		}
		if (editor.FindButton(CDivisionNaming.CancelName) is { } cancel)
		{
			cancel.Pressed += CloseNamesEditor;
		}
	}

	/// <summary>
	/// A character neither box takes - a letter in the number's, a quotation mark in the text's - goes no further while one
	/// of them has the keyboard: the designer's own Close has the shortcut <c>c</c>, and the space bar starts the clock.
	/// The boxes, being under this in the tree, are asked first.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventKey { Pressed: true } key && (key.Unicode >= ' ' || key.Keycode == Key.Space)
			&& (!key.CtrlPressed || key.AltPressed)
			&& (_namesText?.HasKeyboard == true || _namesFirst?.HasKeyboard == true)
			&& Context.TypingElsewhere?.Invoke() != true)
		{
			GetViewport().SetInputAsHandled();
		}
	}

	private void OpenNamesEditor()
	{
		if (_namesEditor is null || _namesEditor.IsUp)
		{
			return;
		}
		_firstSet = false;
		Set(_namesText, _nameScheme);
		_namesEditor.ShowAgain();
		ShowNamesEditor();
		_namesText?.TakeKeyboard();
	}

	private void CloseNamesEditor()
	{
		if (_namesEditor is not { IsUp: true })
		{
			return;
		}
		// On its way out by a mod's motion it is still seen: nothing more is typed into it.
		if (_namesText?.HasKeyboard == true || _namesFirst?.HasKeyboard == true)
		{
			Context.KeyboardFocus = null;
		}
		_namesEditor.HideGoing();
	}

	/// <summary>The number the player set, or that the text's count is to stay.</summary>
	private int FirstNumber => _firstSet ? CDivisionNaming.First(_namesFirst?.Text ?? "") : CSetDivisionNamesCommand.CountAsItIs;

	/// <summary>The names as written are the design's from here on, and the chosen template's.</summary>
	private void AcceptNames()
	{
		if (_namesEditor is not { IsUp: true })
		{
			return;
		}
		_nameScheme = CDivisionNames.Clean(_namesText?.Text);
		Simulation.Post(new CSetDivisionNamesCommand(Player.Tag, _template, _nameScheme, FirstNumber));
		CloseNamesEditor();
	}

	protected override void EachFrame(double delta) => ShowNaming(delta);

	/// <summary>What the next division is called in the box, and as it would be by what is written in the window.</summary>
	private void ShowNaming(double delta)
	{
		if (_nextName is null)
		{
			return;
		}
		// At once when something here changes it, and now and then for what the game does: nothing is made to find that out.
		bool editing = _namesEditor is { IsUp: true };
		(int, string, bool, string?, string?) shownFor = (_changes, _nameScheme, editing && _firstSet, editing ? _namesText?.Text : null, editing ? _namesFirst?.Text : null);
		_nextNameAge += delta;
		if (shownFor == _nextNameFor && (_nextNameAge < NextNameSeconds || Simulation.Executed == _nextNameAt))
		{
			return;
		}
		_nextNameFor = shownFor;
		_nextNameAt = Simulation.Executed;
		_nextNameAge = 0;
		_nextNameShown = CDivisionNaming.Next(Simulation.State, Player, _nameScheme, _design).Name;
		Set(_nextName, _nextNameShown);
		if (editing)
		{
			ShowNamesEditor();
		}
	}

	private void ShowNamesEditor()
	{
		string scheme = CDivisionNames.Clean(_namesText?.Text);
		(int number, string name) = CDivisionNaming.Next(Simulation.State, Player, scheme, _design, FirstNumber);
		if (!_firstSet)
		{
			Set(_namesFirst, (number > 0 ? number : CDivisionNames.Counter(Player, scheme)).ToString(CultureInfo.InvariantCulture));
		}
		Set(_namesPreview, CDivisionNaming.NextLine(Context.Localisation.Localise, name));
	}

	/// <summary>
	/// Both windows answer by the element's name, the picker's headers among them. The bonus is
	/// a text box, which lets the mouse through until it is given a tooltip of its own.
	/// </summary>
	private void SetTooltips(CGuiWindow window)
	{
		Func<string, string> localise = Context.Localisation.Localise;
		CTooltip For(string element) => CBuilderTooltips.ForDesigner(localise, Simulation.State.CombinedArmsGroups,
			TerrainSummary, element, group => CDesignerLines.UnderGroup(localise, Simulation.State, Player, group));
		window.SetTooltips(For);
		_picker?.SetTooltips(For);
		if (_combinedArms is not null)
		{
			_combinedArms.Tooltip = () => For(CBuilderTooltips.CombinedArmsBonus);
		}
	}

	private string TerrainSummary()
	{
		CGameState state = Simulation.State;
		var brigades = _design.Select(type => CBuilderLists.AsBuiltToday(Player, type, out long _).Stats).ToList();
		string summary = CBuilderTooltips.TerrainSummary(Context.Localisation.Localise, state.Defines, state.Terrains, brigades,
			state.Rules.Has(Sim.Rules.EFix.ShownFigures));
		// An enhanced game's first line: whether the design may be dropped by parachute (builders.md, section 11).
		return CDesignerLines.OverTerrainSummary(Context.Localisation.Localise, state,
			_design.Select((type, index) => (type, brigades[index])).ToList(), summary);
	}

	protected override void Opened()
	{
		CloseNamesEditor();
		Populate();
	}

	private static IEnumerable<string> SortButtons()
	{
		yield return CBuilderLists.SortByPriority;
		foreach (CBuilderColumn column in CBuilderLists.Land)
		{
			yield return column.SortButton;
		}
	}

	/// <summary>
	/// A click on a column sorts by it, largest first the first time and the other way
	/// the next - each column remembering which is its turn.
	/// </summary>
	private void SortBy(string button)
	{
		if (CBuilderLists.SortStatistic(CBuilderLists.Land, button) is not { } statistic)
		{
			return;
		}
		_sortBy = statistic;
		_sortSmallestFirst = _smallestFirst.GetValueOrDefault(button);
		_smallestFirst[button] = !_sortSmallestFirst;
		Populate();
	}

	/// <summary>The brigades the country may put in a division, as it would build each today.</summary>
	/// <summary>The picker's lines, kept for the next time it is filled.</summary>
	private List<CBuilderListEntry>? _pickerLines;

	private void Populate()
	{
		if (_pickerList is null)
		{
			return;
		}
		CGameState state = Simulation.State;
		List<CSubUnit> brigades = CBuilderLists.Sorted(
			CBuilderLists.AsBuiltToday(state, Player, EUnitBranch.Land), _sortBy, _sortSmallestFirst);
		_pickerLines = CBuilderListEntry.Fill(Context, _pickerList, PickerEntry, CBuilderLists.Land, Player, brigades, _pickerLines);
		foreach (CBuilderListEntry entry in _pickerLines)
		{
			entry.ColourByGroup(state, ListButtonSprite);
			CSubUnitType type = entry.Type;
			entry.Selected += () => Add(type);
		}
	}

	/// <summary>
	/// A brigade goes into the design while there is room, before the first of a lower
	/// priority - so the design is kept in the order of its types' priorities, and its
	/// first brigade is what the division is named for.
	/// </summary>
	private void Add(CSubUnitType type)
	{
		if (_design.Count >= CUnitAvailability.MostBrigades(Simulation.State, Player))
		{
			return;
		}
		long priority = type.Stats[CBuilderLists.Priority].Raw;
		int at = _design.Count;
		while (at > 0 && _design[at - 1].Stats[CBuilderLists.Priority].Raw < priority)
		{
			at--;
		}
		_design.Insert(at, type);
		_changes++;
	}

	/// <summary>Puts brigades in the design by their types' keys, as clicking each in the picker would.</summary>
	public void Design(IEnumerable<string> keys)
	{
		foreach (string key in keys)
		{
			if (Simulation.State.SubUnitTypes.TryGetValue(key, out CSubUnitType? type))
			{
				Add(type);
			}
		}
	}

	private void LoadTemplate(int index)
	{
		if (index >= Player.Templates.Count)
		{
			return;
		}
		_design.Clear();
		_changes++;
		foreach (string key in Player.Templates[index].Brigades)
		{
			if (Simulation.State.SubUnitTypes.TryGetValue(key, out CSubUnitType? type))
			{
				_design.Add(type);
			}
		}
		_template = index;
		_nameScheme = Player.Templates[index].NameScheme;
		CloseNamesEditor();
	}

	protected override void Update()
	{
		CGameState state = Simulation.State;
		if (_saveTemplate is not null)
		{
			_saveTemplate.Visible = _template >= 0;
		}
		for (int index = 0; index < _templates.Count; index++)
		{
			_templates[index]?.SetFrame(index == _template ? 2 : 1);
			Window?.Publish(TemplateFacts[index], index < Player.Templates.Count && Player.Templates[index].Brigades.Count > 0 ? "design" : "empty");
		}
		ShowDesign();

		var brigades = _design.Select(type => CBuilderLists.AsBuiltToday(Player, type, out long _)).ToList();
		_totals = new CDesignTotals(brigades);
		foreach ((string element, string text) in _totals.Figures())
		{
			if (_figures.TryGetValue(element, out CGuiTextBox? box))
			{
				box.Text = text;
			}
		}
		Set(_allowed, CDesignTotals.Allowed(CUnitAvailability.MostBrigades(state, Player)));

		bool[] counted = CCombinedArms.Counted(state, _design);
		for (int index = 0; index < _indicators.Count; index++)
		{
			// The strip holds each group lit and, after them all, each group greyed.
			_indicators[index]?.SetFrame(counted[index] ? index + 1 : index + 1 + counted.Length);
		}
		Set(_combinedArms, CDesignTotals.CombinedArms(CCombinedArms.Bonus(state, Player, _design)));
	}

	/// <summary>The design's own list and what building it teaches, made again when the design has changed.</summary>
	private void ShowDesign()
	{
		string shown = string.Join(",", _design.Select(type => type.Key));
		if (shown == _shownBrigades)
		{
			return;
		}
		_shownBrigades = shown;

		// The first brigade's picture; an empty design leaves it as it was.
		if (_design.Count > 0)
		{
			ShowPhoto(Window?.FindIcon("selected_photo"), _design[0]);
		}
		_designList?.Clear();
		_completion?.Clear();
		for (int index = 0; index < _design.Count; index++)
		{
			CSubUnitType type = _design[index];
			if (_designList is not null && CGuiWindow.CreateEntry(Context, DesignEntry) is { } line)
			{
				if (line.FindTextBox("name") is { } name)
				{
					name.Text = Context.Localisation.Localise(type.Key);
				}
				line.FindIcon("counter_type")?.SetSprite(CounterPrefix + type.Key);
				line.FindIcon("counter_size")?.SetFrame(1);
				if (line.FindButton("cancel") is { } cancel)
				{
					int at = index;
					cancel.Pressed += () =>
					{
						if (at < _design.Count)
						{
							_design.RemoveAt(at);
							_changes++;
						}
					};
				}
				_designList.Add(line);
			}
			if (_completion is not null && CGuiWindow.CreateEntry(Context, CompletionEntry) is { } gain)
			{
				Func<CTooltip> practical = () => CBuilderTooltips.Practical(Context.Localisation.Localise,
					Simulation.State, Player, type.OnCompletion);
				if (gain.FindIcon(CBuilderTooltips.PracticalIcon) is { } icon)
				{
					icon.SetSprite("icon_" + type.OnCompletion);
					icon.Tooltip = practical;
				}
				if (gain.FindTextBox(CBuilderTooltips.PracticalFigure) is { } impact)
				{
					impact.Text = CBuilderText.OnCompletion(type);
					impact.Tooltip = practical;
				}
				_completion.Add(gain);
			}
		}
	}

	protected override CConstruction? Quote()
	{
		return _design.Count == 0 ? null : CBuildQueue.Quote(Player, _design, _reserves?.Checked ?? false);
	}

	/// <summary>
	/// Ours, for a declared window (builders.md, section 15): the totals its columns have no element for, and the men as the
	/// table's lines write them. One division's, whatever number is ordered.
	/// </summary>
	protected override void Quoted(CConstruction? quote)
	{
		if (Window is not { OwnSurface: not null } window)
		{
			return;
		}
		foreach ((string fact, string text) in CDesignTotals.Facts(_totals, quote))
		{
			window.Publish(fact, text);
		}
	}

	/// <summary>Counted up as a brigade is put in or taken out.</summary>
	private int _changes;

	protected override int Chosen() => HashCode.Combine(_changes, _template, _reserves?.Checked ?? false);

	private CDesignTotals _totals = new(Array.Empty<CSubUnit>());

	protected override bool MayOrder()
	{
		return CUnitAvailability.MayBuildDivision(Simulation.State, Player, _design, Serial * Parallel);
	}

	protected override void Order()
	{
		for (int line = 0; line < Parallel; line++)
		{
			Simulation.Post(new COrderUnitCommand(Player.Tag, _design.Select(type => (type.Key, "")),
				size: Serial, isReserve: _reserves?.Checked ?? false, nameScheme: _nameScheme));
		}
	}
}
