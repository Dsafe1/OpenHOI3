using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Script;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Diplomacy;
using OpenHOI3.Sim.Occupation;
using OpenHOI3.Sim.Politics;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Screens;

/// <summary>
/// The politics screen, <c>country_politics</c>: the government's lines, the parties' pie, organisation bars and legend,
/// the cabinet with the choice of a minister, the laws with the choice of a law and its confirmation, the occupied
/// countries with the choice of a policy (<c>docs/mechanics/occupation.md</c>, section 4), mobilisation and strategic
/// warfare. The pie, the bars, the legend and the government's lines are set when the screen goes up and not
/// while it is up, as in the original. See <c>docs/mechanics/politics.md</c>, section 11.
/// </summary>
public sealed partial class CPoliticsView : CCountryView
{
	private const string ConfirmWindowName = "DefaultDialog";

	private static readonly (string Icon, string Value, string Key)[] Warfare =
	{
		("convoys_icon", "convoys_val", "POL_SW_CON"),
		("allies_icon", "allies_val", "POL_SW_ALL"),
		("bombs_icon", "bombs_val", "POL_SW_BOM"),
	};

	private readonly List<CMinisterEntry> _cabinet = new();
	private CCountry? _cabinetFor;
	private CGuiListBox? _ministerList1;
	private CGuiListBox? _ministerList2;
	private CGuiWindow? _ministerSelect;
	private CGuiListBox? _ministerChoices;

	private readonly List<CLawEntry> _laws = new();
	private CGuiListBox? _lawList;
	private CGuiWindow? _lawSelect;
	private CGuiListBox? _lawChoices;
	private Control? _confirm;
	private CGuiWindow? _confirmWindow;
	private CLaw? _confirmLaw;

	private readonly List<CPolicyEntry> _policies = new();
	private CGuiListBox? _policyList;
	private CGuiWindow? _policySelect;
	private CGuiButton? _puppet;
	private CGuiButton? _liberate;
	private CConfirmDialog? _puppetDialog;
	private Func<bool>? _confirmStaysOpen;
	private CGuiListBox? _policyChoices;

	private CGuiIcon? _pie;
	private List<(int Percent, CColor Colour)> _slices = new();

	/// <summary>The legend's rows and the organisation bars, each with its ideology's place among the slices.</summary>
	private readonly Dictionary<Node, int> _parties = new();
	private int _pointed = -1;
	private CGuiWindow? _warfare;
	private CGuiButton? _mobilise;
	private CGuiButton? _demobilise;
	private CGuiButton? _revolt;

	protected override string WindowName => "country_politics";
	protected override string TopColourName => "topcolor_politics";

	/// <summary>The whole window taken while the AI runs politics, as the original's base does, and greyed.</summary>
	protected override Sim.Settings.EAutomation? AutomationArea => Sim.Settings.EAutomation.Politics;

	private CGameState State => Simulation.State;

	private string Localise(string key) => Context.Localisation.Localise(key);

