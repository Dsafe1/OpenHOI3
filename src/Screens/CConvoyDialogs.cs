using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Screens;

/// <summary>
/// The production screen's three convoy windows: <c>convoy_settings</c>, the <c>convoy_creation_window</c> it leads to, where a route is two choices from a list of ports, and <c>convoy_details</c> for one convoy. None
/// pauses the game. See <c>docs/mechanics/convoywindows.md</c>, sections 3 to 5.
/// </summary>
public sealed class CConvoyDialogs
{
	private static readonly (string Box, Func<CCountryTag, CCommand> Command)[] Automatic =
	{
		("auto_supply", tag => new CToggleAutoSupplyConvoysCommand(tag)),
		("auto_resource", tag => new CToggleAutoResourceConvoysCommand(tag)),
		("auto_maintain", tag => new CToggleAutoMaintainConvoysCommand(tag)),
	};

	private readonly CGuiContext _context;
	private readonly CSimulation _simulation;
	private readonly CCountry _player;
	private readonly CGuiWindow? _settings;
	private readonly CGuiWindow? _creation;
	private readonly CGuiWindow? _details;
	private readonly CGuiListBox? _ports;
	private CConvoy? _convoy;
	private bool _carriesSupplies;
	private bool _pickingOrigin;
	private int _origin;

