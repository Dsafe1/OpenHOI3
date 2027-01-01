using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// One of the four windows a unit is ordered from, and the part all four share: the
/// order panel - how many lines and how many units a line, what that costs in IC, men
/// and days, a light for whether the production share can pay, and the two buttons that
/// order or close. Each window finds the panel's elements in its own file by the same
/// names. See <c>docs/mechanics/builders.md</c>, section 6.
/// </summary>
public abstract partial class CBuilderWindow : Control
{
	private static readonly (string Element, EBuilderLight Light)[] Lights =
	{
		("selected_brigade_green", EBuilderLight.Green), ("selected_brigade_orange", EBuilderLight.Orange),
		("selected_brigade_red", EBuilderLight.Red),
	};

	private readonly CGuiIcon?[] _lights = new CGuiIcon?[Lights.Length];
	private CGuiButton? _accept;
	private CGuiButton? _serialPlus;
	private CGuiButton? _serialMinus;
	private CGuiButton? _parallelPlus;
	private CGuiButton? _parallelMinus;
	private CGuiTextBox? _serialValue;
	private CGuiTextBox? _parallelValue;
	private CGuiTextBox? _icCost;
	private CGuiTextBox? _manpowerCost;
	private CGuiTextBox? _buildTime;

	private CGuiButton? _repeating;
	private double _sinceRepeat;
	private bool _firstRepeat;

	protected CGuiContext Context { get; private set; } = null!;
	protected CSimulation Simulation { get; private set; } = null!;

	/// <summary>The window, or null while it is not made (<see cref="Make"/>) or when no file declares it.</summary>
	protected CGuiWindow? Window { get; private set; }

	/// <summary>The country ordering.</summary>
	public CCountry Player { get; set; } = null!;

	/// <summary>How many units each line builds, one after another.</summary>
	protected int Serial { get; private set; } = CBuilderText.FewestOrdered;

	/// <summary>How many lines the order makes.</summary>
	protected int Parallel { get; private set; } = CBuilderText.FewestOrdered;

	/// <summary>
	/// The picture of the model of a type the country would build today, the first of its files that exists. Where none
	/// does the icon keeps what it had, as it does in the original.
	/// </summary>
	protected void ShowPhoto(CGuiIcon? icon, CSubUnitType type)
	{
		if (icon is null)
		{
			return;
		}
		foreach (string path in CBrigadeCardText.Pictures(Player.Tag, type.Key, CHistoricalModels.PickCurrent(Simulation.State, Player, type)))
		{
			if (Context.Textures.Exists(path) && Context.Textures.LoadFromGamePath(path) is { } picture)
			{
				icon.ShowPicture(picture);
				return;
			}
		}
	}

	protected abstract string WindowName { get; }

