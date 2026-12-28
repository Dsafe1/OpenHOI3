using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Interface.AiDebug;
using OpenHOI3.Map;
using OpenHOI3.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents.Journal;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;
using Vector4 = System.Numerics.Vector4;

namespace OpenHOI3.Debug.AiDebug;

/// <summary>
/// The AI debugger (<c>docs/aidebug.md</c>): a developer's window, drawn with Dear ImGui, showing what an AI country's unit
/// agents keep - each theatre's figures and lists, and each land unit's place in them - and the map written over with it
/// (<see cref="CAiDebugLayer"/>). Opened by <c>--aidebug</c> and Shift and 5, or the console's <c>debug ai</c>.
///
/// **It reads the game only between its hours**, as a mod's page does (<c>docs/mechanics/tick.md</c>, section 2): once a
/// second it copies the chosen country out (<see cref="CAiDebugGather"/>), and the window and the map draw from that copy
/// every frame. It posts nothing and changes nothing, so a game plays the same with it open.
/// </summary>
public sealed partial class CAiDebugWindow : Node
{
	/// <summary>How often the snapshot is taken again, in seconds of real time.</summary>
	private const double GatherEvery = 1.0;

	private static readonly Vector4 Warning = new(1f, 0.75f, 0.3f, 1f);
	private static readonly Vector4 Dim = new(0.7f, 0.7f, 0.7f, 1f);

	private Func<CGameState> _state = null!;
	private Func<bool> _gameBusy = null!;
	private CMapView _mapView = null!;
	private CAiDebugLayer _layer = null!;
	private bool _onHost = true;

	private bool _shown;

	/// <summary>The window's title bar and which of its three ways it stands (<c>modwindows.md</c>, section 7, <i>The title bar</i>).</summary>
	private readonly CImGuiWindowFrame _frame = new();
	private CCountryTag? _country;
	private string _filter = "";
	private List<(CCountryTag Tag, string Name, bool Played)> _countries = new();
	private CAiDebugSnapshot? _snapshot;
	private int _theatre;
	private int _unit;

	/// <summary>The unit taken from the map's selection, until a snapshot that has it says which agent's it is.</summary>
	private int _taken;
	private int _pickedProvince;
	private bool _picking;
	private bool _frozen;
	/// <summary>What is drawn on the map: at first the few that do not lie on each other along a front; the rest by the Map tab.</summary>
	private EAiDebugOverlay _overlays = EAiDebugOverlay.Default;
	private ulong _gatheredAt;
	private bool _gatherNow = true;

	/// <summary>The decision journal's entries of the last days, for the chosen country (section 5 of the spec).</summary>
	private readonly CAiDebugJournal _journal = new();
	private CAiDebugDecisionsView _decisions = null!;

	/// <summary>Whether the window has set a journal on the game, which it takes away again once it is shut.</summary>
	private bool _journalSet;

	/// <summary>The decisions' hour shown, by its place among the agent's hours; the latest while <see cref="_followLatest"/>.</summary>
	private int _hourIndex;
	private bool _followLatest = true;
	private long _shownHour = -1;

	/// <summary>What never changes in a game and the window needs while the hours run: names and which provinces are sea.</summary>
	private string[] _provinceNames = Array.Empty<string>();
	private bool[] _isSea = Array.Empty<bool>();

	/// <summary>The colours last handed to the map, so that it is coloured again only when they change.</summary>
	private Dictionary<int, (Color Ground, Color? Stripe)> _colours = new();

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <param name="onHost">This machine runs the AI: alone, or the host of a game between machines.</param>
	public void Setup(Func<CGameState> state, Func<bool> gameBusy, CMapView mapView, Content.Map.CMap map, bool onHost)
	{
		_state = state;
		_gameBusy = gameBusy;
		_mapView = mapView;
		_onHost = onHost;
		_layer = new CAiDebugLayer();
		_layer.Setup(map, () => mapView.InFarView);
		_layer.Visible = false;
		_mapView.AddChild(_layer);
	}

	public override void _Ready()
	{
		Name = "AiDebug";
		ProcessMode = ProcessModeEnum.Always;
		CImGuiTypeface.Ensure();
		_decisions = new CAiDebugDecisionsView(ProvinceText, UnitName, province => _mapView.CentreOn(province), unit =>
		{
			if (_snapshot is { } snapshot)
			{
				ChooseUnit(snapshot, unit);
			}
		});
	}

	public bool IsShown => _shown;

	/// <summary>Whether the key is the window's: the key 5, wherever the layout puts it, with Shift.</summary>
	public static bool IsWindowKey(InputEventKey key)
	{
		return key.ShiftPressed && key.PhysicalKeycode == Key.Key5;
	}

