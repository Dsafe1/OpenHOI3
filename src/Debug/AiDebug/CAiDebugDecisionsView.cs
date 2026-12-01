using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImGuiNET;
using OpenHOI3.Interface.AiDebug;
using OpenHOI3.Sim.Agents.Journal;
using Vector4 = System.Numerics.Vector4;

namespace OpenHOI3.Debug.AiDebug;

/// <summary>
/// The AI debugger's decisions (<c>docs/aidebug.md</c>, section 5): an agent's attack of one hour - its targets best first,
/// each with its weight's parts, its units and what each came to, and the decision - and the decisions about one unit,
/// drawn in the window from what <see cref="CAiDebugJournal"/> keeps.
/// </summary>
public sealed class CAiDebugDecisionsView
{
	private static readonly Vector4 Launched = new(0.45f, 1f, 0.45f, 1f);
	private static readonly Vector4 CalledOff = new(1f, 0.65f, 0.3f, 1f);
	private static readonly Vector4 Grey = new(0.7f, 0.7f, 0.7f, 1f);

	private readonly Func<int, string> _province;
	private readonly Func<int, string> _unit;
	private readonly Action<int> _centre;
	private readonly Action<int> _chooseUnit;

	/// <param name="province">A province's name and number.</param>
	/// <param name="unit">A unit's name.</param>
	/// <param name="centre">Centres the map on a province.</param>
	/// <param name="chooseUnit">Chooses a unit in the Unit tab.</param>
	public CAiDebugDecisionsView(Func<int, string> province, Func<int, string> unit, Action<int> centre, Action<int> chooseUnit)
	{
		_province = province;
		_unit = unit;
		_centre = centre;
		_chooseUnit = chooseUnit;
	}

