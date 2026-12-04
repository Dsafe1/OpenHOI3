using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// Where each country stood toward one country at an hour, as the record keeps its wars (<see cref="CWikiRecord.WarSpans"/>,
/// <see cref="CWikiRecord.AtWarAt"/>): <see cref="Own"/> the country itself and those on its side of a war both were in
/// then, <see cref="Enemy"/> those on the other side of one - an enemy in any war counted so over an ally in another - and
/// 0 anyone else. A unit's or a commander's map shades the land so. The sides change only at the hours of
/// <see cref="Hours"/>: a country joining or leaving a war of the country's, or the war ending.
/// </summary>
public sealed class CWikiMapAlignment
{
	public const int Own = 1, Enemy = 2;

	private readonly string _focal;
	private readonly List<(Dictionary<string, (int Side, List<(long From, long To)> Spans)> Members, long End)> _wars = new();

	public CWikiMapAlignment(CWikiRecord r, string focal)
	{
		_focal = focal;
		var hours = new SortedSet<long>();
		for (int war = 1; war <= r.State.Wars.Count; war++)
		{
			var members = r.WarSpans(war);
			if (focal.Length == 0 || !members.ContainsKey(focal))
			{
				continue;
			}
			long end = CWikiMapLand.WarEnd(r, war);
			_wars.Add((members, end));
			foreach (var member in members.Values)
			{
				foreach ((long from, long to) in member.Spans)
				{
					if (from >= 0)
					{
						hours.Add(from);
					}
					if (to >= 0)
					{
						hours.Add(to);
					}
				}
			}
			if (end >= 0)
			{
				hours.Add(end);
			}
		}
		Hours = hours.ToList();
	}

	/// <summary>Every hour at which some country's side toward the country may change, ascending.</summary>
	public IReadOnlyList<long> Hours { get; }

	/// <summary>A holder's side toward the country at an hour: <see cref="Own"/>, <see cref="Enemy"/> or 0; nobody's none.</summary>
	public int Side(string holder, long hour)
	{
		if (holder.Length == 0)
		{
			return 0;
		}
		if (holder == _focal)
		{
			return Own;
		}
		bool ally = false;
		foreach ((var members, long end) in _wars)
		{
			if (end >= 0 && hour >= end)
			{
				continue;
			}
			if (!members.TryGetValue(_focal, out var focal) || !In(focal.Spans, hour) || !members.TryGetValue(holder, out var other) || !In(other.Spans, hour))
			{
				continue;
			}
			if (other.Side != focal.Side)
			{
				return Enemy;
			}
			ally = true;
		}
		return ally ? Own : 0;
	}

	/// <summary>Whether a country was in a war at an hour, by its spans: from the hour it joined to the hour it left, that one not in it.</summary>
	public static bool In(List<(long From, long To)> spans, long hour) => spans.Any(s => hour >= s.From && (s.To < 0 || hour < s.To));
}
