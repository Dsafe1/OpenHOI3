using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The filters of a country's order of battle (<c>docs/mechanics/wiki.md</c>, section 4, <i>Filters</i>), read from its
/// address's query (<see cref="CWikiQuery"/>): what kind of unit - land, naval, air; what type of brigade, ship or group it
/// holds or held; the headquarters it is under, or served under last; whether it is in service or gone, and how; and
/// words of its name or its commander's. Each unit is an <see cref="Item"/>, read the same for one in service and one
/// gone; the filters combine, a unit shown where it passes all. Each filter's choices are counted with the others as they
/// are (<see cref="Bar"/>), as a shop's filters count theirs.
/// </summary>
public sealed class CWikiOobFilter
{
	public const string KindKey = "kind", TypeKey = "type", UnderKey = "under", StatusKey = "status", NameKey = "name";

	/// <summary>The query's keys in the order the bar draws them.</summary>
	public static readonly string[] Keys = { KindKey, StatusKey, TypeKey, UnderKey, NameKey };

	/// <summary>The kinds, as the query names them: land (divisions and headquarters), naval (fleets), air (wings).</summary>
	public static readonly string[] Kinds = { "land", "naval", "air" };

	/// <summary>
	/// The states, as the query names them: in service, then gone - any way, then each of the ways the history's chart of
	/// where its divisions went tells apart (<see cref="Fate"/>, from 1).
	/// </summary>
	public static readonly string[] Statuses = { "service", "gone", "destroyed", "sea", "country", "merged", "handed" };

	/// <summary>
	/// A unit as the filters read it: its id; whether it is in service; its kind; the types of brigade, ship or group it
	/// holds - for one gone, every type it ever held; how it went (<see cref="Fate"/>: 0 in service); its name and its
	/// commander's ("" for none, or not known for one gone); and the headquarters above it, the nearest first.
	/// </summary>
	public sealed record Item(int Id, bool InService, EUnitKind Kind, IReadOnlyCollection<string> Types, int Fate, string Name, string Commander, IReadOnlyList<int> Above);

	/// <summary>The kind chosen ("" for any), as <see cref="Kinds"/> names it.</summary>
	public string Kind { get; private init; } = "";

	/// <summary>The type key chosen, as the unit files name it; "" for any.</summary>
	public string Type { get; private init; } = "";

	/// <summary>The headquarters chosen, a unit's id; 0 for any.</summary>
	public int Under { get; private init; }

	/// <summary>The state chosen ("" for any), as <see cref="Statuses"/> names it.</summary>
	public string Status { get; private init; } = "";

	/// <summary>The words searched for, as typed; "" for none.</summary>
	public string Name { get; private init; } = "";

	private string _folded = "";

	/// <summary>What of the query could not be read: a key no filter has, a value no choice is - left out, each its key and value.</summary>
	public List<(string Key, string Value)> Unread { get; } = new();

	/// <summary>The filters set as a query holds them, as read - a kind or a state in lower case - and nothing not read: the page's own address.</summary>
	public Dictionary<string, string> Values() => new()
	{
		[KindKey] = Kind,
		[TypeKey] = Type,
		[UnderKey] = Under == 0 ? "" : Under.ToString(System.Globalization.CultureInfo.InvariantCulture),
		[StatusKey] = Status,
		[NameKey] = Name,
	};

	/// <summary>Whether any filter is set: the page shows less than all.</summary>
	public bool Any => Kind.Length > 0 || Type.Length > 0 || Under != 0 || Status.Length > 0 || Name.Length > 0;