	/// <summary>An agent's attack of one hour: the targets in their rank, those dropped after.</summary>
	public void DrawAttack(IReadOnlyList<CJournalEntry> entries)
	{
		List<CJournalTarget> targets = entries.OfType<CJournalTarget>().Where(target => target.Dropped == EJournalDrop.None)
			.OrderBy(target => target.Rank).ToList();
		if (targets.Count == 0)
		{
			ImGui.TextColored(Grey, "No attack this hour: no target, the frontier not at war, or no division committed.");
		}
		var attacks = entries.OfType<CJournalAttack>().ToDictionary(attack => attack.Target, attack => attack);
		var candidates = entries.OfType<CJournalCandidate>().GroupBy(candidate => candidate.Target)
			.ToDictionary(group => group.Key, group => group.ToList());
		foreach (CJournalTarget target in targets)
		{
			attacks.TryGetValue(target.Province, out CJournalAttack? attack);
			string head = "#" + target.Rank.ToString(CultureInfo.InvariantCulture) + "  " + _province(target.Province)
				+ "  weight " + CAiDebugText.Thousandths(target.Weight)
				+ (attack is null ? "" : "  - " + Short(attack.Outcome) + ", odds " + CAiDebugJournalText.Odds(attack.Odds)
					+ " / " + CAiDebugJournalText.Odds(attack.AttackBar));
			if (attack is not null)
			{
				ImGui.PushStyleColor(ImGuiCol.Text, Colour(attack.Outcome));
			}
			bool open = ImGui.TreeNode(head + "###target" + target.Province.ToString(CultureInfo.InvariantCulture));
			if (attack is not null)
			{
				ImGui.PopStyleColor();
			}
			if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
			{
				_centre(target.Province);
			}
			if (!open)
			{
				continue;
			}
			ImGui.TextWrapped("Weight " + CAiDebugJournalText.Weight(target));
			if (attack is not null)
			{
				ImGui.TextWrapped(string.Create(CultureInfo.InvariantCulture,
					$"Stance {CAiDebugText.Stance(attack.Stance)} (plan {CAiDebugText.Stance(attack.PlanStance)}); may attack: {(attack.MayAttack ? "yes" : "no")}"
					+ $"{(attack.Shared ? ", friends beside it in more than one block" : "")}; defenders {attack.Defenders}; odds "
					+ $"{CAiDebugJournalText.Odds(attack.OddsBefore)} -> {CAiDebugJournalText.Odds(attack.Odds)}; attack bar "
					+ $"{CAiDebugJournalText.Odds(attack.AttackBar)}, cancel bar {CAiDebugJournalText.Odds(attack.CancelBar)}."));
				ImGui.TextColored(Colour(attack.Outcome), CAiDebugJournalText.Outcome(attack.Outcome));
				if (attack.Sent.Count > 0)
				{
					ImGui.TextWrapped("Sent in: " + CAiDebugJournalText.Units(attack.Sent, _unit));
				}
				if (attack.Supporting.Count > 0)
				{
					ImGui.TextWrapped("Supporting: " + CAiDebugJournalText.Units(attack.Supporting, _unit));
				}
				if (attack.StoodDown.Count > 0)
				{
					ImGui.TextWrapped("Stood down: " + CAiDebugJournalText.Units(attack.StoodDown, _unit));
				}
			}
			if (candidates.TryGetValue(target.Province, out List<CJournalCandidate>? beside))
			{
				ImGui.TextUnformatted("Units beside it, the candidates cheapest first:");
				foreach (CJournalCandidate candidate in beside.Where(each => CAiDebugJournalText.WasCandidate(each.Outcome))
					.Concat(beside.Where(each => !CAiDebugJournalText.WasCandidate(each.Outcome))))
				{
					string line = _unit(candidate.Unit) + " at " + _province(candidate.From) + ": " + CAiDebugJournalText.Candidate(candidate)
						+ (CAiDebugJournalText.WasCandidate(candidate.Outcome) ? ", cost " + CAiDebugText.Thousandths(candidate.Cost) : "");
					Vector4 colour = candidate.Outcome switch
					{
						EJournalCandidate.Joined or EJournalCandidate.JoinedMustStay => Launched,
						_ when CAiDebugJournalText.WasCandidate(candidate.Outcome) => new Vector4(1f, 1f, 1f, 1f),
						_ => Grey,
					};
					ImGui.PushStyleColor(ImGuiCol.Text, colour);
					if (ImGui.Selectable(line + "##cand" + target.Province.ToString(CultureInfo.InvariantCulture) + "_"
						+ candidate.Unit.ToString(CultureInfo.InvariantCulture)))
					{
						_chooseUnit(candidate.Unit);
					}
					ImGui.PopStyleColor();
				}
			}
			ImGui.TreePop();
		}
		List<CJournalTarget> dropped = entries.OfType<CJournalTarget>().Where(target => target.Dropped != EJournalDrop.None).ToList();
		if (dropped.Count > 0 && ImGui.TreeNode("Dropped - " + dropped.Count.ToString(CultureInfo.InvariantCulture) + "###dropped"))
		{
			foreach (CJournalTarget target in dropped)
			{
				ImGui.TextWrapped(_province(target.Province) + ": " + CAiDebugJournalText.Dropped(target.Dropped));
			}
			ImGui.TreePop();
		}
		DrawLandBlock(entries);
		List<CJournalMove> moves = entries.OfType<CJournalMove>().ToList();
		if (moves.Count > 0 && ImGui.TreeNode("Moves posted this hour - " + moves.Count.ToString(CultureInfo.InvariantCulture) + "###moves"))
		{
			foreach (CJournalMove move in moves)
			{
				if (ImGui.Selectable(_unit(move.Unit) + ": " + CAiDebugJournalText.Move(move, _province) + "##move"
					+ move.Unit.ToString(CultureInfo.InvariantCulture) + "_" + move.To.ToString(CultureInfo.InvariantCulture)))
				{
					_chooseUnit(move.Unit);
				}
			}
			ImGui.TreePop();
		}
	}