	protected override void Build(CGuiWindow window)
	{
		_ministerList1 = window.FindListBox("minister_list1");
		_ministerList2 = window.FindListBox("minister_list2");
		_ministerSelect = window.FindWindow("minister_select_win");
		_ministerChoices = _ministerSelect?.FindListBox("minister_list_select_new");
		if (_ministerSelect?.FindButton("cancel") is { } cancelMinister)
		{
			cancelMinister.Pressed += CloseMinisterSelection;
		}
		_ministerSelect?.PutAwayBy(CloseMinisterSelection);
		_lawList = window.FindListBox("laws_listbox");
		_lawSelect = window.FindWindow("law_selection_window");
		_lawChoices = _lawSelect?.FindListBox("law_list");
		if (_lawSelect?.FindButton("cancel") is { } cancelLaw)
		{
			cancelLaw.Pressed += () => _lawSelect.HideGoing();
		}
		_lawSelect?.PutAwayBy(_lawSelect.HideGoing);
		_policyList = window.FindListBox(COccupationText.ListName);
		_policySelect = window.FindWindow(COccupationText.WindowName);
		_policyChoices = _policySelect?.FindListBox(COccupationText.ChoiceListName);
		if (_policySelect?.FindButton("cancel") is { } cancelPolicy)
		{
			cancelPolicy.Pressed += () => _policySelect.HideGoing();
		}
		_policySelect?.PutAwayBy(_policySelect.HideGoing);

		_mobilise = window.FindButton("mobilize");
		_demobilise = window.FindButton("demobilize");
		_revolt = window.FindButton("revolt");
		if (_mobilise is not null)
		{
			_mobilise.Pressed += () => Simulation.Post(new CToggleMobilisationCommand(Player.Tag, true));
			_mobilise.Tooltip = () => CPoliticsTooltips.Mobilise(Localise, State, Player);
		}
		if (_demobilise is not null)
		{
			_demobilise.Pressed += () => Simulation.Post(new CToggleMobilisationCommand(Player.Tag, false));
			_demobilise.Tooltip = () => CPoliticsTooltips.Demobilise(Localise, State, Player);
		}
		// Organized Revolt: a government in exile's undergrounds in its own land raised at once (undergrounds.md, section 6).
		if (_revolt is not null)
		{
			_revolt.Pressed += () => Simulation.Post(new CSpawnFullRevoltCommand(Player.Tag));
			_revolt.Tooltip = () => CPoliticsTooltips.Revolt(Localise, State, Player);
		}
		_puppet = window.FindButton("create_puppet");
		if (_puppet is not null)
		{
			_puppet.Pressed += OpenPuppetSelection;
			_puppet.Tooltip = () => CPuppetRowsText.PuppetTooltip(Localise, State, Player);
		}
		_liberate = window.FindButton("liberate_country");
		if (_liberate is not null)
		{
			_liberate.Pressed += OpenLiberateSelection;
			_liberate.Tooltip = () => CPuppetRowsText.LiberateTooltip(Localise, State, Player);
		}
		foreach (string name in new[] { "puppet_select", "liberate_select" })
		{
			if (window.FindWindow(name)?.TryFindButton("back_button") is { } back)
			{
				back.Pressed += HideSelections;
			}
			window.FindWindow(name)?.PutAwayBy(HideSelections);
		}

		_warfare = window.FindWindow("strat_warfare");
		if (_warfare is not null)
		{
			foreach ((string icon, string value, string key) in Warfare)
			{
				if (_warfare.TryFindIcon(icon) is { } picture)
				{
					picture.Tooltip = () => new CTooltip { Text = Localise(key + "_IRO"), Delayed = Localise(key + "_DRO") };
				}
				if (_warfare.FindTextBox(value) is { } figure)
				{
					string kind = key;
					figure.Tooltip = () => CPoliticsTooltips.WarfareFigure(Localise, kind, Entries(kind));
				}
			}
		}

		_pie = window.TryFindIcon("political_popularity_chart");
		if (_pie is not null)
		{
			_pie.Tooltip = PieTooltip;
		}
		if (window.TryFindIcon("ruling_ideology_icon") is { } ruling)
		{
			// On a declared page with its ideology, as its slice of the pie says it.
			ruling.Tooltip = () => new CTooltip { Text = window.IsDeclared ? PartyInFull(Player.RulingIdeology) : CPartyText.Name(Localise, Player.RulingIdeology, Player.Tag.Value) };
		}
		if (window.TryFindIcon("faction_symbol_icon") is { } symbol)
		{
			symbol.Tooltip = () => CAlignment.FactionGroup(State, Player) is { } faction
				? CDiplomacyTooltips.Faction(Localise, faction, State)
				: new CTooltip();
		}
		if (window.FindWindow("org_chart") is { } chart)
		{
			foreach (CIdeology ideology in State.Ideologies.Skip(1))
			{
				if (chart.TryFindIcon(ideology.Name + "_org") is { } bar)
				{
					int index = ideology.Index;
					_parties[bar] = index - 1;
					bar.Tooltip = () => CPoliticsTooltips.Organisation(Localise, State, Player, index);
				}
			}
			// A party of the files that a submod has not, whose bar would stand empty.
			foreach (CGuiIcon bar in chart.GetChildren().OfType<CGuiIcon>().Where(icon => icon.GuiType.Name.EndsWith("_org", StringComparison.OrdinalIgnoreCase)))
			{
				if (!_parties.ContainsKey(bar))
				{
					bar.Visible = false;
				}
			}
		}
		FillLegend(window);
		MakeCabinet();
	}

