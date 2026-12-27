using System.Collections.Generic;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Countries;

/// <summary>
/// The player's own order of the fleets, or of the air units, in the outliner, and the groups made of them: an
/// enhanced game's, empty until the player first arranges the list. It is about what is shown and changes nothing of
/// the units. A unit it does not name stands after all it does. A number is kept while its unit is the country's,
/// though the list may not show it - an air unit aboard a carrier - so that the unit comes back to its place.
///
/// Beside it is a second list, <see cref="Headquarters"/>, whose groups are not the player's but the headquarters straight
/// above the units, each group's number its headquarters' unit's; the player chooses which of the two is shown. See
/// <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public sealed class COutlinerLayout
{
	private readonly bool _isOfHeadquarters;

	public COutlinerLayout(EUnitKind kind)
	{
		Kind = kind;
		Headquarters = new COutlinerLayout(kind, isOfHeadquarters: true);
	}

	private COutlinerLayout(EUnitKind kind, bool isOfHeadquarters)
	{
		Kind = kind;
		_isOfHeadquarters = isOfHeadquarters;
		Headquarters = this;
	}

	/// <summary>Fleets or air units.</summary>
	public EUnitKind Kind { get; }

	public List<COutlinerItem> Items { get; } = new();

	/// <summary>Whether the section is shown, or its title alone.</summary>
	public bool IsOpen { get; set; } = true;

	/// <summary>The same units by the headquarters straight above them; itself on that list.</summary>
	public COutlinerLayout Headquarters { get; }

	/// <summary>Whether the section shows the units by headquarters, and not in the player's own groups.</summary>
	public bool ByHeadquarters { get; set; }

	/// <summary>The one of the two lists that is shown, which the player's changes are made to.</summary>
	public COutlinerLayout Shown => ByHeadquarters ? Headquarters : this;

	/// <summary>Whether the player has changed nothing of the list yet.</summary>
	public bool IsUntouched => IsOpen && !ByHeadquarters && Items.Count == 0 && Headquarters.Items.Count == 0;

	/// <summary>
	/// The headquarters a fleet or an air unit is listed under: the unit straight above it, and none where it has none or
	/// is under another fleet or air unit, which it is then listed with.
	/// </summary>
	public static CUnit? HeadquartersOf(CUnit unit)
	{
		return unit.Parent is { Kind: not (EUnitKind.Navy or EUnitKind.Air) } parent ? parent : null;
	}

	public COutlinerGroup? Group(int id)
	{
		int at = IndexOfGroup(id);
		return at < 0 ? null : Items[at].Group;
	}

	/// <summary>The group a unit is in, or none.</summary>
	public COutlinerGroup? GroupOf(int unit)
	{
		foreach (COutlinerItem item in Items)
		{
			if (item.Group is { } group && group.Units.Contains(unit))
			{
				return group;
			}
		}
		return null;
	}

	/// <summary>
	/// The country's units as they now are: the numbers of those gone left out, and those not named yet put last, in the
	/// country's own order. What the list shows is the same before and after; it is done before the player's change.
	/// </summary>
	public void BringUpToDate(CCountry country)
	{
		if (_isOfHeadquarters)
		{
			var units = new List<CUnit>();
			foreach (CUnit unit in country.AllUnits())
			{
				if (unit.Kind == Kind && !unit.IsRemoved)
				{
					units.Add(unit);
				}
			}
			List<COutlinerItem> now = UnderHeadquarters(units);
			Items.Clear();
			Items.AddRange(now);
			return;
		}
		var order = new List<int>();
		var there = new HashSet<int>();
		foreach (CUnit unit in country.AllUnits())
		{
			if (unit.Kind == Kind && !unit.IsRemoved && there.Add(unit.Id))
			{
				order.Add(unit.Id);
			}
		}
		// Taken out as they are met, so that one named twice keeps its first place alone.
		Items.RemoveAll(item => item.Group is null && !there.Remove(item.Unit));
		foreach (COutlinerItem item in Items)
		{
			item.Group?.Units.RemoveAll(unit => !there.Remove(unit));
		}
		foreach (int unit in order)
		{
			if (there.Contains(unit))
			{
				Items.Add(new COutlinerItem(unit));
			}
		}
	}

	/// <summary>
	/// The list of headquarters for these units as they are now commanded: each headquarters that has any where the player
	/// put it, with its units in his order, and those he has not placed last, in the order given. It changes nothing.
	/// </summary>
	public List<COutlinerItem> UnderHeadquarters(IReadOnlyList<CUnit> units)
	{
		var under = new Dictionary<int, List<int>>();
		var alone = new HashSet<int>();
		foreach (CUnit unit in units)
		{
			if (HeadquartersOf(unit) is not { } above)
			{
				alone.Add(unit.Id);
			}
			else if (under.TryGetValue(above.Id, out List<int>? with))
			{
				with.Add(unit.Id);
			}
			else
			{
				under.Add(above.Id, new List<int> { unit.Id });
			}
		}
		var made = new List<COutlinerItem>();
		foreach (COutlinerItem item in Headquarters.Items)
		{
			if (item.Group is not { } group)
			{
				if (alone.Remove(item.Unit))
				{
					made.Add(item);
				}
			}
			else if (under.Remove(group.Id, out List<int>? there))
			{
				var kept = new COutlinerGroup(group.Id, "") { IsOpen = group.IsOpen };
				kept.Units.AddRange(group.Units.FindAll(there.Remove));
				kept.Units.AddRange(there);
				made.Add(new COutlinerItem(0, kept));
			}
		}
		foreach (CUnit unit in units)
		{
			if (alone.Remove(unit.Id))
			{
				made.Add(new COutlinerItem(unit.Id));
			}
			else if (HeadquartersOf(unit) is { } above && under.Remove(above.Id, out List<int>? there))
			{
				var added = new COutlinerGroup(above.Id, "");
				added.Units.AddRange(there);
				made.Add(new COutlinerItem(0, added));
			}
		}
		return made;
	}

	/// <summary>A new group, open and empty, at the top of the list.</summary>
	public COutlinerGroup AddGroup(string name)
	{
		int id = 1;
		foreach (COutlinerItem item in Items)
		{
			if (item.Group is { } other && other.Id >= id)
			{
				id = other.Id + 1;
			}
		}
		var group = new COutlinerGroup(id, name);
		Items.Insert(0, new COutlinerItem(0, group));
		return group;
	}

	/// <summary>A group taken away, its units left in the main list where it stood.</summary>
	public void RemoveGroup(int id)
	{
		int at = IndexOfGroup(id);
		if (at < 0)
		{
			return;
		}
		List<int> units = Items[at].Group!.Units;
		Items.RemoveAt(at);
		Items.InsertRange(at, units.ConvertAll(unit => new COutlinerItem(unit)));
	}

	/// <summary>
	/// Units moved to one place, there in the order the list has them in, whichever groups they come from; nothing where
	/// it is in a group that is not there. A place before one of them is before the first after it that stays. Under
	/// headquarters only those that are where the place is move: who commands a unit is not the list's to change.
	/// </summary>
	public void MoveUnits(IReadOnlyCollection<int> units, COutlinerPlace place)
	{
		COutlinerGroup? into = place.Group > 0 ? Group(place.Group) : null;
		if (place.Group > 0 && into is null)
		{
			return;
		}
		var moved = new HashSet<int>(units);
		if (_isOfHeadquarters)
		{
			moved.RemoveWhere(unit => !ReferenceEquals(GroupOf(unit), into));
		}
		if (into is not null)
		{
			int before = into.Units.IndexOf(place.BeforeUnit);
			while (before >= 0 && before < into.Units.Count && moved.Contains(into.Units[before]))
			{
				before++;
			}
			int next = before >= 0 && before < into.Units.Count ? into.Units[before] : 0;
			List<int> taken = Take(moved);
			before = into.Units.IndexOf(next);
			into.Units.InsertRange(before < 0 ? into.Units.Count : before, taken);
			return;
		}
		int at = IndexOf(place);
		while (at < Items.Count && Items[at].Group is null && moved.Contains(Items[at].Unit))
		{
			at++;
		}
		// Those of the main list that stood before the place are gone from in front of it.
		int ahead = 0;
		for (int index = 0; index < at; index++)
		{
			ahead += Items[index].Group is null && moved.Contains(Items[index].Unit) ? 1 : 0;
		}
		Items.InsertRange(at - ahead, Take(moved).ConvertAll(unit => new COutlinerItem(unit)));
	}

	/// <summary>The units taken out of the list and its groups, in the order they stood.</summary>
	private List<int> Take(HashSet<int> units)
	{
		var taken = new List<int>();
		foreach (COutlinerItem item in Items)
		{
			if (item.Group is not { } group)
			{
				if (units.Contains(item.Unit))
				{
					taken.Add(item.Unit);
				}
				continue;
			}
			taken.AddRange(group.Units.FindAll(units.Contains));
			group.Units.RemoveAll(units.Contains);
		}
		Items.RemoveAll(item => item.Group is null && units.Contains(item.Unit));
		return taken;
	}

	/// <summary>A group's units sorted by name, or by their ships or wings first; one no longer there goes last.</summary>
	public void SortGroup(int id, CCountry country, bool bySize)
	{
		if (Group(id) is not { } group)
		{
			return;
		}
		var units = new Dictionary<int, CUnit>();
		foreach (CUnit unit in country.AllUnits())
		{
			units.TryAdd(unit.Id, unit);
		}
		group.Units.Sort((x, y) =>
		{
			units.TryGetValue(x, out CUnit? left);
			units.TryGetValue(y, out CUnit? right);
			int order = (left is null).CompareTo(right is null);
			if (order == 0 && left is not null && right is not null)
			{
				order = bySize ? right.SubUnits.Count.CompareTo(left.SubUnits.Count) : 0;
				order = order != 0 ? order : CUnitNameOrder.Instance.Compare(left.Name, right.Name);
			}
			return order != 0 ? order : x.CompareTo(y);
		});
	}

	/// <summary>A group moved with its units, in the main list: a group is never in another.</summary>
	public void MoveGroup(int id, COutlinerPlace place)
	{
		int at = IndexOfGroup(id);
		if (at < 0 || place.BeforeGroup == id)
		{
			return;
		}
		COutlinerItem moved = Items[at];
		Items.RemoveAt(at);
		Items.Insert(IndexOf(place), moved);
	}

	/// <summary>A unit made out of another joins its group, straight after it; one made out of a unit in none is a new unit.</summary>
	public static void Join(CCountry country, CUnit from, CUnit made)
	{
		if (country.OutlinerLayout(made.Kind) is not { } layout)
		{
			return;
		}
		foreach (COutlinerLayout list in new[] { layout, layout.Headquarters })
		{
			if (list.GroupOf(from.Id) is { } group && !group.Units.Contains(made.Id))
			{
				group.Units.Insert(group.Units.IndexOf(from.Id) + 1, made.Id);
			}
		}
	}

	private int IndexOfGroup(int id) => Items.FindIndex(item => item.Group is { } group && group.Id == id);

	/// <summary>Where in the main list a place is: its end where what it is before is not there.</summary>
	private int IndexOf(COutlinerPlace place)
	{
		int at = place.BeforeGroup > 0 ? IndexOfGroup(place.BeforeGroup)
			: place.BeforeUnit > 0 ? Items.FindIndex(item => item.Group is null && item.Unit == place.BeforeUnit) : -1;
		return at < 0 ? Items.Count : at;
	}
}
