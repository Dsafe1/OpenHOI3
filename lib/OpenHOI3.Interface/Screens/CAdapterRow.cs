using System;
using System.Globalization;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The Video tab's row for the display the game is on - the settings' <c>graphics</c> <c>adapter</c>, which the original
/// reads as it makes its device and no window of its sets (<c>docs/mechanics/settings.md</c>, section 1;
/// <see cref="CAdapterScreen"/>). Ours, asked for by the user on 2026-11-30. A mod's interface files declare it in the
/// window <see cref="CUiScaleRow.WindowName"/>, as a row of the original's kind: a label, a value the screen writes and
/// two arrows that step it round the displays. It is shown in any game, a faithful one too. Element names are the
/// contract here as everywhere. <c>docs/mechanics/gameoptions.md</c>, section 3.
/// </summary>
public static class CAdapterRow
{
	public const string LabelName = "openhoi_adapter_label";

	public const string ValueName = "openhoi_adapter_value";

	public const string DecreaseName = "decrease_openhoi_adapter_button";

	public const string IncreaseName = "increase_openhoi_adapter_button";

	/// <summary>The value's text for the first adapter, the primary display; and for any other.</summary>
	public const string PrimaryKey = "OPENHOI_OPT_ADAPTER_PRIMARY";

	public const string OtherKey = "OPENHOI_OPT_ADAPTER_OTHER";

	/// <summary>
	/// The adapter a row shows for the settings' one: itself where the displays reach it, else the first - as the
	/// original puts an adapter it has not got to the first (<see cref="CAdapterScreen.Invalid"/>).
	/// </summary>
	public static int Held(int adapter, int adapters)
	{
		return adapter >= 0 && adapter < adapters ? adapter : 0;
	}

	/// <summary>The next adapter up or down, wrapping at both ends, as the original's rows of arrows do.</summary>
	public static int Step(int adapter, int by, int adapters)
	{
		if (adapters <= 1)
		{
			return 0;
		}
		return ((Held(adapter, adapters) + by) % adapters + adapters) % adapters;
	}

	/// <summary>
	/// The value: <see cref="PrimaryKey"/> for the first adapter and <see cref="OtherKey"/> for the rest, each with
	/// <c>$NUMBER$</c> - the adapter counted from one - and the display's size in <c>$WIDTH$</c> and <c>$HEIGHT$</c>. The
	/// engine words nothing; a key no table has shows as itself.
	/// </summary>
	public static string Value(Func<string, string> localise, int adapter, int width, int height)
	{
		return localise(adapter == 0 ? PrimaryKey : OtherKey)
			.Replace("$NUMBER$", (adapter + 1).ToString(CultureInfo.InvariantCulture))
			.Replace("$WIDTH$", width.ToString(CultureInfo.InvariantCulture))
			.Replace("$HEIGHT$", height.ToString(CultureInfo.InvariantCulture));
	}
}