	protected override void Opened()
	{
		if (!ReferenceEquals(_cabinetFor, Player))
		{
			MakeCabinet();
		}
		foreach (CMinisterEntry row in _cabinet)
		{
			row.Refresh();
		}
		FillPie();
		SetOrganisationBars();
		TellParties(-1);
		foreach (string name in new[] { "minister_select_win", "law_selection_window", "policy_selection_window", "puppet_select", "liberate_select" })
		{
			if (Window?.FindWindow(name) is { } hidden)
			{
				hidden.Visible = false;
			}
		}
		CloseMinisterSelection();
		SetGovernmentLabels();
		FillLaws();
		FillPolicies();
		if (Window?.TryFindIcon("faction_symbol_icon") is { } symbol)
		{
			int frame = CDiplomacyScreenText.FactionFrame(State, Player);
			symbol.Visible = frame > 0;
			if (frame > 0)
			{
				symbol.SetFrame(frame);
			}
		}
	}

	protected override void Closing()
	{
		_confirm?.QueueFree();
		_confirm = null;
	}

	/// <summary>Every frame while it is up.</summary>
	protected override void Refresh()
	{
		if (_ministerList1 is { Visible: true })
		{
			foreach (CMinisterEntry row in _cabinet)
			{
				row.Refresh();
			}
		}
		if (_laws.Any(row => !Player.Laws.TryGetValue(row.Group.Name, out CLaw? law) || law != row.Law))
		{
			FillLaws();
		}
		foreach (CPolicyEntry row in _policies)
		{
			row.Refresh();
		}
		RefreshButtons();
		if (PartyPointed() is var pointed && pointed != _pointed)
		{
			TellParties(pointed);
		}
		if (_warfare is not null)
		{
			Set(_warfare.FindTextBox("convoys_val"), CPoliticsScreenText.StrategicWarfare(Player.StrategicWarfare.ConvoyImpact));
			Set(_warfare.FindTextBox("allies_val"), CPoliticsScreenText.StrategicWarfare(Player.StrategicWarfare.AlliesImpact));
			Set(_warfare.FindTextBox("bombs_val"), CPoliticsScreenText.StrategicWarfare(Player.StrategicWarfare.BombingImpact));
		}
		// The confirmation goes when its law stops being allowed.
		if (_confirm is not null && _confirmLaw is not null && !CLaws.IsAllowed(State, Player, _confirmLaw))
		{
			CloseConfirm();
		}
	}

	/// <summary>
	/// The three buttons on one spot: rising up alone for a government in exile; otherwise standing down where mobilised
	/// and mobilising where not, both greyed at war.
	/// </summary>
	private void RefreshButtons()
	{
		if (_puppet is not null)
		{
			_puppet.Disabled = CCountryLists.PossibleVassals(State, Player).Count == 0;
		}
		if (_liberate is not null)
		{
			_liberate.Disabled = CCountryLists.PossibleLiberations(State, Player).Count == 0;
		}
		if (_puppetDialog is { IsOpen: true } && _confirmStaysOpen?.Invoke() == false)
		{
			_puppetDialog.Close();
		}
		bool exile = Player.InExile;
		bool atWar = State.IsAtWar(Player.Tag);
		if (_revolt is not null)
		{
			_revolt.Visible = exile;
			_revolt.Disabled = !OpenHOI3.Sim.Revolts.CUndergrounds.MayRevolt(State, Player);
		}
		if (_mobilise is not null)
		{
			_mobilise.Visible = !exile && !Player.Mobilised;
			_mobilise.Disabled = atWar;
		}
		if (_demobilise is not null)
		{
			_demobilise.Visible = !exile && Player.Mobilised;
			_demobilise.Disabled = atWar;
		}
	}