	/// <summary>
	/// The commitment, the split and its garrisons, the line and the pulls of the hour, each a tree of its own: what was
	/// counted and what became of each division.
	/// </summary>
	private void DrawLandBlock(IReadOnlyList<CJournalEntry> entries)
	{
		List<CJournalCommitment> commitments = entries.OfType<CJournalCommitment>().ToList();
		CJournalReserve? reserve = entries.OfType<CJournalReserve>().LastOrDefault();
		if ((commitments.Count > 0 || reserve is not null)
			&& ImGui.TreeNode("Commitment - " + commitments.Count.ToString(CultureInfo.InvariantCulture) + " divisions###commitment"))
		{
			if (reserve is not null)
			{
				string none = reserve.Surplus < 0 ? " (frontier not at war, or too few divisions: no reserve)" : "";
				ImGui.TextWrapped(string.Create(CultureInfo.InvariantCulture,
					$"Strength bar (factor) {CAiDebugText.Thousandths(reserve.Factor)}; committed by the test {reserve.Committed}, held back {reserve.HeldBack}; area of operations {reserve.Area} provinces; reserve surplus {reserve.Surplus}{none}."));
			}
			foreach (CJournalCommitment commitment in commitments)
			{
				UnitLine(commitment.Unit, CAiDebugJournalText.Commitment(commitment), "commit");
			}
			ImGui.TreePop();
		}
		CJournalSplit? split = entries.OfType<CJournalSplit>().LastOrDefault();
		List<CJournalGarrison> garrisons = entries.OfType<CJournalGarrison>().ToList();
		if ((split is not null || garrisons.Count > 0) && ImGui.TreeNode("Garrisons and line###split"))
		{
			if (split is not null)
			{
				ImGui.TextWrapped(string.Create(CultureInfo.InvariantCulture,
					$"{split.Divisions} divisions over {split.Positions} positions: {split.Garrisons} garrisons, {split.Line} to the line. Front counted {split.Front}, enemies {split.Enemies}, strong targets {split.Strong}, with a garrison brigade {split.Brigaded}."));
				ImGui.TextWrapped("Garrison targets: " + (split.Targets.Count == 0 ? "-" : string.Join(", ", split.Targets.Select(_province))));
			}
			foreach (CJournalGarrison garrison in garrisons)
			{
				UnitLine(garrison.Unit, CAiDebugJournalText.Garrison(garrison.Kind), "garrison");
			}
			ImGui.TreePop();
		}
		List<CJournalLine> lines = entries.OfType<CJournalLine>().ToList();
		if (lines.Count > 0 && ImGui.TreeNode("Line - " + lines.Count.ToString(CultureInfo.InvariantCulture) + " divisions, "
			+ lines.Count(line => line.Decision is EJournalLine.Sent or EJournalLine.SecondRing).ToString(CultureInfo.InvariantCulture)
			+ " sent###line"))
		{
			// The ones that moved first: what stayed is most of a quiet front.
			foreach (CJournalLine line in lines.OrderBy(line => line.Decision is EJournalLine.Sent or EJournalLine.SecondRing ? 0 : 1))
			{
				UnitLine(line.Unit, CAiDebugJournalText.Line(line, _province), "line");
				if (line.Keys.Count > 0)
				{
					ImGui.Indent();
					ImGui.TextColored(Grey, "keys: " + CAiDebugJournalText.Keys(line.Keys, line.To, _province));
					ImGui.Unindent();
				}
			}
			ImGui.TreePop();
		}
		List<CJournalPull> pulls = entries.OfType<CJournalPull>().ToList();
		if (pulls.Count > 0 && ImGui.TreeNode("Pulls of short positions - " + pulls.Count.ToString(CultureInfo.InvariantCulture) + "###pulls"))
		{
			foreach (CJournalPull pull in pulls)
			{
				ImGui.TextWrapped(CAiDebugJournalText.Pull(pull, _province, _unit));
				if (pull.Keyed.Count > 0)
				{
					ImGui.Indent();
					ImGui.TextColored(Grey, "keyed: " + CAiDebugJournalText.Keys(pull.Keyed, pull.Pulled, _unit));
					ImGui.Unindent();
				}
			}
			ImGui.TreePop();
		}
	}

	/// <summary>A unit's line in a list, choosing the unit when clicked.</summary>
	private void UnitLine(int unit, string text, string list)
	{
		if (ImGui.Selectable(_unit(unit) + ": " + text + "##" + list + unit.ToString(CultureInfo.InvariantCulture)))
		{
			_chooseUnit(unit);
		}
	}

	/// <summary>The decisions about one unit, the newest first, each with when it was made.</summary>
	public void DrawUnit(IReadOnlyList<CJournalEntry> entries, int unit, Func<long, string> when)
	{
		if (entries.Count == 0)
		{
			ImGui.TextColored(Grey, "No decision about it in the days kept.");
			return;
		}
		foreach (CJournalEntry entry in entries)
		{
			ImGui.TextColored(Grey, when(entry.Hour));
			ImGui.SameLine();
			ImGui.TextWrapped(CAiDebugJournalText.AboutUnit(entry, unit, _province));
		}
	}

	private static string Short(EJournalAttackOutcome outcome) => outcome switch
	{
		EJournalAttackOutcome.Launched => "launched",
		EJournalAttackOutcome.CalledOff => "called off",
		EJournalAttackOutcome.MayNotAttack => "may not attack",
		EJournalAttackOutcome.OddsUnderBar => "odds under bar",
		EJournalAttackOutcome.AllMustStay => "all must stay",
		_ => "no unit joined",
	};

	private static Vector4 Colour(EJournalAttackOutcome outcome) => outcome switch
	{
		EJournalAttackOutcome.Launched => Launched,
		EJournalAttackOutcome.CalledOff => CalledOff,
		_ => Grey,
	};
}