	/// <summary>Raised when the window comes down, whether an order was given or not.</summary>
	public event Action? Closed;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountry player)
	{
		Context = context;
		Simulation = simulation;
		Player = player;
	}

	public override void _Ready()
	{
		Name = WindowName;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Visible = false;
	}

	/// <summary>Whether the window is made: on its first opening.</summary>
	private bool _made;

	/// <summary>
	/// The window made and its elements found, once, as it is first opened - not with the production screen, whose first opening the
	/// four of them held up by some 20 ms for a player who had asked for none (docs/performance.md, section 61). *Ours*, as the
	/// screens' own windows are (<see cref="CCountryView"/>).
	/// </summary>
	private void Make()
	{
		if (_made)
		{
			return;
		}
		_made = true;
		Window = CGuiWindow.Create(Context, WindowName);
		if (Window is null)
		{
			return;
		}
		AddChild(Window);

		for (int index = 0; index < Lights.Length; index++)
		{
			_lights[index] = Window.FindIcon(Lights[index].Element);
		}
		_accept = Window.FindButton("accept");
		_serialPlus = Window.FindButton("serial_plus");
		_serialMinus = Window.FindButton("serial_minus");
		// The files spell the two parallel buttons differently, and so did the original.
		_parallelPlus = Window.FindButton("parallell_plus");
		_parallelMinus = Window.FindButton("parallel_minus");
		_serialValue = Window.FindTextBox("serial_value");
		_parallelValue = Window.FindTextBox("paralell_value");
		_icCost = Window.FindTextBox("ic_cost_value");
		_manpowerCost = Window.FindTextBox("mp_cost_value");
		_buildTime = Window.FindTextBox("build_time_value");

		if (_accept is not null)
		{
			_accept.SetText(Context.Localisation.Localise("START_PRODUCTION"));
			_accept.Pressed += () =>
			{
				Order();
				Close();
			};
		}
		if (Window.FindButton("cancel") is { } cancel)
		{
			cancel.Pressed += Close;
		}
		Window.PutAwayBy(Close);
		if (Window.FindTextBox("ic_cost_label") is { } label)
		{
			label.Text = Context.Localisation.Localise("PW_IC_COST");
		}
		Build(Window);
		foreach (CGuiWindow part in Windows())
		{
			part.ShowQuietly(false);
		}
	}

	/// <summary>Whether it is up, and not on its way out.</summary>
	public bool IsOpen { get; private set; }

	/// <summary>The windows it is made of, which come and go together, each by its own motion where a mod declares one.</summary>
	protected virtual IEnumerable<CGuiWindow> Windows()
	{
		if (Window is not null)
		{
			yield return Window;
		}
	}

	public void Open()
	{
		Make();
		if (Window is null || IsOpen)
		{
			return;
		}
		IsOpen = true;
		Visible = true;
		foreach (CGuiWindow part in Windows())
		{
			part.ShowAgain();
		}
		_shown = (-1, 0, 0, 0);
		Opened();
		Refresh();
	}

	/// <summary>
	/// Ours: the window's lists filled while it is not up, behind the loading screen - so that its first opening keeps their
	/// lines (CBuilderListEntry.Fill) and makes none, where a mod declares them.
	/// </summary>
	public void FillUnseen()
	{
		Make();
		if (Window is null || IsOpen)
		{
			return;
		}
		Opened();
		Refresh();
	}

	public void Close()
	{
		if (!IsOpen)
		{
			return;
		}
		IsOpen = false;
		foreach (CGuiWindow part in Windows())
		{
			part.HideGoing();
		}
		_repeating = null;
		Closed?.Invoke();
	}

	/// <summary>
	/// Does what pressing <c>accept</c> would, if the button could be pressed now, and
	/// answers whether it could.
	/// </summary>
	public bool Accept()
	{
		if (!IsOpen || Window is null)
		{
			return false;
		}
		Refresh();
		if (_accept is null || _accept.Disabled)
		{
			return false;
		}
		Order();
		Close();
		return true;
	}

	/// <summary>Every frame while it is up.</summary>
	public override void _Process(double delta)
	{
		if (!IsOpen || Window is null)
		{
			return;
		}
		Repeat(delta);
		// What it shows is the game's and the player's choices': worked out again where a command has run since - an hour is one -
		// or he has chosen otherwise, and not every frame (docs/performance.md, section 14).
		(long, int, int, int) now = (Simulation.Executed, Serial, Parallel, Chosen());
		if (now != _shown)
		{
			_shown = now;
			Refresh();
		}
		EachFrame(delta);
	}

	/// <summary>What of a window is looked at every frame it is up, once all else is shown: what is typed in it.</summary>
	protected virtual void EachFrame(double delta)
	{
	}

	private (long Executed, int Serial, int Parallel, int Chosen) _shown = (-1, 0, 0, 0);

	/// <summary>What the player has chosen in the window, as a number that is another once he chooses otherwise.</summary>
	protected abstract int Chosen();

	private void Refresh()
	{
		Update();

		CConstruction? quote = Quote();
		Quoted(quote);
		CFixedPoint daily = quote?.Cost ?? CFixedPoint.Zero;
		CFixedPoint men = quote?.Manpower ?? CFixedPoint.Zero;
		CFixedPoint duration = quote?.Duration ?? CFixedPoint.Zero;

		Set(_icCost, CBuilderText.IcCost(daily, Parallel));
		Set(_manpowerCost, CBuilderText.ManpowerCost(men, Serial, Parallel));
		Set(_buildTime, CBuilderText.BuildTime(Context.Localisation.Localise, duration, Serial));
		Set(_serialValue, Serial.ToString(System.Globalization.CultureInfo.InvariantCulture));
		Set(_parallelValue, Parallel.ToString(System.Globalization.CultureInfo.InvariantCulture));

		EBuilderLight light = CBuilderText.Light(Player, CBuilderText.Total(daily, Parallel));
		for (int index = 0; index < Lights.Length; index++)
		{
			if (_lights[index] is { } icon)
			{
				icon.Visible = Lights[index].Light == light;
			}
		}

		Disable(_serialMinus, !CBuilderText.MayStepDown(Serial));
		Disable(_serialPlus, !CBuilderText.MayStepUp(Serial));
		Disable(_parallelMinus, !CBuilderText.MayStepDown(Parallel));
		Disable(_parallelPlus, !CBuilderText.MayStepUp(Parallel));
		Disable(_accept, quote is null
			|| Player.Manpower.Raw < CBuilderText.Total(men, Serial * Parallel).Raw
			|| !MayOrder());
	}

	/// <summary>
	/// A held button acts at once, again after a wait, and then quickly. With Ctrl down
	/// it steps by ten, which is what the buttons' own tooltip says.
	/// </summary>
	private void Repeat(double delta)
	{
		CGuiButton? down = null;
		foreach (CGuiButton? button in new[] { _serialPlus, _serialMinus, _parallelPlus, _parallelMinus })
		{
			if (button is { IsDown: true })
			{
				down = button;
			}
		}
		if (down is null)
		{
			_repeating = null;
			return;
		}
		if (!ReferenceEquals(down, _repeating))
		{
			_repeating = down;
			_firstRepeat = true;
			_sinceRepeat = 0;
			Step(down);
			return;
		}
		_sinceRepeat += delta;
		if (_sinceRepeat > (_firstRepeat ? CBuilderText.FirstRepeatSeconds : CBuilderText.RepeatSeconds))
		{
			_sinceRepeat = 0;
			_firstRepeat = false;
			Step(down);
		}
	}

	private void Step(CGuiButton button)
	{
		bool longStep = Input.IsKeyPressed(Key.Ctrl);
		if (ReferenceEquals(button, _serialPlus) && CBuilderText.MayStepUp(Serial))
		{
			Serial = CBuilderText.Stepped(Serial, 1, longStep);
		}
		else if (ReferenceEquals(button, _serialMinus))
		{
			Serial = CBuilderText.Stepped(Serial, -1, longStep);
		}
		else if (ReferenceEquals(button, _parallelPlus) && CBuilderText.MayStepUp(Parallel))
		{
			Parallel = CBuilderText.Stepped(Parallel, 1, longStep);
		}
		else if (ReferenceEquals(button, _parallelMinus))
		{
			Parallel = CBuilderText.Stepped(Parallel, -1, longStep);
		}
	}

	/// <summary>Finds the window's own elements, once.</summary>
	protected abstract void Build(CGuiWindow window);

	/// <summary>The window has just gone up.</summary>
	protected virtual void Opened()
	{
	}

	/// <summary>Fills the window's own elements, each time what it shows may have changed.</summary>
	protected virtual void Update()
	{
	}

	/// <summary>What one unit of what is chosen would cost, or null when nothing is chosen.</summary>
	protected abstract CConstruction? Quote();

	/// <summary>What one of what is chosen costs has just been asked, or null for nothing chosen.</summary>
	protected virtual void Quoted(CConstruction? quote)
	{
	}

	/// <summary>Whether what is chosen may be ordered, so many lines of so many.</summary>
	protected abstract bool MayOrder();

	/// <summary>Posts the order.</summary>
	protected abstract void Order();

	protected static void Set(CGuiTextBox? box, string text)
	{
		if (box is not null)
		{
			box.Text = text;
		}
	}

	protected static void Disable(CGuiButton? button, bool disabled)
	{
		if (button is not null && button.Disabled != disabled)
		{
			button.Disabled = disabled;
		}
	}
}
