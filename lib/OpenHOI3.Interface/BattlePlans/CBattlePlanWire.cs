using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using OpenHOI3.Content.BattlePlans;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim.Plans;

namespace OpenHOI3.Interface.BattlePlans;

/// <summary>
/// Battle plans between machines, as the original sends them (<c>docs/mechanics/battleplans.md</c>, section 9;
/// <c>reversing/findings/FINDINGS-battleplans.md</c>, section 9) [exe]: every two seconds each changed plan of the
/// player's own country goes to every other machine with its place in that country's list - shared or not, so every
/// machine holds every plan and a save written anywhere has them all - and a plan deleted is deleted there too. Who
/// sees a plan is the plan book's: an ally, where it is shared. The lines are the network's alone, no part of the game.
/// </summary>
public static class CBattlePlanWire
{
	/// <summary>How often the changed plans are sent, in seconds [exe].</summary>
	public const double SendSeconds = 2.0;

	private const string SendKind = "s";
	private const string DeleteKind = "d";

	/// <summary>
	/// The lines for each changed plan of the country's own, in its list's order, each marked unchanged as it goes: a plan
	/// as a saved game writes it, without its visibility, which a machine that receives it sets to shown.
	/// </summary>
	public static List<string> DueSends(CBattlePlanBook book, string country)
	{
		var lines = new List<string>();
		List<CBattlePlan> plans = book.Of(country);
		for (int index = 0; index < plans.Count; index++)
		{
			CBattlePlan plan = plans[index];
			if (!plan.IsDirty)
			{
				continue;
			}
			plan.IsDirty = false;
			string text = Convert.ToBase64String(Encoding.UTF8.GetBytes(CBattlePlanFile.Write(plan)));
			lines.Add(string.Join(' ', SendKind, country, index.ToString(CultureInfo.InvariantCulture), text));
		}
		return lines;
	}

	/// <summary>The line that deletes a country's plan at its place in that country's list.</summary>
	public static string Delete(string country, int index)
	{
		return string.Join(' ', DeleteKind, country, index.ToString(CultureInfo.InvariantCulture));
	}

	/// <summary>
	/// A line from another machine applied to this one's plans: a plan sent replaces the drawing, title and sharing of
	/// the one at its place - its showing left as this machine had it - or, past the end of that country's list, is
	/// added at the end, shown; a deletion takes the plan at its place out, where there is one. Answers whether anything
	/// changed. A line that cannot be read changes nothing.
	/// </summary>
	public static bool Apply(CBattlePlanBook book, string line)
	{
		string[] parts = line.Split(' ', 4, StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length < 3 || !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int index)
			|| index < 0)
		{
			return false;
		}
		List<CBattlePlan> plans = book.Of(parts[1]);
		if (parts[0] == DeleteKind)
		{
			if (index >= plans.Count)
			{
				return false;
			}
			plans.RemoveAt(index);
			return true;
		}
		if (parts[0] != SendKind || parts.Length < 4)
		{
			return false;
		}
		CBattlePlan sent;
		try
		{
			sent = CBattlePlanFile.Read(ClausewitzParser.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(parts[3])), "battle plan"));
		}
		catch (FormatException)
		{
			return false;
		}
		sent.Country = parts[1];
		sent.IsDirty = false;
		if (index >= plans.Count)
		{
			// The original pads the list to the place with nothing and adds it there, trusting plans to come in order;
			// here it is added at the end.
			sent.IsVisible = true;
			plans.Add(sent);
			return true;
		}
		CBattlePlan kept = plans[index];
		kept.Title = sent.Title;
		kept.IsShared = sent.IsShared;
		kept.IsLive = true;
		Replace(kept.Arrows, sent.Arrows);
		Replace(kept.Borders, sent.Borders);
		Replace(kept.Icons, sent.Icons);
		Replace(kept.Texts, sent.Texts);
		return true;
	}

	private static void Replace<T>(List<T> kept, List<T> sent)
	{
		kept.Clear();
		kept.AddRange(sent);
	}
}