	private IReadOnlyList<(long Hour, long Value)> Entries(string key)
	{
		CStrategicWarfare warfare = Player.StrategicWarfare;
		return key switch
		{
			"POL_SW_CON" => warfare.Convoys,
			"POL_SW_ALL" => warfare.Allies,
			_ => warfare.Bombing,
		};
	}

	private void SetGovernmentLabels()
	{
		if (Window is null)
		{
			return;
		}
		Set(Window.FindTextBox("government_type"), CPoliticsScreenText.GovernmentName(Localise, Player));
		Set(Window.FindTextBox("government_desc"), CPoliticsScreenText.ElectionsLine(Localise, State, Player));
		Set(Window.FindTextBox("ruling_ideology"), CPartyText.Name(Localise, Player.RulingIdeology, Player.Tag.Value));
		Window.Publish("ruling_full", PartyInFull(Player.RulingIdeology));
		if (Window.TryFindIcon("ruling_ideology_icon") is { } icon && State.Ideology(Player.RulingIdeology) is { } ruling)
		{
			icon.Tint(ruling.Colour.ToGodot());
		}
	}

	private void FillPie()
	{
		_slices = CPoliticsScreenText.PieSlices(State, Player);
		_pie?.SetSlices(_slices.Select(slice => (slice.Percent, slice.Colour.ToGodot())).ToList());
	}

	/// <summary>
	/// What a declared window shows of a party beyond the original's elements (<c>docs/mechanics/politics.md</c>, section 11), as
	/// facts: on each row of the legend its share of the people, its organisation and whether the pointer is on it; on the
	/// screen the party pointed at - in the pie, the legend or its bar - or the ruling one where none is.
	/// </summary>
	private void TellParties(int pointed)
	{
		_pointed = pointed;
		foreach ((Node node, int party) in _parties)
		{
			if (node is CGuiWindow row && IsInstanceValid(row))
			{
				row.Publish("party_share", Share(party).ToString(CultureInfo.InvariantCulture));
				row.Publish("party_organisation", Organised(party).ToString(CultureInfo.InvariantCulture));
				row.Publish("party_pointed", party == pointed ? "yes" : "no");
				row.Publish("party_organisation_tip", OrganisationTip(party + 1));
			}
		}
		if (_pie is not null)
		{
			_pie.ChosenSlice = pointed;
		}
		if (Window is null || (pointed >= 0 ? State.Ideologies.ElementAtOrDefault(pointed + 1) : State.Ideology(Player.RulingIdeology)) is not { } shown)
		{
			return;
		}
		int place = shown.Index - 1;
		Window.Publish("party_name", CPartyText.Name(Localise, shown.Name, Player.Tag.Value));
		Window.Publish("party_full", PartyInFull(shown.Name));
		Window.Publish("party_colour", "#" + shown.Colour.ToGodot().ToHtml(false));
		Window.Publish("party_share", Share(place).ToString(CultureInfo.InvariantCulture));
		Window.Publish("party_organisation", Organised(place).ToString(CultureInfo.InvariantCulture));
		Window.Publish("party_pointed", pointed >= 0 ? "yes" : "no");
	}

	/// <summary>A party as its tooltip names it: its name for the country, its ideology's in brackets where the two differ.</summary>
	private string PartyInFull(string ideology) => ideology.Length > 0 ? CPartyText.Qualified(Localise, ideology, Player.Tag.Value) : "";

