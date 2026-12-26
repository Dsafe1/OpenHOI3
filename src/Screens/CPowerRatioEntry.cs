using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>A headquarters' two bars, its power beside the enemy's: <c>sup_power_ratios</c>. See <c>docs/mechanics/unitpanel.md</c>, section 9.</summary>
public sealed class CPowerRatioEntry : CUnitPanelEntry
{
	private readonly CUnit _unit;
	private readonly CGuiIcon? _ours;
	private readonly CGuiIcon? _theirs;

	private CPowerRatioEntry(CGuiWindow window, CUnit unit) : base(window)
	{
		_unit = unit;
		_ours = window.FindIcon("our_power_value");
		_theirs = window.FindIcon("enemy_power_value");
		Update();
	}

	public static CPowerRatioEntry? Create(CGuiContext context, CUnit unit)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, "sup_power_ratios");
		return window is null ? null : new CPowerRatioEntry(window, unit);
	}

	public override void Update()
	{
		(int ours, int theirs) = CPlanRowsText.PowerBars(_unit.Plan.OurPower, _unit.Plan.TheirPower);
		_ours?.SetProgress(ours);
		_theirs?.SetProgress(theirs);
		// The two figures the bars compare, for a mod's declaration: an enemy of nought is none that is known of.
		Tell("our_power", _unit.Plan.OurPower, ref _toldOurs);
		Tell("their_power", _unit.Plan.TheirPower, ref _toldTheirs);
	}

	private long _toldOurs = long.MinValue;
	private long _toldTheirs = long.MinValue;

	private void Tell(string fact, long power, ref long told)
	{
		long whole = power <= 0 ? 0 : System.Math.Max(1, power / Sim.CFixedPoint.Scale);
		if (told != whole)
		{
			told = whole;
			Window.Publish(fact, whole.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture));
		}
	}
}
