using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// A surface's display list (<c>docs/mechanics/uilanguage.md</c>, section 19.1): its commands in the order drawn, and for
/// each node where its own stand - what it draws before its children, and what closes after them - so that **a change of
/// paint patches the list where one node's commands stand**, the rest kept. <see cref="Dirty"/> says the surface has to be
/// drawn again, and <see cref="Changed"/> which nodes; the surface takes them (<see cref="Taken"/>). A list nothing changed
/// is drawn by nothing again: at rest a window costs nothing.
/// </summary>
public sealed class CUiDrawList
{
	private readonly List<CUiDrawCommand> _commands = new();
	private readonly List<(int Start, int Count)> _segments = new();
	private readonly Dictionary<(int Node, bool Closing), int> _segmentOf = new();

	public IReadOnlyList<CUiDrawCommand> Commands => _commands;

	/// <summary>Counted up each time the list changes.</summary>
	public int Revision { get; private set; }

	public bool Dirty { get; private set; } = true;

	/// <summary>The nodes whose commands changed since the surface last took the list; empty after a whole build.</summary>
	public HashSet<int> Changed { get; } = new();

	/// <summary>Whether it is another list since the surface last took it, built whole, and not the same one patched.</summary>
	public bool Whole { get; private set; } = true;

	/// <summary>What each node of <see cref="Changed"/> drew when the surface last took the list, before its children and after them.</summary>
	public IReadOnlyDictionary<int, (IReadOnlyList<CUiDrawCommand> Before, IReadOnlyList<CUiDrawCommand> After)> Taking => _taking;

	private readonly Dictionary<int, (IReadOnlyList<CUiDrawCommand> Before, IReadOnlyList<CUiDrawCommand> After)> _taking = new();

	internal void Add(int node, IReadOnlyList<CUiDrawCommand> commands, bool closing)
	{
		_segmentOf[(node, closing)] = _segments.Count;
		_segments.Add((_commands.Count, commands.Count));
		_commands.AddRange(commands);
	}

	/// <summary>A node's commands drawn before its children.</summary>
	public IReadOnlyList<CUiDrawCommand> Before(int node) => Slice(node, false);

	/// <summary>A node's commands that close after its children: a clip, a group, a transform ended.</summary>
	public IReadOnlyList<CUiDrawCommand> After(int node) => Slice(node, true);

	/// <summary>Whether the list draws a node.</summary>
	public bool Draws(int node) => _segmentOf.ContainsKey((node, false));

	private IReadOnlyList<CUiDrawCommand> Slice(int node, bool closing)
	{
		if (!_segmentOf.TryGetValue((node, closing), out int index))
		{
			return Array.Empty<CUiDrawCommand>();
		}
		(int start, int count) = _segments[index];
		return _commands.GetRange(start, count);
	}

	/// <summary>A node's own commands put in the place of those it had; every other command kept where it stands.</summary>
	public void Patch(int node, IReadOnlyList<CUiDrawCommand> before, IReadOnlyList<CUiDrawCommand> after)
	{
		if (!Whole && !_taking.ContainsKey(node))
		{
			_taking[node] = (Before(node), After(node));
		}
		Replace(node, true, after);
		Replace(node, false, before);
		Revision++;
		Dirty = true;
		Changed.Add(node);
	}

	private void Replace(int node, bool closing, IReadOnlyList<CUiDrawCommand> commands)
	{
		if (!_segmentOf.TryGetValue((node, closing), out int index))
		{
			return;
		}
		(int start, int count) = _segments[index];
		if (count == commands.Count)
		{
			for (int i = 0; i < count; i++)
			{
				_commands[start + i] = commands[i];
			}
			return;
		}
		_commands.RemoveRange(start, count);
		_commands.InsertRange(start, commands);
		_segments[index] = (start, commands.Count);
		int shift = commands.Count - count;
		for (int i = index + 1; shift != 0 && i < _segments.Count; i++)
		{
			_segments[i] = (_segments[i].Start + shift, _segments[i].Count);
		}
	}

	/// <summary>The surface has drawn what changed.</summary>
	public void Taken()
	{
		Dirty = false;
		Whole = false;
		Changed.Clear();
		_taking.Clear();
	}

	internal void Built()
	{
		Revision++;
		Dirty = true;
		Whole = true;
		Changed.Clear();
		_taking.Clear();
	}
}