	private int Share(int party) => party >= 0 && party < _slices.Count ? _slices[party].Percent : 0;

	private int Organised(int party) => party + 1 < Player.Organisation.Count ? CPoliticsScreenText.OrganisationBar(Player, party + 1) : 0;

	/// <summary>The party the pointer is on: a slice of the pie, a row of the legend or an organisation bar; -1 for none.</summary>
	private int PartyPointed()
	{
		for (Node? at = GetViewport()?.GuiGetHoveredControl(); at is not null && at != this; at = at.GetParent())
		{
			if (at == _pie)
			{
				return _pie!.SliceAt(_pie.MouseAt);
			}
			if (_parties.TryGetValue(at, out int party))
			{
				return party;
			}
		}
		return -1;
	}

	/// <summary>The slice under the mouse: slice i is ideology i + 1.</summary>
	private CTooltip PieTooltip()
	{
		if (_pie is null)
		{
			return new CTooltip();
		}
		int slice = _pie.SliceAt(_pie.MouseAt);
		return slice < 0 || slice >= _slices.Count
			? new CTooltip()
			: CPoliticsTooltips.Slice(Localise, State, Player, slice + 1, _slices[slice].Percent);
	}

	/// <summary>Each ideology's bar, filled to its organisation in whole percent, in its colour.</summary>
	private void SetOrganisationBars()
	{
		if (Window?.FindWindow("org_chart") is not { } chart)
		{
			return;
		}
		foreach (CIdeology ideology in State.Ideologies.Skip(1))
		{
			if (chart.TryFindIcon(ideology.Name + "_org") is { } bar && ideology.Index < Player.Organisation.Count)
			{
				bar.SetBarColour(ideology.Colour.ToGodot());
				bar.SetProgress(CPoliticsScreenText.OrganisationBar(Player, ideology.Index));
			}
		}
		TellMoreParties(chart);
	}

	private string OrganisationTip(int ideology)
	{
		if (ideology >= Player.Organisation.Count)
		{
			return "";
		}
		CTooltip tip = CPoliticsTooltips.Organisation(Localise, State, Player, ideology);
		return tip.Delayed.Length > 0 ? tip.Text + "\n" + tip.Delayed : tip.Text;
	}

	/// <summary>
	/// The parties the files' chart has no bar for - a submod's own - told to a mod's declaration as the list <c>parties_more</c>, their bars
	/// to be drawn after the others.
	/// </summary>
	private void TellMoreParties(CGuiWindow chart)
	{
		string json = System.Text.Json.JsonSerializer.Serialize(new
		{
			parties_more = State.Ideologies.Skip(1).Where(ideology => ideology.Index < Player.Organisation.Count && chart.TryFindIcon(ideology.Name + "_org") is null)
				.Select(ideology => new
				{
					key = ideology.Name, name = CPartyText.Name(Localise, ideology.Name, Player.Tag.Value), colour = "#" + ideology.Colour.ToGodot().ToHtml(false),
					organisation = CPoliticsScreenText.OrganisationBar(Player, ideology.Index), tip = OrganisationTip(ideology.Index),
				}),
		});
		if (json != _moreParties)
		{
			_moreParties = json;
			Window?.TakeData(json);
		}
	}

	private string _moreParties = "";

