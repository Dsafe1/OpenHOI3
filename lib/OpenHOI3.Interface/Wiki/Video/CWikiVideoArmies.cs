using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// Every division's men and province, hour by hour, for a video of the war (<c>docs/mechanics/video.md</c>, section 4):
/// its province exact (<c>unit_created</c>, <c>unit_moved</c>), its owner exact (<c>unit_owner</c>), in service from its
/// making to its removal (<c>unit_removed</c>); its men a <b>visualisation figure</b>, interpolated - the strength
/// <c>unit_month</c> wrote at each month's turn, between two turns falling by each of its land battles' losses as the
/// battle ends (<c>battle_unit</c>'s <c>strength_lost</c>) and the rest of the change - what it was given back - spread
/// evenly over the month; before its first turn its first, after its last its last less what it lost since. A strength
/// point is a hundred men. Walked forward only.
/// </summary>
public sealed class CWikiVideoArmies
{
	/// <summary>A division followed: its owner and province now, and its months and losses.</summary>
	public sealed class CDivision
	{
		public int Id { get; init; }
		public string Owner { get; set; } = "";
		public int Province { get; set; }
		public long Made { get; init; }
		public long Removed { get; set; } = long.MaxValue;
		public List<(long Hour, long Strength)> Months { get; } = new();
		public List<(long Hour, long Lost)> Losses { get; } = new();
		internal int Month;
	}

	private readonly CWikiRecord _r;
	private readonly Dictionary<int, CDivision> _divisions = new();
	private readonly List<CDivision> _inOrder = new();
	private readonly CPlaythroughTable _moved, _owner;
	private readonly int _movedUnit, _movedProvince, _ownerUnit, _ownerTo;
	private int _movedRow, _ownerRow;

	public long Hour { get; private set; } = long.MinValue;

	public CWikiVideoArmies(CWikiRecord r)
	{
		_r = r;
		CPlaythroughTable created = r.T("unit_created");
		int cUnit = CWikiRecord.C(created, "unit"), cOwner = CWikiRecord.C(created, "owner"), cKind = CWikiRecord.C(created, "kind"),
			cProvince = CWikiRecord.C(created, "province");
		for (int row = 0; row < created.Count; row++)
		{
			if ((EUnitKind)created[row, cKind] != EUnitKind.Division)
			{
				continue;
			}
			var division = new CDivision
			{
				Id = created[row, cUnit],
				Owner = r.Text(created[row, cOwner]),
				Province = created[row, cProvince],
				Made = created.Hours[row],
			};
			if (_divisions.TryAdd(division.Id, division))
			{
				_inOrder.Add(division);
			}
		}
		CPlaythroughTable removed = r.T("unit_removed");
		int rUnit = CWikiRecord.C(removed, "unit");
		for (int row = 0; row < removed.Count; row++)
		{
			if (_divisions.TryGetValue(removed[row, rUnit], out CDivision? division))
			{
				division.Removed = Math.Min(division.Removed, removed.Hours[row]);
			}
		}
		CPlaythroughTable months = r.T("unit_month");
		int mUnit = CWikiRecord.C(months, "unit"), mStrength = CWikiRecord.C(months, "strength");
		for (int row = 0; row < months.Count; row++)
		{
			if (_divisions.TryGetValue(months[row, mUnit], out CDivision? division))
			{
				division.Months.Add((months.Hours[row], months[row, mStrength]));
			}
		}
		// A land battle's losses, as it ends.
		CPlaythroughTable ended = r.T("battle_ended"), units = r.T("battle_unit");
		int eBattle = CWikiRecord.C(ended, "battle"), eKind = CWikiRecord.C(ended, "kind");
		var land = new HashSet<int>();
		for (int row = 0; row < ended.Count; row++)
		{
			if ((ECombatKind)ended[row, eKind] == ECombatKind.Land)
			{
				land.Add(ended[row, eBattle]);
			}
		}
		int bBattle = CWikiRecord.C(units, "battle"), bUnit = CWikiRecord.C(units, "unit"), bLost = CWikiRecord.C(units, "strength_lost");
		for (int row = 0; row < units.Count; row++)
		{
			if (units[row, bLost] > 0 && land.Contains(units[row, bBattle]) && _divisions.TryGetValue(units[row, bUnit], out CDivision? division))
			{
				division.Losses.Add((units.Hours[row], units[row, bLost]));
			}
		}
		_moved = r.T("unit_moved");
		_movedUnit = CWikiRecord.C(_moved, "unit");
		_movedProvince = CWikiRecord.C(_moved, "province");
		_owner = r.T("unit_owner");
		_ownerUnit = CWikiRecord.C(_owner, "unit");
		_ownerTo = CWikiRecord.C(_owner, "to");
	}

	public IReadOnlyCollection<CDivision> Divisions => _inOrder;

	/// <summary>Moves every division and gives it its owner as the record has them at <paramref name="hour"/>; forward only.</summary>
	public void AdvanceTo(long hour)
	{
		for (; _movedRow < _moved.Count && _moved.Hours[_movedRow] <= hour; _movedRow++)
		{
			if (_divisions.TryGetValue(_moved[_movedRow, _movedUnit], out CDivision? division))
			{
				division.Province = _moved[_movedRow, _movedProvince];
			}
		}
		for (; _ownerRow < _owner.Count && _owner.Hours[_ownerRow] <= hour; _ownerRow++)
		{
			if (_divisions.TryGetValue(_owner[_ownerRow, _ownerUnit], out CDivision? division))
			{
				division.Owner = _r.Text(_owner[_ownerRow, _ownerTo]);
			}
		}
		Hour = hour;
	}

	/// <summary>The divisions in service at the hour walked to, each with its men then.</summary>
	public IEnumerable<(CDivision Division, long Men)> InService()
	{
		foreach (CDivision division in _inOrder)
		{
			if (division.Made <= Hour && division.Removed > Hour && division.Months.Count > 0)
			{
				long strength = Strength(division, Hour);
				if (strength > 0)
				{
					yield return (division, CWikiRecord.Men(strength));
				}
			}
		}
	}

	/// <summary>
	/// A division's strength at an hour, interpolated (above): its month's turn before and after, the battles between
	/// stepping it down as each ends and the rest of the change spread evenly.
	/// </summary>
	public static long Strength(CDivision division, long hour)
	{
		List<(long Hour, long Strength)> months = division.Months;
		while (division.Month + 1 < months.Count && months[division.Month + 1].Hour <= hour)
		{
			division.Month++;
		}
		(long from, long s0) = months[division.Month];
		if (from > hour)
		{
			return s0;
		}
		long lostToNow = Lost(division, from, hour);
		if (division.Month + 1 >= months.Count)
		{
			return Math.Max(0, s0 - lostToNow);
		}
		(long to, long s1) = months[division.Month + 1];
		long lostInMonth = Lost(division, from, to);
		double share = to > from ? (double)(hour - from) / (to - from) : 1;
		return Math.Max(0, (long)Math.Round(s0 - lostToNow + (s1 - s0 + lostInMonth) * share));
	}

	/// <summary>What a division lost in land battles ended after one hour and at or before another.</summary>
	private static long Lost(CDivision division, long after, long upTo)
	{
		long lost = 0;
		foreach ((long hour, long amount) in division.Losses)
		{
			if (hour > after && hour <= upTo)
			{
				lost += amount;
			}
		}
		return lost;
	}
}