	public CConvoyDialogs(Godot.Node parent, CGuiContext context, CSimulation simulation, CCountry player)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
		_details = Add(parent, CConvoyWindowText.DetailsName);
		_settings = Add(parent, CConvoyWindowText.SettingsName);
		_creation = Add(parent, CConvoyWindowText.CreationName);
		_ports = _creation?.FindListBox("list");
		OwnConvoys = new COwnConvoyPart(context, simulation, _settings, _details);
		BindSettings();
		BindDetails();
		if (_creation?.TryFindButton("cancel") is { } cancel)
		{
			cancel.Pressed += () => _creation.HideGoing();
		}
		_creation?.PutAwayBy(_creation.HideGoing);
		MakePortSearch();
	}

	/// <summary>The window a mod may declare for a search over the ports, and the box in it that is typed into.</summary>
	private const string PortSearchName = "openhoi_port_search";
	private const string PortSearchText = "search_text";
	private CGuiTextBox? _portSearch;

	/// <summary>
	/// Ours, where a mod declares it: a search put into the ports' window, which lists only the ports whose name holds what is
	/// typed, without case (convoywindows.md, section 9).
	/// </summary>
	private void MakePortSearch()
	{
		if (_creation is null || CGuiWindow.CreateDeclared(_context, PortSearchName) is not { } search)
		{
			return;
		}
		_creation.AddChild(search);
		_portSearch = search.FindTextBox(PortSearchText);
		if (_portSearch is not null)
		{
			_portSearch.Searches = true;
			_portSearch.Typed += ShowPorts;
		}
	}

	private CGuiWindow? Add(Godot.Node parent, string name)
	{
		CGuiWindow? window = CGuiWindow.Create(_context, name);
		if (window is not null)
		{
			parent.AddChild(window);
			window.ShowQuietly(false);
		}
		return window;
	}

	private string L(string key) => _context.Localisation.Localise(key);

	/// <summary>The mod's parts of these windows for the country's own convoys (<c>ownconvoys.md</c>, section 7).</summary>
	public COwnConvoyPart OwnConvoys { get; }

	public bool SettingsOpen => _settings is { IsUp: true };

	public bool DetailsOpen => _details is { IsUp: true };

	/// <summary>Whether any of the three is up over the screen.</summary>
	public bool AnyOpen => SettingsOpen || DetailsOpen || _creation is { IsUp: true };

	/// <summary>Whether an element is on one of the three.</summary>
	public bool Holds(Control element) => new[] { _settings, _creation, _details }.Any(window => window is not null && (window == element || window.IsAncestorOf(element)));

	public void HideAll()
	{
		foreach (CGuiWindow? window in new[] { _settings, _creation, _details })
		{
			if (window is not null)
			{
				window.HideGoing();
			}
		}
	}

	private void BindSettings()
	{
		if (_settings is null)
		{
			return;
		}
		foreach ((string box, Func<CCountryTag, CCommand> command) in Automatic)
		{
			if (_settings.TryFindButton(box) is { } button)
			{
				button.Pressed += () => _simulation.Post(command(_player.Tag));
			}
		}
		if (_settings.TryFindButton("close") is { } close)
		{
			close.Pressed += () =>
			{
				_settings.HideGoing();
				if (_creation is not null)
				{
					_creation.HideGoing();
				}
			};
		}
		_settings.PutAwayBy(_settings.HideGoing);
		if (_settings.TryFindButton("create_supply") is { } supply)
		{
			supply.Pressed += () => OpenCreation(true);
		}
		if (_settings.TryFindButton("create_resource") is { } resource)
		{
			resource.Pressed += () => OpenCreation(false);
		}
	}

	/// <summary>The boxes take the country's three flags here and nowhere else, so a box keeps its own tick until the window is next opened.</summary>
	public void ShowSettings()
	{
		if (_settings is null)
		{
			return;
		}
		_settings.ShowAgain();
		_settings.MoveToFront();
		Tick("auto_resource", _player.AutoResourceConvoys);
		Tick("auto_supply", _player.AutoSupplyConvoys);
		Tick("auto_maintain", _player.AutoMaintainConvoys);
	}

	private void Tick(string box, bool on)
	{
		if (_settings?.TryFindButton(box) is { } button)
		{
			button.Checked = on;
		}
	}

	private void OpenCreation(bool supplies)
	{
		if (_creation is null)
		{
			return;
		}
		_carriesSupplies = supplies;
		_pickingOrigin = true;
		_origin = 0;
		_creation.ShowAgain();
		_creation.MoveToFront();
		if (_portSearch is not null)
		{
			_portSearch.Text = "";
		}
		ShowPorts();
	}

	private void ShowPorts()
	{
		if (_creation is null || _ports is null)
		{
			return;
		}
		if (_creation.FindTextBox("title") is { } title)
		{
			title.Text = L(_pickingOrigin ? "CDW_ORIGIN" : "CDW_DESTINATION");
		}
		_creation.Publish("picking", _pickingOrigin ? "origin" : "destination");
		_ports.Clear();
		foreach (CProvince port in CConvoyWindowText.Candidates(_simulation.State, _player, _carriesSupplies, _pickingOrigin, _origin))
		{
			if (_portSearch?.Text.Trim() is { Length: > 0 } wanted && !port.Name.Contains(wanted, StringComparison.CurrentCultureIgnoreCase))
			{
				continue;
			}
			if (CGuiWindow.CreateEntry(_context, CConvoyWindowText.PortRowName) is not { } row)
			{
				continue;
			}
			if (row.FindTextBox("name") is { } name)
			{
				name.Text = port.Name;
			}
			int id = port.Id;
			if (row.TryFindButton("select") is { } select)
			{
				select.Pressed += () => PortChosen(id);
			}
			_ports.Add(row);
		}
	}

	/// <summary>The first choice is the origin and the list is made again; the second posts the convoy.</summary>
	private void PortChosen(int province)
	{
		if (_pickingOrigin)
		{
			_pickingOrigin = false;
			_origin = province;
			if (_portSearch is not null)
			{
				_portSearch.Text = "";
			}
			ShowPorts();
			return;
		}
		_simulation.Post(new CCreateConvoyCommand(_origin, province, _carriesSupplies));
		if (_creation is not null)
		{
			_creation.HideGoing();
		}
	}

	private void BindDetails()
	{
		if (_details is null)
		{
			return;
		}
		if (_details.TryFindButton("close") is { } close)
		{
			close.Pressed += () => _details.HideGoing();
		}
		_details.PutAwayBy(_details.HideGoing);
		if (_details.TryFindButton("cancel") is { } cancel)
		{
			cancel.Pressed += () =>
			{
				if (_convoy is not null)
				{
					_simulation.Post(new CCancelConvoyCommand(_convoy.Id));
				}
				_details.HideGoing();
			};
		}
		Step("transports_plus", convoy => CConvoyWindowText.TransportsPlus(Bundle(), CConvoyRules.DesiredTransports(_simulation.State, convoy), convoy.Transports, _player.Transports), transports: true);
		Step("transports_minus", convoy => CConvoyWindowText.Minus(Bundle(), convoy.Transports), transports: true);
		Step("escorts_plus", convoy => CConvoyWindowText.EscortsPlus(Bundle(), _player.Escorts), transports: false);
		Step("escorts_minus", convoy => CConvoyWindowText.Minus(Bundle(), convoy.Escorts), transports: false);
		foreach ((_, string box, _) in CConvoyWindowText.Goods)
		{
			if (_details.TryFindButton(box) is { } button)
			{
				button.Pressed += SendGoods;
			}
		}
	}

	private static int Bundle() => Input.IsKeyPressed(Key.Ctrl) ? CConvoyWindowText.Bundle : 1;

	private void Step(string name, Func<CConvoy, int> amount, bool transports)
	{
		if (_details?.TryFindButton(name) is not { } button)
		{
			return;
		}
		button.Tooltip = () => new CTooltip { Text = CTextTemplate.Fill(L("BUILD_ADD_REM_BUNDLE"), ("NUM", CConvoyWindowText.Bundle.ToString())) };
		button.Pressed += () =>
		{
			if (_convoy is null)
			{
				return;
			}
			if (OwnConvoys.TakesStep(_convoy, transports, name.EndsWith("plus", StringComparison.Ordinal) ? Bundle() : -Bundle()))
			{
				return;
			}
			int by = amount(_convoy);
			if (by == 0)
			{
				return;
			}
			_simulation.Post(transports ? new CChangeTransportsInConvoyCommand(_convoy.Id, by) : new CChangeEscortsInConvoyCommand(_convoy.Id, by));
		};
	}

	/// <summary>A change of any box sends all six goods, the seventh, money, off.</summary>
	private void SendGoods()
	{
		if (_convoy is null || _details is null)
		{
			return;
		}
		var carries = new bool[_convoy.Carries.Length];
		foreach ((Sim.Economy.EGoods goods, string box, _) in CConvoyWindowText.Goods)
		{
			carries[(int)goods] = _details.TryFindButton(box)?.Checked ?? false;
		}
		_simulation.Post(new CChangeResourcesInConvoyCommand(_convoy.Id, carries));
	}

	public void ShowDetails(CConvoy convoy)
	{
		if (_details is null)
		{
			return;
		}
		_convoy = convoy;
		_details.ShowAgain();
		_details.MoveToFront();
		foreach ((Sim.Economy.EGoods goods, string box, _) in CConvoyWindowText.Goods)
		{
			if (_details.TryFindButton(box) is { } button)
			{
				button.Checked = convoy.Carries[(int)goods];
			}
		}
	}

	/// <summary>Every frame the screen is up.</summary>
	public void Update()
	{
		if (SettingsOpen)
		{
			(bool resource, bool supply) = CConvoyWindowText.MayCreate(_simulation.State, _player);
			if (_settings!.TryFindButton("create_resource") is { } create)
			{
				create.Disabled = !resource;
			}
			if (_settings.TryFindButton("create_supply") is { } createSupply)
			{
				createSupply.Disabled = !supply;
			}
			OwnConvoys.UpdateSettings();
		}
		if (DetailsOpen)
		{
			UpdateDetails();
		}
	}

	private void Set(string box, string text)
	{
		if (_details?.FindTextBox(box) is { } found)
		{
			found.Text = text;
		}
	}

	private void Enable(string name, bool enabled)
	{
		if (_details?.TryFindButton(name) is { } button)
		{
			button.Disabled = !enabled;
		}
	}

	private void UpdateDetails()
	{
		var state = _simulation.State;
		// By its number: one moved to another harbour is another object under the same.
		_convoy = _convoy is { } shown ? state.Country(shown.Owner)?.Convoys.Find(convoy => convoy.Id == shown.Id) : null;
		if (_convoy is null)
		{
			_details!.Visible = false;
			return;
		}
		CConvoy convoy = _convoy;
		Set("convoys_running", CConvoyWindowText.Running(L, state, _player));
		Set("convoys_available", CConvoyWindowText.Available(L, _player));
		Set("transports_value", CConvoyWindowText.TransportsValue(state, convoy));
		Set("escorts_value", convoy.Escorts.ToString());
		Set("from_name", state.Province(convoy.Start).Name);
		Set("to_name", state.Province(convoy.End).Name);
		Enable("transports_minus", convoy.Transports >= 1);
		Enable("escorts_minus", convoy.Escorts >= 1);
		Enable("escorts_plus", _player.Escorts >= 1);
		Enable("transports_plus", _player.Transports >= 1 && convoy.Transports < CConvoyRules.DesiredTransports(state, convoy));
		bool mayChange = CConvoyWindowText.MayChange(convoy);
		Enable("cancel", mayChange);
		foreach ((Sim.Economy.EGoods goods, string box, string value) in CConvoyWindowText.Goods)
		{
			Enable(box, mayChange);
			Set(value, CConvoyWindowText.Shipped(convoy.Daily[goods], 0, _details!.IsDeclared));
		}
		OwnConvoys.Update(convoy);
	}
}