	/// <summary>A row for every ideology but the null one, made once, under the country's names then.</summary>
	private void FillLegend(CGuiWindow window)
	{
		if (window.FindListBox("political_legend") is not { } legend)
		{
			return;
		}
		legend.Clear();
		foreach (CIdeology ideology in State.Ideologies.Skip(1))
		{
			if (CGuiWindow.CreateEntry(Context, "political_legend_item") is not { } row)
			{
				continue;
			}
			if (row.FindTextBox("title") is { } title)
			{
				title.Text = CPartyText.Name(Localise, ideology.Name, Player.Tag.Value);
			}
			if (row.TryFindIcon("legend_color") is { } colour)
			{
				colour.Tint(ideology.Colour.ToGodot());
			}
			row.Publish("party_full", PartyInFull(ideology.Name));
			_parties[row] = ideology.Index - 1;
			legend.Add(row);
			// What lies over a declared table's lines - each party's bar of its organisation - is as high as its name needs.
			window.Publish("party_" + ideology.Name, CPartyText.Name(Localise, ideology.Name, Player.Tag.Value));
		}
	}

	/// <summary>The posts in their file's order, the first half on the left and the rest on the right.</summary>
	private void MakeCabinet()
	{
		_cabinetFor = Player;
		_cabinet.Clear();
		_ministerList1?.Clear();
		_ministerList2?.Clear();
		IReadOnlyList<CGovernmentPosition> posts = State.GovernmentPositions;
		int left = posts.Count / 2;
		for (int i = 0; i < posts.Count; i++)
		{
			if (CMinisterEntry.CreateCabinetRow(Context, State, Player, posts[i]) is not { } row)
			{
				continue;
			}
			row.ReplacePressed += OpenMinisterSelection;
			_cabinet.Add(row);
			(i < left ? _ministerList1 : _ministerList2)?.Add(row.Window);
		}
	}

	/// <summary>
	/// The cabinet hidden and the choice shown: every minister of the pool the government accepts who may take the post,
	/// the holder among them.
	/// </summary>
	private void OpenMinisterSelection(CGovernmentPosition post)
	{
		if (_ministerSelect is null || _ministerChoices is null)
		{
			return;
		}
		SetListsVisible(false);
		Set(_ministerSelect.FindTextBox("minister_position"), Localise(post.Name));
		_ministerChoices.Clear();
		foreach (CMinister minister in CPoliticsScreenText.Choices(State, Player, post.Name))
		{
			if (CMinisterEntry.CreateChoice(Context, State, Player, post, minister) is { } row)
			{
				row.SelectPressed += chosen => ChooseMinister(post, chosen);
				_ministerChoices.Add(row.Window);
			}
		}
		_ministerSelect.ShowAgain();
	}

	/// <summary>The choice posted as it is, nothing asked.</summary>
	private void ChooseMinister(CGovernmentPosition post, CMinister minister)
	{
		CloseMinisterSelection();
		Simulation.Post(new CChangeMinisterCommand(Player.Tag, minister.Id, post.Name));
	}

	private void CloseMinisterSelection()
	{
		if (_ministerSelect is not null)
		{
			_ministerSelect.HideGoing();
		}
		SetListsVisible(true);
	}

	private void SetListsVisible(bool visible)
	{
		if (_ministerList1 is not null)
		{
			_ministerList1.Visible = visible;
		}
		if (_ministerList2 is not null)
		{
			_ministerList2.Visible = visible;
		}
	}

	/// <summary>A row for every law group, with the country's law in it.</summary>
	private void FillLaws()
	{
		_laws.Clear();
		if (_lawList is null)
		{
			return;
		}
		_lawList.Clear();
		foreach (CLawGroup group in State.LawGroups)
		{
			if (!Player.Laws.TryGetValue(group.Name, out CLaw? law) || CLawEntry.Create(Context, Player, group, law) is not { } row)
			{
				continue;
			}
			row.SelectPressed += OpenLawSelection;
			_laws.Add(row);
			_lawList.Add(row.Window);
		}
	}