	/// <summary>Opens it where it is shut and shuts it where it is open; answers whether it is open.</summary>
	public bool Toggle()
	{
		SetShown(!_shown);
		return _shown;
	}

	/// <summary>Opens it on a country.</summary>
	/// <param name="agent">The agent shown, by its place in the country's list from 0; one past the list's end shows the first.</param>
	public void Open(CCountryTag country, int agent = 0)
	{
		Choose(country);
		_theatre = Math.Max(0, agent);
		SetShown(true);
	}

	/// <summary>The sectors drawn, as their checkboxes in the Map tab would.</summary>
	public void ShowSectors(bool ofSelected)
	{
		_overlays |= ofSelected ? EAiDebugOverlay.Sectors | EAiDebugOverlay.SectorsOfSelected : EAiDebugOverlay.Sectors;
	}

	/// <summary>The window as its title bar's buttons would leave it: for a run a script drives.</summary>
	public void SetFrame(Interface.Windows.EWindowFrameState state) => _frame.Set(state);

	private void SetShown(bool shown)
	{
		_shown = shown;
		_layer.Visible = shown;
		_picking = false;
		_gatherNow = true;
		if (shown && GetParent() is { } parent)
		{
			// The last child is the first asked for input: a click the window takes, or a pick, reaches nobody else.
			parent.MoveChild(this, -1);
		}
	}

	private void Choose(CCountryTag country)
	{
		if (_country != country)
		{
			_country = country;
			_theatre = 0;
			_unit = 0;
			_pickedProvince = 0;
			_snapshot = null;
			_journal.Clear();
			_followLatest = true;
		}
		_gatherNow = true;
	}

