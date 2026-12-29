using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImGuiNET;
using OpenHOI3.Interface.AiDebug;
using OpenHOI3.Screens;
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
			CImGuiText.TextColored(Grey, "No attack this hour: no target, the frontier not at war, or no division committed.");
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
			CImGuiText.TextWrapped("Weight " + CAiDebugJournalText.Weight(target));
			if (attack is not null)
			{
				CImGuiText.TextWrapped(string.Create(CultureInfo.InvariantCulture,
					$"Stance {CAiDebugText.Stance(attack.Stance)} (plan {CAiDebugText.Stance(attack.PlanStance)}); may attack: {(attack.MayAttack ? "yes" : "no")}"
					+ $"{(attack.Shared ? ", friends beside it in more than one block" : "")}; defenders {attack.Defenders}; odds "
					+ $"{CAiDebugJournalText.Odds(attack.OddsBefore)} -> {CAiDebugJournalText.Odds(attack.Odds)}; attack bar "
					+ $"{CAiDebugJournalText.Odds(attack.AttackBar)}, cancel bar {CAiDebugJournalText.Odds(attack.CancelBar)}."));
				CImGuiText.TextColored(Colour(attack.Outcome), CAiDebugJournalText.Outcome(attack.Outcome));
				if (attack.Sent.Count > 0)
				{
					CImGuiText.TextWrapped("Sent in: " + CAiDebugJournalText.Units(attack.Sent, _unit));
				}
				if (attack.Supporting.Count > 0)
				{
					CImGuiText.TextWrapped("Supporting: " + CAiDebugJournalText.Units(attack.Supporting, _unit));
				}
				if (attack.StoodDown.Count > 0)
				{
					CImGuiText.TextWrapped("Stood down: " + CAiDebugJournalText.Units(attack.StoodDown, _unit));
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
				CImGuiText.TextWrapped(_province(target.Province) + ": " + CAiDebugJournalText.Dropped(target.Dropped));
			}
			ImGui.TreePop();
		}
		DrawLandBlock(entries);
		DrawLandBlockRest(entries);
		DrawSea(entries);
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
				CImGuiText.TextWrapped(string.Create(CultureInfo.InvariantCulture,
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
				CImGuiText.TextWrapped(string.Create(CultureInfo.InvariantCulture,
					$"{split.Divisions} divisions over {split.Positions} positions: {split.Garrisons} garrisons, {split.Line} to the line. Front counted {split.Front}, enemies {split.Enemies}, strong targets {split.Strong}, with a garrison brigade {split.Brigaded}."));
				CImGuiText.TextWrapped("Garrison targets: " + (split.Targets.Count == 0 ? "-" : string.Join(", ", split.Targets.Select(_province))));
			}
			foreach (CJournalGarrison garrison in garrisons)
			{
				UnitLine(garrison.Unit, CAiDebugJournalText.Garrison(garrison.Kind), "garrison");
			}
			ImGui.TreePop();
		}
		List<CJournalLine> lines = entries.OfType<CJournalLine>().ToList();
		if (lines.Count > 0 && ImGui.TreeNode("Line - " + lines.Count.ToString(CultureInfo.InvariantCulture) + " divisions, "
			+ lines.Count(line => line.Decision is EJournalLine.Sent or EJournalLine.SecondRing or EJournalLine.SentBySea).ToString(CultureInfo.InvariantCulture)
			+ " sent###line"))
		{
			// The ones that moved first: what stayed is most of a quiet front.
			foreach (CJournalLine line in lines.OrderBy(line => line.Decision is EJournalLine.Sent or EJournalLine.SecondRing or EJournalLine.SentBySea ? 0 : 1))
			{
				UnitLine(line.Unit, CAiDebugJournalText.Line(line, _province), "line");
				if (line.Keys.Count > 0)
				{
					ImGui.Indent();
					CImGuiText.TextColored(Grey, "keys: " + CAiDebugJournalText.Keys(line.Keys, line.To, _province));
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
				CImGuiText.TextWrapped(CAiDebugJournalText.Pull(pull, _province, _unit));
				if (pull.Keyed.Count > 0)
				{
					ImGui.Indent();
					CImGuiText.TextColored(Grey, "keyed: " + CAiDebugJournalText.Keys(pull.Keyed, pull.Pulled, _unit));
					ImGui.Unindent();
				}
			}
			ImGui.TreePop();
		}
	}

	/// <summary>
	/// The rest of the land block of the hour: the dispatcher's line, the garrisons filled, the reserve placed, the fallback, the
	/// march check and the paradrops, each a tree of its own.
	/// </summary>
	private void DrawLandBlockRest(IReadOnlyList<CJournalEntry> entries)
	{
		if (entries.OfType<CJournalDispatch>().LastOrDefault() is { } dispatch)
		{
			CImGuiText.TextWrapped("Dispatch: " + CAiDebugJournalText.Dispatch(dispatch));
		}
		List<CJournalGarrisonTarget> garrisonTargets = entries.OfType<CJournalGarrisonTarget>().ToList();
		if (garrisonTargets.Count > 0 && ImGui.TreeNode("Garrisons filled - " + garrisonTargets.Count.ToString(CultureInfo.InvariantCulture)
			+ " targets, " + garrisonTargets.Count(target => target.Short > 0).ToString(CultureInfo.InvariantCulture) + " short###garrisonfill"))
		{
			foreach (CJournalGarrisonTarget target in garrisonTargets.OrderByDescending(target => target.Short))
			{
				ImGui.PushStyleColor(ImGuiCol.Text, target.Short > 0 ? CalledOff : new Vector4(1f, 1f, 1f, 1f));
				if (ImGui.Selectable(CAiDebugJournalText.GarrisonTarget(target, _province, _unit) + "##gt"
					+ target.Province.ToString(CultureInfo.InvariantCulture)))
				{
					_centre(target.Province);
				}
				ImGui.PopStyleColor();
			}
			ImGui.TreePop();
		}
		List<CJournalReservePlace> places = entries.OfType<CJournalReservePlace>().ToList();
		if (places.Count > 0 && ImGui.TreeNode("Reserve placed - " + places.Count.ToString(CultureInfo.InvariantCulture) + " held back, "
			+ places.Count(place => place.Outcome == EJournalReserve.Sent).ToString(CultureInfo.InvariantCulture) + " sent###reserveplace"))
		{
			foreach (CJournalReservePlace place in places.OrderBy(place => place.Outcome == EJournalReserve.Sent ? 0 : 1))
			{
				UnitLine(place.Unit, CAiDebugJournalText.ReservePlace(place, _province), "rp");
			}
			ImGui.TreePop();
		}
		List<CJournalSectorCut> cuts = entries.OfType<CJournalSectorCut>().ToList();
		List<CJournalRelief> reliefs = entries.OfType<CJournalRelief>().ToList();
		if (cuts.Count + reliefs.Count > 0 && ImGui.TreeNode("Sectors - " + cuts.Count.ToString(CultureInfo.InvariantCulture) + " cut, "
			+ reliefs.Count.ToString(CultureInfo.InvariantCulture) + " reliefs###sectors"))
		{
			foreach (CJournalSectorCut cut in cuts)
			{
				CImGuiText.TextWrapped(CAiDebugJournalText.SectorCut(cut, _province, _unit));
			}
			foreach (CJournalRelief relief in reliefs)
			{
				UnitLine(relief.First, CAiDebugJournalText.Relief(relief, _province, _unit), "relief");
			}
			ImGui.TreePop();
		}
		List<CJournalFallBack> fallBacks = entries.OfType<CJournalFallBack>().ToList();
		if (fallBacks.Count > 0 && ImGui.TreeNode("Fallback - " + fallBacks.Count.ToString(CultureInfo.InvariantCulture) + " battles, "
			+ fallBacks.Count(fallBack => fallBack.Outcome == EJournalFallBack.FellBack).ToString(CultureInfo.InvariantCulture) + " fell back###fallback"))
		{
			foreach (CJournalFallBack fallBack in fallBacks.OrderBy(fallBack => fallBack.Outcome == EJournalFallBack.FellBack ? 0 : 1))
			{
				ImGui.PushStyleColor(ImGuiCol.Text, fallBack.Outcome == EJournalFallBack.FellBack ? CalledOff : Grey);
				if (ImGui.Selectable(CAiDebugJournalText.FallBack(fallBack, _province, _unit) + "##fb"
					+ fallBack.Province.ToString(CultureInfo.InvariantCulture)))
				{
					_centre(fallBack.Province);
				}
				ImGui.PopStyleColor();
			}
			ImGui.TreePop();
		}
		List<CJournalMarch> marches = entries.OfType<CJournalMarch>().ToList();
		if (marches.Count > 0 && ImGui.TreeNode("March check - " + marches.Count.ToString(CultureInfo.InvariantCulture) + "###march"))
		{
			foreach (CJournalMarch march in marches)
			{
				UnitLine(march.Unit, CAiDebugJournalText.March(march, _province), "march");
			}
			ImGui.TreePop();
		}
		List<CJournalParadrop> paradrops = entries.OfType<CJournalParadrop>().ToList();
		if (paradrops.Count > 0 && ImGui.TreeNode("Paradrops - " + paradrops.Count.ToString(CultureInfo.InvariantCulture) + "###paradrops"))
		{
			foreach (CJournalParadrop paradrop in paradrops)
			{
				CImGuiText.TextWrapped(CAiDebugJournalText.Paradrop(paradrop, _province, _unit));
			}
			ImGui.TreePop();
		}
	}

	/// <summary>
	/// The sealift and the invasions of the hour, a tree each: the areas the fill met, its picks, the targets set and cleared,
	/// the plan's embark and debark, the boarding and the sailing; each invasion's steps, and the planner's lines.
	/// </summary>
	private void DrawSea(IReadOnlyList<CJournalEntry> entries)
	{
		List<CJournalEntry> sealift = entries.Where(entry => entry is CJournalSealiftArea or CJournalSealiftPick or CJournalSealiftTarget
			or CJournalSealiftPlan or CJournalSealiftBoard or CJournalSail or CJournalArrivalBoard).ToList();
		if (sealift.Count > 0 && ImGui.TreeNode("Sealift - " + sealift.Count.ToString(CultureInfo.InvariantCulture) + "###sealift"))
		{
			foreach (CJournalEntry entry in sealift)
			{
				switch (entry)
				{
					case CJournalSealiftArea area:
						CImGuiText.TextWrapped(CAiDebugJournalText.SealiftArea(area, _province));
						break;
					case CJournalSealiftPick pick:
						ImGui.Indent();
						if (ImGui.Selectable(CAiDebugJournalText.SealiftPick(pick, _province, _unit) + "##pick" + pick.Area.ToString(CultureInfo.InvariantCulture)
							+ "_" + pick.Picked.ToString(CultureInfo.InvariantCulture)) && pick.Picked != 0)
						{
							_chooseUnit(pick.Picked);
						}
						ImGui.Unindent();
						break;
					case CJournalSealiftTarget target:
						UnitLine(target.Unit, CAiDebugJournalText.SealiftTarget(target, _province), "st" + target.Target.ToString(CultureInfo.InvariantCulture));
						break;
					case CJournalSealiftPlan plan:
						CImGuiText.TextWrapped("Plan: " + CAiDebugJournalText.SealiftPlan(plan, _province));
						break;
					case CJournalSealiftBoard board:
						CImGuiText.TextWrapped("Boarding " + CAiDebugJournalText.SealiftBoard(board, _province, _unit));
						break;
					case CJournalSail sail:
						UnitLine(sail.Fleet, CAiDebugJournalText.Sail(sail, _province, _unit), "sail");
						break;
					case CJournalArrivalBoard arrival:
						UnitLine(arrival.Unit, CAiDebugJournalText.ArrivalBoard(arrival, _province, _unit), "arrival");
						break;
				}
			}
			ImGui.TreePop();
		}
		List<CJournalInvasion> invasions = entries.OfType<CJournalInvasion>().ToList();
		List<CJournalNote> notes = entries.OfType<CJournalNote>().ToList();
		if ((invasions.Count > 0 || notes.Count > 0) && ImGui.TreeNode("Invasions - " + invasions.Count.ToString(CultureInfo.InvariantCulture)
			+ " steps, " + notes.Count.ToString(CultureInfo.InvariantCulture) + " lines of the planner###invasions"))
		{
			foreach (CJournalInvasion invasion in invasions)
			{
				if (ImGui.Selectable(CAiDebugJournalText.Invasion(invasion, _province, _unit) + "##inv" + invasion.Objective.ToString(CultureInfo.InvariantCulture)
					+ "_" + ((int)invasion.Step).ToString(CultureInfo.InvariantCulture)))
				{
					_centre(invasion.Province > 0 ? invasion.Province : invasion.Objective);
				}
			}
			if (notes.Count > 0)
			{
				CImGuiText.TextColored(Grey, "The planner, in its own words:");
				foreach (CJournalNote note in notes)
				{
					CImGuiText.TextWrapped(note.Text);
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
			CImGuiText.TextColored(Grey, "No decision about it in the days kept.");
			return;
		}
		foreach (CJournalEntry entry in entries)
		{
			CImGuiText.TextColored(Grey, when(entry.Hour));
			ImGui.SameLine();
			CImGuiText.TextWrapped(CAiDebugJournalText.AboutUnit(entry, unit, _province));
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