	/// <summary>Every law of the group in its order, unfiltered.</summary>
	private void OpenLawSelection(CLawGroup group)
	{
		if (_lawSelect is null || _lawChoices is null)
		{
			return;
		}
		Set(_lawSelect.FindTextBox("category"), Localise(group.Name));
		_lawChoices.Clear();
		var words = new CScriptWords(Localise, State, Player.Tag);
		string AllowText(CLaw law) => law.Allow is { } allow ? CConditionText.For(words, allow, CEventScope.Start(Player.Tag)) : "";
		foreach (CLaw law in group.Laws)
		{
			if (CPossibleLawEntry.Create(Context, State, Player, law, AllowText) is { } row)
			{
				row.SelectPressed += Confirm;
				_lawChoices.Add(row.Window);
			}
		}
		_lawSelect.ShowAgain();
	}

	/// <summary>The occupied countries, a row each, made as the screen goes up and not while it is up.</summary>
	private void FillPolicies()
	{
		_policies.Clear();
		if (_policyList is null)
		{
			return;
		}
		_policyList.Clear();
		foreach (CCountry occupied in COccupationText.OccupiedCountries(State, Player))
		{
			if (CPolicyEntry.Create(Context, State, Player, occupied) is { } row)
			{
				row.SelectPressed += OpenPolicySelection;
				_policies.Add(row);
				_policyList.Add(row.Window);
			}
		}
	}

	private void HideSelections()
	{
		foreach (string name in new[] { "liberate_select", "puppet_select" })
		{
			if (Window?.FindWindow(name) is { } selection)
			{
				selection.HideGoing();
			}
		}
	}

	/// <summary>The list of countries that may be made a puppet, each row with a flag to press.</summary>
	private void OpenPuppetSelection()
	{
		if (FillSelection("puppet_select", out CGuiListBox? list, out CGuiWindow? selection))
		{
			foreach (CCountry target in CCountryLists.PossibleVassals(State, Player))
			{
				if (CGuiWindow.CreateEntry(Context, "puppet_entry") is not { } row)
				{
					continue;
				}
				Set(row.FindTextBox("name"), target.Name);
				Set(row.FindTextBox("provinces"), CPuppetRowsText.ProvincesLine(Localise, State, Player, target));
				if (row.TryFindButton("vassal_selection_button") is { } flag)
				{
					flag.SetCountry(target);
					flag.Pressed += () => Confirm(target, CPuppetRowsText.PuppetDialogText(Localise, State, Player, target),
						new CCreateVassalCommand(target.Tag, Player.Tag), () => CCountryLists.OwnedCount(State, target.Tag) < 1);
				}
				list!.Add(row);
			}
			selection!.ShowAgain();
		}
	}

	/// <summary>The list of governments in exile that may be liberated.</summary>
	private void OpenLiberateSelection()
	{
		if (FillSelection("liberate_select", out CGuiListBox? list, out CGuiWindow? selection))
		{
			foreach (CCountry target in CCountryLists.PossibleLiberations(State, Player))
			{
				if (CGuiWindow.CreateEntry(Context, "liberate_entry") is not { } row)
				{
					continue;
				}
				Set(row.FindTextBox("name"), target.Name);
				// Ours, for a mod's look: what it gets back, which the original says in the question alone.
				row.Publish("returns", CPuppetRowsText.LiberateDialogText(Localise, State, Player, target));
				if (row.TryFindButton("selection_button") is { } flag)
				{
					flag.SetCountry(target);
					flag.Pressed += () => Confirm(target, CPuppetRowsText.LiberateDialogText(Localise, State, Player, target),
						new CLiberateCountryCommand(target.Tag, Player.Tag), () => target.InExile);
				}
				list!.Add(row);
			}
			selection!.ShowAgain();
		}
	}

	private bool FillSelection(string name, out CGuiListBox? list, out CGuiWindow? selection)
	{
		HideSelections();
		_policySelect?.HideGoing();
		selection = Window?.FindWindow(name);
		list = selection?.FindListBox("select_list");
		list?.Clear();
		return list is not null;
	}

