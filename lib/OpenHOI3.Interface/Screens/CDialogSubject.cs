using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What a yes-or-no dialog is about, told to whoever declares it (<c>docs/mechanics/uilanguage.md</c>, section 13.4): the
/// original's question says "this unit" and its keys Ok and Cancel, and the words are the mod's to give.
/// </summary>
/// <param name="Asks">What is asked, in capitals, a part of the mod's own keys: <c>DISBAND</c>.</param>
/// <param name="Name">What it is asked of, as the game names it: a unit, a plan, a line of the queue.</param>
/// <param name="About">A second line about that.</param>
/// <param name="Sign">Its counter's sprite, where it has one.</param>
/// <param name="Size">The frame of the sprite of its size, nought where it has none.</param>
public sealed record CDialogSubject(string Asks, string Name = "", string About = "", string Sign = "", int Size = 0)
{
	/// <summary>The facts its window is told, each by its name; <c>none</c> where there is nothing to tell.</summary>
	public IEnumerable<(string Fact, string Value)> Facts()
	{
		yield return ("asks", Asks);
		yield return ("subject", Or(Name));
		yield return ("subject_about", Or(About));
		yield return ("subject_sign", Or(Sign));
		yield return ("subject_size", Size.ToString(CultureInfo.InvariantCulture));
	}

	/// <summary>A unit: its name, the province it stands in, its counter as the panel's own rows have it.</summary>
	/// <param name="known">Whether the mod has a sprite of that name.</param>
	public static CDialogSubject Of(string asks, CGameState state, CUnit unit, Func<string, bool> known)
	{
		string sign = unit.SubUnits.Count > 0 ? CUnitPanelText.BrigadeSprite(unit.SubUnits[0]) : "";
		return new CDialogSubject(asks, unit.Name, state.Province(unit.Location).Name, known(sign) ? sign : "", COobBrowserText.SizeFrame(unit));
	}

	/// <summary>Several units, by their names one after another.</summary>
	public static CDialogSubject Of(string asks, IEnumerable<CUnit> units) => new(asks, About: string.Join(", ", units.Select(unit => unit.Name)));

	/// <summary>A line of the build queue, named as the queue names it.</summary>
	public static CDialogSubject Of(string asks, Func<string, string> localise, CGameState state, CConstruction line, Func<string, bool> known)
	{
		string name = line.IsBuilding ? CBuildQueueText.BuildingName(localise, state, line)
			: line.IsConvoy ? CBuildQueueText.ConvoyName(localise, line) : CBuildQueueText.Name(line);
		string sign = line.IsBuilding || line.IsConvoy ? "" : CBuildQueueText.CounterSprite(line);
		return new CDialogSubject(asks, name, "", known(sign) ? sign : "");
	}

	private static string Or(string value) => value.Length == 0 ? "none" : value;
}
