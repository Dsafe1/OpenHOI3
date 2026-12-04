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
	private readonly CWikiRecord _r;
	private readonly List<(int War, long End)> _wars = new();

	public CWikiMapAlignment(CWikiRecord r, string focal)
	{
		_focal = focal;
		_r = r;
		var hours = new SortedSet<long>();
		for (int war = 1; war <= r.State.Wars.Count; war++)
		{
			// Each span with its side (CWikiRecord.SideSpans): a country that changed sides is of each in its turn.
			var members = r.SideSpans(war);
			if (focal.Length == 0 || !members.ContainsKey(focal))
			{
				continue;
			}
			long end = CWikiMapLand.WarEnd(r, war);
			_wars.Add((war, end));
			foreach (var spans in members.Values)
			{
				foreach ((long from, long to, _) in spans)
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
		foreach ((int war, long end) in _wars)
		{
			if (end >= 0 && hour >= end)
			{
				continue;
			}
			if (_r.SideIn(war, _focal, hour) is not (> 0 and int focal) || _r.SideIn(war, holder, hour) is not (> 0 and int other))
			{
				continue;
			}
			if (other != focal)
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