	/// <summary>The country's own dialog, its shields both the target's; it goes by itself when the country stops qualifying.</summary>
	private void Confirm(CCountry target, string text, CCommand command, Func<bool> staysOpen)
	{
		HideSelections();
		_puppetDialog?.Close();
		_puppetDialog = CConfirmDialog.Open(this, Context, "DefaultDialog", target.Name, text,
			new CDialogSubject(command is CLiberateCountryCommand ? "LIBERATE" : "PUPPET"));
		if (_puppetDialog is null)
		{
			return;
		}
		_puppetDialog.Window.TryFindIcon("LeftShield")?.SetCountry(target);
		_puppetDialog.Window.TryFindIcon("RightShield")?.SetCountry(target);
		_puppetDialog.Window.Position += new Vector2(150, 150);
		_confirmStaysOpen = staysOpen;
		_puppetDialog.Agreed += () => Simulation.Post(command);
	}

	/// <summary>Every policy of the file in its order, unfiltered, under the occupied country's name.</summary>
	private void OpenPolicySelection(CCountry occupied)
	{
		if (_policySelect is null || _policyChoices is null)
		{
			return;
		}
		foreach (string name in new[] { "liberate_select", "puppet_select" })
		{
			if (Window?.FindWindow(name) is { } hidden)
			{
				hidden.Visible = false;
			}
		}
		Set(_policySelect.FindTextBox("category"), occupied.Name);
		_policyChoices.Clear();
		foreach (COccupationPolicy policy in COccupationText.Choices(State))
		{
			if (CPossiblePolicyEntry.Create(Context, State, Player, occupied, policy) is { } row)
			{
				row.SelectPressed += chosen =>
				{
					Simulation.Post(new CChangeOccupationPolicyCommand(Player.Tag, occupied.Tag, chosen.Name));
					_policySelect.HideGoing();
				};
				_policyChoices.Add(row.Window);
			}
		}
		_policySelect.ShowAgain();
	}

	/// <summary>
	/// "Change Law", both shields the country's, a little below and right of where the file puts it; Agree posts the
	/// change, paid and told, asking nothing again.
	/// </summary>
	private void Confirm(CLaw law)
	{
		CloseConfirm();
		if (CGuiWindow.Create(Context, ConfirmWindowName) is not { } window || GetParent() is not { } layer)
		{
			return;
		}
		var holder = new Control { Name = "law_confirm", MouseFilter = MouseFilterEnum.Ignore };
		holder.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		layer.AddChild(holder);
		CConfirmDialog.Tell(window, new CDialogSubject("LAW"));
		CGuiWindow.PutUp(holder, window);
		_confirm = holder;
		_confirmWindow = window;
		_confirmLaw = law;
		window.OffsetLeft += 150f;
		window.OffsetRight += 150f;
		window.OffsetTop += 150f;
		window.OffsetBottom += 150f;
		window.TryFindIcon("LeftShield")?.SetCountry(Player);
		window.TryFindIcon("RightShield")?.SetCountry(Player);
		Set(window.FindTextBox("Title"), Localise("CONFIRM_CHANGE_LAW_TITLE"));
		Set(window.FindTextBox("Description"), Interface.Text.CTextTemplate.Fill(Localise("CONFIRM_CHANGE_LAW_DESC"),
			("LAW", CPoliticsScreenText.LawName(Localise, law, Player))));
		if (window.FindButton("AgreeButton") is { } agree)
		{
			agree.Pressed += () =>
			{
				Simulation.Post(new CChangeLawCommand(Player.Tag, law.Name, law.Group, payCost: true, postMessage: true));
				if (_lawSelect is not null)
				{
					_lawSelect.HideGoing();
				}
				CloseConfirm();
			};
		}
		if (window.FindButton("DeclineButton") is { } decline)
		{
			decline.Pressed += CloseConfirm;
		}
	}

	private void CloseConfirm()
	{
		if (_confirm is not null && IsInstanceValid(_confirm))
		{
			CGuiWindow.FreeGoing(_confirm, _confirmWindow);
		}
		_confirm = null;
		_confirmLaw = null;
	}
}