	/// <summary>The filters an address's query names; none for an address without one.</summary>
	public static CWikiOobFilter Read(IReadOnlyDictionary<string, string> values)
	{
		string kind = "", type = "", status = "", name = "";
		int under = 0;
		var unread = new List<(string Key, string Value)>();
		foreach ((string key, string value) in values)
		{
			string lower = value.ToLowerInvariant();
			switch (key)
			{
				case KindKey when Kinds.Contains(lower):
					kind = lower;
					break;
				case StatusKey when Statuses.Contains(lower):
					status = lower;
					break;
				case TypeKey:
					type = value;
					break;
				case UnderKey when int.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int id) && id > 0:
					under = id;
					break;
				case NameKey:
					name = value;
					break;
				default:
					if (value.Length > 0 || !Keys.Contains(key))
					{
						unread.Add((key, value));
					}
					break;
			}
		}
		var filter = new CWikiOobFilter { Kind = kind, Type = type, Under = under, Status = status, Name = name, _folded = CWiki.Fold(name) };
		filter.Unread.AddRange(unread);
		return filter;
	}

	/// <summary>
	/// How a unit gone went, as the chart of where its divisions went tells it apart: 1 destroyed - lost in the field
	/// however it fell; 2 lost at sea with its transports or its last ship; 3 lost with its country, annexed or gone into
	/// exile; 4 merged or disbanded, by its country or an event; 5 handed to another country.
	/// </summary>
	public static int Fate(EUnitRemoval reason, bool handed) => handed ? 5 : reason switch
	{
		EUnitRemoval.Sunk or EUnitRemoval.PassengerLost => 2,
		EUnitRemoval.Annexed or EUnitRemoval.Exiled => 3,
		EUnitRemoval.Merged or EUnitRemoval.Disbanded or EUnitRemoval.Script or EUnitRemoval.RebelsGone or EUnitRemoval.Unknown or EUnitRemoval.Upgraded => 4,
		_ => 1,
	};

	/// <summary>The kind a unit is filtered as: a headquarters is the army's.</summary>
	public static string KindOf(EUnitKind kind) => kind switch { EUnitKind.Navy => "naval", EUnitKind.Air => "air", _ => "land" };

	/// <summary>Whether a unit passes every filter - but the one <paramref name="except"/> names, which a filter's counts leave out.</summary>
	public bool Passes(Item item, string except = "")
	{
		if (Kind.Length > 0 && except != KindKey && KindOf(item.Kind) != Kind)
		{
			return false;
		}
		if (Status.Length > 0 && except != StatusKey && !InStatus(item.Fate, Status))
		{
			return false;
		}
		if (Type.Length > 0 && except != TypeKey && !item.Types.Contains(Type))
		{
			return false;
		}
		if (Under != 0 && except != UnderKey && !item.Above.Contains(Under))
		{
			return false;
		}
		if (_folded.Length > 0 && except != NameKey && !Named(item))
		{
			return false;
		}
		return true;
	}

	/// <summary>Whether a unit's name or its commander's holds the words searched for, case and accents aside, as search finds them; worked out once a unit.</summary>
	private bool Named(Item item)
	{
		if (!_named.TryGetValue(item, out bool named))
		{
			named = CWiki.Fold(item.Name).Contains(_folded, StringComparison.Ordinal)
				|| item.Commander.Length > 0 && CWiki.Fold(item.Commander).Contains(_folded, StringComparison.Ordinal);
			_named[item] = named;
		}
		return named;
	}

	private readonly Dictionary<Item, bool> _named = new(ReferenceEqualityComparer.Instance);

	private static bool InStatus(int fate, string status) => status switch
	{
		"service" => fate == 0,
		"gone" => fate != 0,
		_ => fate == Array.IndexOf(Statuses, status) - 1,
	};

	/// <summary>
	/// The bar over the page (<see cref="CWikiFilterBar"/>), for a page at <paramref name="address"/> of these units: the
	/// kinds as buttons, then the states, the types and the headquarters as lists, each choice with how many units it
	/// would show; a box to search names; how many are shown; and the way back to all. <paramref name="headquarters"/> are
	/// those in service, in the tree's order, each with how deep it stands; <paramref name="name"/> names a unit by id.
	/// </summary>
	public CWikiFilterBar Bar(CWikiWords w, CWikiAddress address, IReadOnlyList<Item> items, IReadOnlyList<(int Id, int Depth)> headquarters, Func<int, string> name)
	{
		CWikiAddress plain = CWikiQuery.Without(address);
		int inService = items.Count(i => i.InService), gone = items.Count - inService;
		var passing = items.Where(i => Passes(i)).ToList();
		int shownService = passing.Count(i => i.InService), shownGone = passing.Count - shownService;
		string shown = !Any ? "" : inService > 0 && gone > 0
			? w.Text("WIKI_OOB_FILTER_SHOWN", "$SERVICE$ of $SERVICE_ALL$ units in service and $GONE$ of $GONE_ALL$ gone shown",
				("SERVICE", CWikiWords.Figure(shownService)), ("SERVICE_ALL", CWikiWords.Figure(inService)), ("GONE", CWikiWords.Figure(shownGone)), ("GONE_ALL", CWikiWords.Figure(gone)))
			: w.Text("WIKI_OOB_FILTER_SHOWN_ONE", "$SHOWN$ of $ALL$ units shown", ("SHOWN", CWikiWords.Figure(passing.Count)), ("ALL", CWikiWords.Figure(items.Count)));
		var bar = new CWikiFilterBar
		{
			Address = address,
			SearchLabel = w.Text("WIKI_OOB_FILTER_NAME", "Name"),
			SearchKey = NameKey,
			SearchHint = w.Text("WIKI_OOB_FILTER_NAME_HINT", "A unit's or its commander's name"),
			SearchText = Name,
			Shown = shown,
			Reset = Any ? plain : null,
			ResetLabel = w.Text("WIKI_OOB_FILTER_RESET", "Reset filters"),
		};
		string Counted(int n) => CWikiWords.Figure(n);
		CWikiFilterOption All(string key, int count, bool chosen) => new(w.Text("WIKI_OOB_FILTER_ALL", "All"), Counted(count), CWikiQuery.With(address, key, ""), chosen);

		// Kind: a button each.
		var kinds = new CWikiFilterGroup { Label = w.Text("WIKI_OOB_FILTER_KIND", "Kind"), Style = EWikiFilterStyle.Chips };
		var byKind = items.Where(i => Passes(i, KindKey)).GroupBy(i => KindOf(i.Kind)).ToDictionary(g => g.Key, g => g.Count());
		kinds.Options.Add(All(KindKey, byKind.Values.Sum(), Kind.Length == 0));
		string[] kindWords = { w.Text("WIKI_OOB_FILTER_LAND", "Land"), w.Text("WIKI_OOB_FILTER_NAVAL", "Naval"), w.Text("WIKI_OOB_FILTER_AIR", "Air") };
		for (int k = 0; k < Kinds.Length; k++)
		{
			kinds.Options.Add(new CWikiFilterOption(kindWords[k], Counted(byKind.GetValueOrDefault(Kinds[k])), CWikiQuery.With(address, KindKey, Kinds[k]), Kind == Kinds[k]));
		}
		bar.Groups.Add(kinds);

		// State: in service, gone, and each way of going.
		var states = new CWikiFilterGroup { Label = w.Text("WIKI_OOB_FILTER_STATUS", "Status"), Style = EWikiFilterStyle.Menu };
		int[] byFate = new int[6];
		foreach (Item item in items.Where(i => Passes(i, StatusKey)))
		{
			byFate[item.Fate]++;
		}
		states.Options.Add(All(StatusKey, byFate.Sum(), Status.Length == 0));
		string[] stateWords =
		{
			w.Text("WIKI_FLOW_IN_SERVICE", "In service"), w.Text("WIKI_OOB_FILTER_GONE", "Gone"), w.Text("WIKI_FLOW_DESTROYED", "Destroyed"),
			w.Text("WIKI_FLOW_SEA", "Lost at sea"), w.Text("WIKI_FLOW_WITH_COUNTRY", "Lost with its country"), w.Text("WIKI_FLOW_MERGED", "Merged or disbanded"),
			w.Text("WIKI_FLOW_HANDED", "Handed over"),
		};
		for (int s = 0; s < Statuses.Length; s++)
		{
			int count = s == 0 ? byFate[0] : s == 1 ? byFate.Sum() - byFate[0] : byFate[s - 1];
			states.Options.Add(new CWikiFilterOption(stateWords[s], Counted(count), CWikiQuery.With(address, StatusKey, Statuses[s]), Status == Statuses[s], Depth: s >= 2 ? 1 : 0));
		}
		bar.Groups.Add(states);

		// Type: every type of the units the other filters leave, by its name in the game's words.
		var types = new CWikiFilterGroup { Label = w.Text("WIKI_OOB_FILTER_TYPE", "Type"), Style = EWikiFilterStyle.Menu };
		var byType = new Dictionary<string, int>(StringComparer.Ordinal);
		int typed = 0;
		foreach (Item item in items.Where(i => Passes(i, TypeKey)))
		{
			typed++;
			foreach (string type in item.Types)
			{
				byType[type] = byType.GetValueOrDefault(type) + 1;
			}
		}
		if (Type.Length > 0)
		{
			byType.TryAdd(Type, 0);
		}
		types.Options.Add(All(TypeKey, typed, Type.Length == 0));
		foreach ((string type, int count) in byType.Select(t => (Key: t.Key, Count: t.Value)).OrderBy(t => TypeName(w, t.Key), StringComparer.OrdinalIgnoreCase).ThenBy(t => t.Key, StringComparer.Ordinal))
		{
			types.Options.Add(new CWikiFilterOption(TypeName(w, type), Counted(count), CWikiQuery.With(address, TypeKey, type), Type == type));
		}
		bar.Groups.Add(types);

		// Headquarters: those in service in the tree's order, a step in a level; one chosen that is not among them, by its name.
		var under = new CWikiFilterGroup { Label = w.Text("WIKI_OOB_FILTER_UNDER", "Under"), Style = EWikiFilterStyle.Menu };
		var byHeadquarters = new Dictionary<int, int>();
		int placed = 0;
		foreach (Item item in items.Where(i => Passes(i, UnderKey)))
		{
			placed++;
			foreach (int above in item.Above)
			{
				byHeadquarters[above] = byHeadquarters.GetValueOrDefault(above) + 1;
			}
		}
		under.Options.Add(All(UnderKey, placed, Under == 0));
		bool listed = false;
		foreach ((int id, int depth) in headquarters)
		{
			if (byHeadquarters.GetValueOrDefault(id) > 0 || id == Under)
			{
				listed |= id == Under;
				under.Options.Add(new CWikiFilterOption(name(id), Counted(byHeadquarters.GetValueOrDefault(id)), CWikiQuery.With(address, UnderKey, id.ToString(System.Globalization.CultureInfo.InvariantCulture)), id == Under, depth));
			}
		}
		if (Under != 0 && !listed)
		{
			under.Options.Insert(1, new CWikiFilterOption(name(Under), Counted(byHeadquarters.GetValueOrDefault(Under)), address, true));
		}
		bar.Groups.Add(under);

		foreach ((string key, string value) in Unread)
		{
			bar.Faults.Add(Keys.Contains(key)
				? w.Text("WIKI_OOB_FILTER_BAD_VALUE", "“$VALUE$” is no choice of $KEY$, and is left out.", ("VALUE", value), ("KEY", key))
				: w.Text("WIKI_OOB_FILTER_BAD_KEY", "“$KEY$” is no filter of this page, and is left out; its filters: $KEYS$.", ("KEY", key), ("KEYS", string.Join(", ", Keys))));
		}
		return bar;
	}

	/// <summary>A type's name in the game's words, or its key as written where the game has none.</summary>
	public static string TypeName(CWikiWords w, string key) => w.Has(key) ? w.Game(key) : key;
}