	/// <summary>
	/// While the library wants the mouse, a mouse event is the library's alone, as the mod's window does it; while picking,
	/// the next left click on the map chooses its province and reaches nothing else, and a right click gives the pick up.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (!_shown)
		{
			return;
		}
		if (@event is InputEventMouse && ImGui.GetIO().WantCaptureMouse)
		{
			ImGuiController.WindowInputCallback(@event);
			GetViewport().SetInputAsHandled();
			return;
		}
		if (_picking && @event is InputEventMouseButton { Pressed: true } button)
		{
			if (button.ButtonIndex == MouseButton.Left && _mapView.HoveredProvince > 0)
			{
				_pickedProvince = _mapView.HoveredProvince;
				_picking = false;
				GetViewport().SetInputAsHandled();
			}
			else if (button.ButtonIndex == MouseButton.Right)
			{
				_picking = false;
				GetViewport().SetInputAsHandled();
			}
		}
	}

	public override void _Process(double delta)
	{
		if (!_shown)
		{
			// The map's own colours back once the window is shut - at the first moment between the game's hours.
			if (_colours.Count > 0)
			{
				SetColours(new Dictionary<int, (Color, Color?)>());
			}
			// And the journal off the game: the AI writes nothing more for nobody to read.
			if (_journalSet && !_gameBusy())
			{
				_state().AiJournal = null;
				_journalSet = false;
				_journal.Clear();
			}
			return;
		}
		Gather();
		List<CJournalEntry> hourEntries = UpdateShownHour();
		bool shown = true;
		ImGui.SetNextWindowPos(new System.Numerics.Vector2(940, 120), ImGuiCond.FirstUseEver);
		ImGui.SetNextWindowSize(new System.Numerics.Vector2(620, 720), ImGuiCond.FirstUseEver);
		// The title bar a desktop window's: the bar alone, the whole screen, shut (modwindows.md, section 7, The title bar).
		if (_frame.Begin("AI debugger###openhoi_aidebug", ref shown))
		{
			DrawWindow();
		}
		ImGui.End();
		if (!shown)
		{
			SetShown(false);
			return;
		}
		_layer.Show(_snapshot, _theatre, _unit, _overlays, hourEntries, SelectedForSectors());
		UpdateColours();
	}

	/// <summary>
	/// The units selected on the map, where the sectors are asked for theirs alone; null where they are not. The window
	/// follows a selection of another country's, whose sectors it otherwise would not have.
	/// </summary>
	private List<int>? SelectedForSectors()
	{
		if ((_overlays & EAiDebugOverlay.SectorsOfSelected) == 0)
		{
			return null;
		}
		IReadOnlyList<CUnit> selected = _mapView.Units.Units;
		if (!ReferenceEquals(selected.Count > 0 ? selected[0] : null, _followed))
		{
			_followed = selected.Count > 0 ? selected[0] : null;
			if (_followed is { } first && first.Owner != _country)
			{
				Choose(first.Owner);
			}
		}
		return selected.Select(unit => unit.Id).ToList();
	}

	/// <summary>The first unit selected when the window last looked, so that a country chosen by hand afterwards stays.</summary>
	private CUnit? _followed;

	/// <summary>The chosen agent's headquarters, 0 for none.</summary>
	private int ChosenHeadquarters()
	{
		return _snapshot is { } snapshot && _theatre < snapshot.Theatres.Count ? snapshot.Theatres[_theatre].HeadquartersId : 0;
	}

	/// <summary>The hours the chosen agent decided anything in, kept.</summary>
	private List<long> AgentHours() => ChosenHeadquarters() is int headquarters and > 0 ? _journal.Hours(headquarters) : new List<long>();

	/// <summary>The decisions' hour shown - the latest while following - and the chosen agent's entries of it.</summary>
	private List<CJournalEntry> UpdateShownHour()
	{
		List<long> hours = AgentHours();
		if (hours.Count == 0)
		{
			_shownHour = -1;
			return new List<CJournalEntry>();
		}
		if (_followLatest)
		{
			_hourIndex = hours.Count - 1;
		}
		_hourIndex = Math.Clamp(_hourIndex, 0, hours.Count - 1);
		_shownHour = hours[_hourIndex];
		return _journal.Of(ChosenHeadquarters(), _shownHour);
	}

	/// <summary>When an hour of the game was, as the window writes it.</summary>
	private string When(long hour)
	{
		return _snapshot is { } snapshot ? CAiDebugJournalText.When(hour, snapshot.Hour, snapshot.Date, snapshot.HourOfDay)
			: hour.ToString(CultureInfo.InvariantCulture);
	}

	private string UnitName(int id)
	{
		return _snapshot is { } snapshot && snapshot.Units.TryGetValue(id, out CAiDebugUnit? unit) ? Shown(unit.Name) : "#" + id.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// The chosen agent's decisions of the hour shown: the hour to choose - the latest, or any kept, by the slider - and its
	/// attack.
	/// </summary>
	private void DrawDecisions()
	{
		List<long> hours = AgentHours();
		string title = "Decisions" + (_shownHour >= 0 ? " - " + When(_shownHour) : "") + "###decisions";
		if (!ImGui.CollapsingHeader(title, ImGuiTreeNodeFlags.DefaultOpen))
		{
			return;
		}
		if (hours.Count == 0)
		{
			CImGuiText.TextColored(Dim, "Nothing decided yet since the window opened: the land block and the attack run on the agent's full pass, "
				+ "and at war every third hour; the commitment as its subordinates are sorted.");
			return;
		}
		ImGui.Checkbox("Latest", ref _followLatest);
		Tip("Follow the newest hour this agent decided anything in. Untick it, or move the slider, to look back over the "
			+ CAiDebugJournal.KeptHours.ToString(CultureInfo.InvariantCulture) + " hours kept.");
		ImGui.SameLine();
		ImGui.SetNextItemWidth(-1);
		int index = _hourIndex;
		// The slider writes the hour's date in place of its number: the library's format, with no place to fill in it.
		if (ImGui.SliderInt("##hour", ref index, 0, hours.Count - 1, When(hours[Math.Clamp(index, 0, hours.Count - 1)])))
		{
			_hourIndex = index;
			_followLatest = false;
		}
		_decisions.DrawAttack(_journal.Of(ChosenHeadquarters(), _shownHour));
	}

	/// <summary>The country copied out again: at once where something new was chosen, then once a second - never while the hours run.</summary>
	private void Gather()
	{
		if (_gameBusy() || !_onHost)
		{
			return;
		}
		CGameState state = _state();
		if (_provinceNames.Length != state.Provinces.Count)
		{
			_provinceNames = state.Provinces.Select(province => Shown(province.Name)).ToArray();
			_isSea = state.Provinces.Select(province => province.IsSea).ToArray();
		}
		// The journal on the game for the country chosen - set, like everything the AI reads, only between the hours - and
		// what it wrote taken every frame it may be, frozen or not, so that nothing is lost.
		if (state.AiJournal?.Country != _country)
		{
			state.AiJournal = _country is { } journalled ? new CAiJournal(journalled) : null;
			_journalSet = state.AiJournal is not null;
		}
		else if (state.AiJournal is { } journal)
		{
			_journal.Add(journal.Take(), state.TotalHours);
		}
		bool due = Time.GetTicksMsec() - _gatheredAt >= GatherEvery * 1000.0;
		if (!_gatherNow && (_frozen || !due))
		{
			return;
		}
		_gatherNow = false;
		_gatheredAt = Time.GetTicksMsec();
		_countries = CAiDebugGather.Countries(state);
		if (_country is null && _countries.FirstOrDefault(entry => !entry.Played) is { Name: not null } first)
		{
			_country = first.Tag;
		}
		_snapshot = _country is { } tag ? CAiDebugGather.Gather(state, tag) : null;
		if (_snapshot is not null && _theatre >= _snapshot.Theatres.Count)
		{
			_theatre = 0;
		}
	}

	private void DrawWindow()
	{
		if (!_onHost)
		{
			CImGuiText.TextColored(Warning, "The AI runs on the host of this game: nothing of it is kept on this machine.");
			return;
		}
		DrawCountryChoice();
		if (_snapshot is not { } snapshot)
		{
			ImGui.TextUnformatted("No country chosen.");
			return;
		}
		ImGui.TextUnformatted(string.Create(CultureInfo.InvariantCulture,
			$"{snapshot.Date} {snapshot.HourOfDay:00}:00 - {snapshot.Theatres.Count} agents, {snapshot.Units.Count} land units"));
		ImGui.SameLine();
		ImGui.Checkbox("Freeze", ref _frozen);
		Tip(CAiDebugText.FreezeTip);
		if (snapshot.Played)
		{
			CImGuiText.TextColored(Warning, "A player plays this country: its agents are never bound, and the AI judges none of its units.");
		}
		else if (!snapshot.RunsUnits)
		{
			CImGuiText.TextColored(Warning, "This country's unit AI is stopped (aipause or a revolt).");
		}
		else if (snapshot.Waiting)
		{
			CImGuiText.TextColored(Warning, "Waiting at the gate: not every theatre has its headquarters yet.");
		}

		if (ImGui.BeginTabBar("aidebug_tabs"))
		{
			if (ImGui.BeginTabItem("Theatre"))
			{
				DrawTheatreTab(snapshot);
				ImGui.EndTabItem();
			}
			if (ImGui.BeginTabItem("Unit"))
			{
				DrawUnitTab(snapshot);
				ImGui.EndTabItem();
			}
			if (ImGui.BeginTabItem("Map"))
			{
				DrawMapTab();
				ImGui.EndTabItem();
			}
			ImGui.EndTabBar();
		}
	}

	private void DrawCountryChoice()
	{
		string preview = _snapshot is { } shown ? Shown(shown.Name) + " (" + shown.Country.Value + ")" : "-";
		ImGui.SetNextItemWidth(260);
		if (ImGui.BeginCombo("Country", preview, ImGuiComboFlags.HeightLarge))
		{
			ImGui.SetNextItemWidth(-1);
			ImGui.InputTextWithHint("##filter", "filter", ref _filter, 32);
			foreach ((CCountryTag tag, string name, bool played) in _countries)
			{
				if (_filter.Length > 0 && !name.Contains(_filter, StringComparison.CurrentCultureIgnoreCase)
					&& !tag.Value.Contains(_filter, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (ImGui.Selectable(name + " (" + tag.Value + ")" + (played ? " - played" : "") + "##" + tag.Value, tag == _country))
				{
					Choose(tag);
				}
			}
			ImGui.EndCombo();
		}
	}

	private void DrawTheatreTab(CAiDebugSnapshot snapshot)
	{
		if (snapshot.Theatres.Count == 0)
		{
			ImGui.TextUnformatted("No agents.");
			return;
		}
		ImGui.SetNextItemWidth(320);
		if (ImGui.BeginCombo("Agent", CAiDebugText.TheatreName(snapshot.Theatres[_theatre])))
		{
			for (int index = 0; index < snapshot.Theatres.Count; index++)
			{
				if (ImGui.Selectable(CAiDebugText.TheatreName(snapshot.Theatres[index]) + "##agent" + index, index == _theatre))
				{
					_theatre = index;
				}
			}
			ImGui.EndCombo();
		}
		CAiDebugTheatre theatre = snapshot.Theatres[_theatre];
		ImGui.SameLine();
		if (theatre.HeadquartersLocation > 0 && ImGui.Button("Show"))
		{
			_mapView.CentreOn(theatre.HeadquartersLocation);
		}

		if (ImGui.BeginTable("aidebug_figures", 4, ImGuiTableFlags.SizingStretchSame))
		{
			Row("Theatre", theatre.Theatre.ToString(CultureInfo.InvariantCulture), "Plan active", YesNo(theatre.Active));
			Row("Stance", CAiDebugText.Stance(theatre.Stance), "Air / naval", CAiDebugText.AirOrNavalStance(theatre.AirStance) + " / "
				+ CAiDebugText.AirOrNavalStance(theatre.NavalStance));
			Row("Our power", CAiDebugText.Thousandths(theatre.OurPower), "Their power", CAiDebugText.Thousandths(theatre.TheirPower));
			Row("Ratio", CAiDebugText.Ratio(theatre.OurPower, theatre.TheirPower), "Enemy power", CAiDebugText.Thousandths(theatre.EnemyPower));
			Row("Division need", CAiDebugText.Thousandths(theatre.DivisionNeed), "Division count", CAiDebugText.Thousandths(theatre.DivisionCount));
			Row("Coverage", CAiDebugText.Thousandths(theatre.Coverage), "Command province", ProvinceText(theatre.CommandProvince));
			Row("Frontier at war", YesNo(theatre.FrontierAtWar), "War candidate", YesNo(theatre.FrontierWarCandidate));
			Row("Plan posted", YesNo(theatre.PlanPosted), "Full pass pending", YesNo(theatre.FullPassPending));
			Row("Land units", theatre.LandUnits.ToString(CultureInfo.InvariantCulture), "Fleets / air",
				theatre.Fleets.ToString(CultureInfo.InvariantCulture) + " / " + theatre.AirUnits.ToString(CultureInfo.InvariantCulture));
			Row("Committed", theatre.Committed.Count.ToString(CultureInfo.InvariantCulture), "Held back",
				theatre.HeldBack.Count.ToString(CultureInfo.InvariantCulture));
			ImGui.EndTable();
		}

		DrawDecisions();

		IReadOnlyList<CAiDebugPosition> positions = theatre.LineOnHoldPositions ? theatre.HoldPositions : theatre.Positions;
		string positionsTitle = (theatre.LineOnHoldPositions ? "Hold positions (Withdraw)" : "Positions") + " - "
			+ positions.Count.ToString(CultureInfo.InvariantCulture) + ", sum " + CAiDebugText.Thousandths(theatre.PositionSum);
		if (ImGui.CollapsingHeader(positionsTitle + "###positions", ImGuiTreeNodeFlags.DefaultOpen)
			&& ImGui.BeginTable("aidebug_positions", 6, ImGuiTableFlags.RowBg | ImGuiTableFlags.Borders | ImGuiTableFlags.ScrollY,
				new System.Numerics.Vector2(0, 220)))
		{
			ImGui.TableSetupScrollFreeze(0, 1);
			// The province's name and number take the room the five figures do not need.
			foreach (string heading in new[] { "Province", "Score", "Want", "Have", "Standing", "Cap" })
			{
				ImGui.TableSetupColumn(heading, ImGuiTableColumnFlags.WidthStretch, heading == "Province" ? 4f : 1f);
			}
			ImGui.TableHeadersRow();
			foreach (CAiDebugPosition position in positions)
			{
				ImGui.TableNextRow();
				ImGui.TableSetColumnIndex(0);
				ProvinceCell(position.Province, "pos");
				Cell(1, CAiDebugText.Thousandths(position.Score));
				Cell(2, position.Want.ToString(CultureInfo.InvariantCulture));
				Cell(3, position.Have.ToString(CultureInfo.InvariantCulture));
				Cell(4, position.Standing.ToString(CultureInfo.InvariantCulture));
				Cell(5, position.Cap.ToString(CultureInfo.InvariantCulture));
			}
			ImGui.EndTable();
		}

		if (ImGui.CollapsingHeader("Objectives and axis - " + theatre.Objectives.Count.ToString(CultureInfo.InvariantCulture) + "###objectives"))
		{
			foreach (CObjective objective in theatre.Objectives)
			{
				ProvinceCell(objective.Province, "obj");
				ImGui.SameLine();
				ImGui.TextUnformatted("priority " + objective.Priority.ToString(CultureInfo.InvariantCulture)
					+ (objective.Hold ? ", hold" : "") + (objective.Invasion ? ", invasion" : ""));
			}
			ProvinceList("Axis", theatre.Axis);
			ProvinceList("Second axis", theatre.Axis2);
		}
		if (ImGui.CollapsingHeader("Hold provinces - " + theatre.HoldProvinces.Count.ToString(CultureInfo.InvariantCulture) + "###holds"))
		{
			foreach ((int province, long score) in theatre.HoldProvinces)
			{
				ProvinceCell(province, "hold");
				ImGui.SameLine();
				ImGui.TextUnformatted(CAiDebugText.Thousandths(score));
			}
		}
		UnitList("Committed", theatre.Committed, snapshot);
		UnitList("Held back", theatre.HeldBack, snapshot);
		if (ImGui.CollapsingHeader("Area and fronts###area"))
		{
			ProvinceList("Area of operations", theatre.Area);
			ProvinceList("Front provinces", theatre.FrontProvinces);
			ProvinceList("Target provinces", theatre.TargetProvinces);
			ProvinceList("Hostile routes", theatre.HostileRoutes);
			ProvinceList("Threatened from the sea", theatre.Threatened);
			ProvinceList("Second ring", theatre.SecondRing);
		}
	}

	private void DrawUnitTab(CAiDebugSnapshot snapshot)
	{
		if (_taken != 0 && snapshot.Units.ContainsKey(_taken))
		{
			ChooseUnit(snapshot, _taken);
			_taken = 0;
		}
		if (_picking)
		{
			CImGuiText.TextColored(Warning, "Click a province on the map; a right click gives it up.");
		}
		else if (ImGui.Button("Pick a province on the map"))
		{
			_picking = true;
		}
		CUnit? selected = _mapView.Units.Units.FirstOrDefault(unit => !unit.IsRemoved && unit.Kind is not (EUnitKind.Navy or EUnitKind.Air));
		ImGui.BeginDisabled(selected is null);
		if (ImGui.Button("Take the unit selected on the map") && selected is not null)
		{
			// Another country's unit takes the window to its country.
			if (selected.Owner != _country)
			{
				Choose(selected.Owner);
			}
			_picking = false;
			_pickedProvince = 0;
			_unit = _taken = selected.Id;
		}
		ImGui.EndDisabled();
		if (_pickedProvince > 0)
		{
			ImGui.TextUnformatted("Units in " + ProvinceText(_pickedProvince) + ":");
			foreach (CAiDebugUnit there in snapshot.Units.Values.Where(unit => unit.Location == _pickedProvince).OrderBy(unit => unit.Kind))
			{
				if (ImGui.Selectable(Shown(there.Name) + " (" + there.Kind + ")##picked" + there.Id.ToString(CultureInfo.InvariantCulture), there.Id == _unit))
				{
					ChooseUnit(snapshot, there.Id);
				}
			}
			if (!snapshot.Units.Values.Any(unit => unit.Location == _pickedProvince))
			{
				CImGuiText.TextColored(Dim, "None of this country's land units.");
			}
		}
		ImGui.Separator();
		if (_unit == 0 || !snapshot.Units.TryGetValue(_unit, out CAiDebugUnit? unit))
		{
			ImGui.TextUnformatted("No unit chosen: pick one on the map, or choose one in the Theatre tab's lists.");
			return;
		}
		ImGui.TextUnformatted(Shown(unit.Name) + " (" + unit.Kind + ", #" + unit.Id.ToString(CultureInfo.InvariantCulture) + ")");
		ImGui.SameLine();
		if (ImGui.Button("Show##unit"))
		{
			_mapView.CentreOn(unit.Location);
		}
		if (ImGui.BeginTable("aidebug_unit", 2, ImGuiTableFlags.SizingStretchProp))
		{
			Pair("Where", ProvinceText(unit.Location));
			Pair("Agent", unit.Theatre >= 0 && unit.Theatre < snapshot.Theatres.Count
				? CAiDebugText.TheatreName(snapshot.Theatres[unit.Theatre]) : "none");
			Pair("Role", CAiDebugText.Role(unit.Role));
			Pair("Parent", unit.ParentId != 0 && snapshot.Units.TryGetValue(unit.ParentId, out CAiDebugUnit? parent) ? Shown(parent.Name) : "-");
			Pair("AI bound for", ProvinceText(unit.AiBound));
			Pair("Walking to", ProvinceText(unit.Destination));
			Pair("Order", unit.Order.ToString());
			Pair("In battle", YesNo(unit.Fighting));
			Pair("Strength / organisation", CAiDebugText.Thousandths(unit.Strength) + " / " + CAiDebugText.Thousandths(unit.Organisation));
			Pair("Attack delay", CAiDebugText.Thousandths(unit.AttackDelay));
			Pair("Sealift target", ProvinceText(unit.SealiftTarget));
			ImGui.EndTable();
		}
		if (ImGui.CollapsingHeader("Decisions about it, the newest first###unitdecisions", ImGuiTreeNodeFlags.DefaultOpen))
		{
			_decisions.DrawUnit(_journal.OfUnit(unit.Id), unit.Id, When);
		}
	}

	private void DrawMapTab()
	{
		// Every text of the tab breaks at the window's edge.
		ImGui.PushTextWrapPos(0f);
		Overlay("Area, theatre and front: near, a dot left of each name - blue area, red front, grey theatre, orange ring "
			+ "target, yellow ring threatened; far, the provinces coloured so", EAiDebugOverlay.Colours);
		Overlay("Positions: score, want, have, cap - red short, yellow over", EAiDebugOverlay.Positions);
		Overlay("Divisions by role under the counters (L, HB, G, ?)", EAiDebugOverlay.Roles);
		Tip(CAiDebugText.RoleLegend());
		ImGui.Indent();
		CImGuiText.TextColored(Dim, CAiDebugText.RoleLegend());
		ImGui.Unindent();
		Overlay("Sectors: each corps' places in a colour of its own - a ring at its stretch of the line, a square at a garrison post - "
			+ "with a line home from its divisions outside it", EAiDebugOverlay.Sectors);
		ImGui.Indent();
		bool ofSelected = (_overlays & EAiDebugOverlay.SectorsOfSelected) != 0;
		if (WrappedCheckbox("Only of the units selected on the map and those under them", ref ofSelected))
		{
			// Asked for on its own it is no use: the sectors come with it.
			_overlays = ofSelected ? _overlays | EAiDebugOverlay.SectorsOfSelected | EAiDebugOverlay.Sectors
				: _overlays & ~EAiDebugOverlay.SectorsOfSelected;
		}
		if (ofSelected && _mapView.Units.Count == 0)
		{
			CImGuiText.TextColored(Dim, "No unit is selected: click a corps, an army or a division on the map.");
		}
		ImGui.Unindent();
		Overlay("Objectives and the axis", EAiDebugOverlay.Objectives);
		Overlay("Hold provinces", EAiDebugOverlay.HoldProvinces);
		Overlay("Command province", EAiDebugOverlay.CommandProvince);
		Overlay("Chosen unit: ring, way and where the AI has it bound", EAiDebugOverlay.ChosenUnit);
		Overlay("The attack and the fallback of the hour shown in the Theatre tab", EAiDebugOverlay.Attacks);
		ImGui.Indent();
		CImGuiText.TextColored(Dim, "At each target: #rank, odds / attack bar, and launched (green), called off (orange) or not (grey).\n"
			+ "From each candidate: green joins and marches in, dashed blue joins and supports, grey passed over - with the test's word.\n"
			+ "Orange from a losing battle: its defenders falling back, \"back\" and the attacker's share at the battle.");
		ImGui.Unindent();
		Overlay("With it, faint lines from the units beside a target that were no candidates", EAiDebugOverlay.NotCandidates);
		ImGui.PopTextWrapPos();
	}

	/// <summary>A checkbox whose text breaks at the window's edge, which the library's own does not; a click on the text counts too.</summary>
	private static bool WrappedCheckbox(string label, ref bool on)
	{
		ImGui.BeginGroup();
		bool changed = ImGui.Checkbox("##" + label, ref on);
		ImGui.SameLine(0f, ImGui.GetStyle().ItemInnerSpacing.X);
		ImGui.TextUnformatted(label);
		if (ImGui.IsItemClicked())
		{
			on = !on;
			changed = true;
		}
		ImGui.EndGroup();
		return changed;
	}

	private void Overlay(string label, EAiDebugOverlay overlay)
	{
		bool on = (_overlays & overlay) != 0;
		if (WrappedCheckbox(label, ref on))
		{
			_overlays = on ? _overlays | overlay : _overlays & ~overlay;
		}
	}

	private void ChooseUnit(CAiDebugSnapshot snapshot, int unit)
	{
		_unit = unit;
		// The theatre follows the unit chosen, so that the map shows its agent's.
		if (snapshot.Units.TryGetValue(unit, out CAiDebugUnit? chosen) && chosen.Theatre >= 0)
		{
			_theatre = chosen.Theatre;
		}
	}

	private void UnitList(string title, IReadOnlyList<int> units, CAiDebugSnapshot snapshot)
	{
		if (!ImGui.CollapsingHeader(title + " - " + units.Count.ToString(CultureInfo.InvariantCulture) + "###" + title))
		{
			return;
		}
		foreach (int id in units)
		{
			string name = snapshot.Units.TryGetValue(id, out CAiDebugUnit? unit) ? Shown(unit.Name) + " at " + ProvinceText(unit.Location) : "#" + id;
			if (ImGui.Selectable(name + "##" + title + id.ToString(CultureInfo.InvariantCulture), id == _unit))
			{
				ChooseUnit(snapshot, id);
			}
		}
	}

	private void ProvinceList(string title, IReadOnlyList<int> provinces)
	{
		ImGui.TextUnformatted(title + " (" + provinces.Count.ToString(CultureInfo.InvariantCulture) + "):");
		ImGui.SameLine();
		CImGuiText.TextWrapped(provinces.Count == 0 ? "-" : string.Join(", ", provinces.Select(ProvinceText)));
	}

	/// <summary>A province's name and number as a line that centres the map on it when clicked.</summary>
	private void ProvinceCell(int province, string list)
	{
		if (ImGui.Selectable(ProvinceText(province) + "##" + list + province.ToString(CultureInfo.InvariantCulture)))
		{
			_mapView.CentreOn(province);
		}
	}

	private string ProvinceText(int province)
	{
		if (province <= 0)
		{
			return "-";
		}
		string name = province < _provinceNames.Length ? _provinceNames[province] : "";
		return name + " (" + province.ToString(CultureInfo.InvariantCulture) + ")";
	}

	private static string YesNo(bool value) => value ? "yes" : "no";

	/// <summary>A name of the game's as the window draws it: in a Chinese game read as its characters (<see cref="Screens.CImGuiText"/>).</summary>
	private static string Shown(string name) => Screens.CImGuiText.Shown(name);

	/// <summary>
	/// A tooltip over the item drawn last, while the pointer rests on it: the text as it is, the library's own tooltip call
	/// taking a format, in which a percent sign would begin a place to fill.
	/// </summary>
	private static void Tip(string text)
	{
		if (ImGui.IsItemHovered())
		{
			ImGui.BeginTooltip();
			ImGui.PushTextWrapPos(ImGui.GetFontSize() * 32f);
			ImGui.TextUnformatted(text);
			ImGui.PopTextWrapPos();
			ImGui.EndTooltip();
		}
	}

	private static void Row(string label, string value, string label2, string value2)
	{
		ImGui.TableNextRow();
		Cell(0, label);
		Cell(1, value);
		Cell(2, label2);
		Cell(3, value2);
	}

	private static void Pair(string label, string value)
	{
		ImGui.TableNextRow();
		Cell(0, label);
		Cell(1, value);
	}

	private static void Cell(int column, string text)
	{
		ImGui.TableSetColumnIndex(column);
		ImGui.TextUnformatted(text);
	}

	/// <summary>The map's colours from the chosen theatre, handed over only when they change.</summary>
	private void UpdateColours()
	{
		var colours = new Dictionary<int, (Color Ground, Color? Stripe)>();
		if ((_overlays & EAiDebugOverlay.Colours) != 0 && _snapshot is { } snapshot && _theatre < snapshot.Theatres.Count)
		{
			CAiDebugTheatre theatre = snapshot.Theatres[_theatre];
			var targets = new HashSet<int>(theatre.TargetProvinces);
			var threatened = new HashSet<int>(theatre.Threatened);
			void Paint(IEnumerable<int> provinces, Color ground)
			{
				foreach (int province in provinces)
				{
					if (province > 0 && province < _isSea.Length && !_isSea[province])
					{
						colours[province] = (ground, null);
					}
				}
			}
			Paint(theatre.TheatreProvinces, new Color(0.42f, 0.47f, 0.58f));
			Paint(theatre.Area, new Color(0.3f, 0.55f, 0.92f));
			Paint(theatre.FrontProvinces, new Color(0.8f, 0.27f, 0.22f));
			foreach (int province in targets.Concat(threatened))
			{
				if (province > 0 && province < _isSea.Length && !_isSea[province])
				{
					Color ground = colours.TryGetValue(province, out var had) ? had.Ground : new Color(0.3f, 0.3f, 0.3f);
					colours[province] = (ground, threatened.Contains(province) ? new Color(1f, 0.95f, 0.2f) : new Color(1f, 0.6f, 0.1f));
				}
			}
		}
		SetColours(colours);
	}

	private void SetColours(Dictionary<int, (Color Ground, Color? Stripe)> colours)
	{
		if (colours.Count == _colours.Count && colours.All(entry => _colours.TryGetValue(entry.Key, out var had) && had == entry.Value))
		{
			return;
		}
		// Coloured again only between the game's hours: the map's own mode reads the game for every other province.
		if (_gameBusy())
		{
			return;
		}
		_colours = colours;
		_mapView.OverrideColours = colours.Count == 0 ? null : id => _colours.TryGetValue(id, out var colour) ? colour : null;
		_mapView.RefreshColours();
	}
}
