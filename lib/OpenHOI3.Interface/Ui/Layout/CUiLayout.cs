using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui.Styles;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// Layout, the rule (<c>docs/mechanics/uilanguage.md</c>, section 10.1): **Clay's order of passes and flexbox's sharing of
/// room**, widths wholly before heights, a fixed number of passes, the whole a pure function of the tree.
/// <list type="number">
/// <item>Widths, leaves up: each node's wish and least - a text's wish its width on one line and its least its widest word,
/// a container's its children's along its direction plus gaps and pad (across it the largest), a clipping one not adding
/// its children's leasts, a <c>fill</c>'s wish nought, a share's nought; each held to its own least and most.</item>
/// <item>Widths, root down: a share is that share of the inner size less the gaps and takes no least or most; along the
/// direction room to spare is shared among the <c>fill</c>s by <c>grow</c> through CSS Flexbox's loop (9.7), and too little
/// room is taken from the widest first (Clay's rule), never under a child's least, nothing shrinking inside what clips;
/// across, every child not fixed is held to the inner size and never under its least.</item>
/// <item>Words wrapped at the width given; a <c>shrink</c> drawn smaller by whole steps; a text under the least size in
/// the screen's pixels drawn at it, and where it then still does not fit, wrapped.</item>
/// <item>Heights, leaves up; 5. heights, root down, as 1 and 2.</item>
/// <item>Positions from <c>align</c>, <c>justify</c>, pads and gaps - content larger than its parent laid from the start
/// whatever <c>justify</c> says - and in a <c>free</c> each child's own keys; then every edge rounded to the screen's
/// pixels, a half going up, by its <c>snap</c>, a node's size the difference of its rounded edges.</item>
/// </list>
/// <para>Ours, where the sources part: widest-first shrinking brings the widest to the next widest or down by their
/// share of what is still short, whichever is less - Clay's own code shares over every child that may shrink and finds
/// the next widest only after the widest in the children's order, which the rule as written does not mean.</para>
/// </summary>
public static class CUiLayout
{
	private const double Epsilon = 1e-9;

	/// <summary>Lays a box out in a rectangle: a fixed size is its own, a <c>fill</c> the room given, a <c>fit</c> its wish.</summary>
	/// <remarks>
	/// What scrolls beside a rail (<see cref="CUiBox.Strip"/>) is laid out as it was before, and all once more where that
	/// shows its strip wanted or not wanted: it is known only once its content's height is.
	/// </remarks>
	/// <param name="lost">What the rounding to the screen's pixels took of the width it is given, or added: its texts are broken into lines as
	/// at the width before it, so that what was measured for it where it stands - a place as high as its name needs - is what it draws.</param>
	public static void Run(CUiBox root, CUiLayoutOptions options, double width, double height, double x = 0, double y = 0, double lost = 0)
	{
		Once(root, options, width, height, x, y, lost);
		if (Settle(root, false))
		{
			Once(root, options, width, height, x, y, lost);
			if (Settle(root, true))
			{
				Once(root, options, width, height, x, y, lost);
			}
		}
	}

	/// <summary>Every strip kept or let go by what its box holds; whether one changed.</summary>
	/// <param name="more">Only kept, never let go: the second time round, so that it ends.</param>
	private static bool Settle(CUiBox box, bool more)
	{
		bool changed = false;
		if (box.Strip > 0 && CUiScrolling.Most(box) > CUiScrolling.LeastRoom is var wanted && wanted != box.Stripped && (wanted || !more))
		{
			box.Stripped = wanted;
			changed = true;
		}
		foreach (CUiBox child in box.Children)
		{
			changed |= Settle(child, more);
		}
		return changed;
	}

	private static void Once(CUiBox root, CUiLayoutOptions options, double width, double height, double x, double y, double lost)
	{
		var run = new Pass(options);
		Clear(root);
		run.Up(root, true);
		double wide = RootSize(root, true, width);
		root.W = Math.Max(0, wide + lost);
		run.Down(root, true);
		run.Wrap(root);
		Whole(root);
		if (Math.Abs(lost) > Epsilon)
		{
			root.W = wide;
			run.Down(root, true);
		}
		run.Up(root, false);
		root.H = RootSize(root, false, height);
		run.Down(root, false);
		run.Place(root, x, y);
		run.Snap(root);
	}

	/// <summary>Every box's width as its words were broken at, kept beside the one it is drawn at.</summary>
	private static void Whole(CUiBox box)
	{
		box.WholeW = box.W;
		foreach (CUiBox child in box.Children)
		{
			Whole(child);
		}
	}

	/// <summary>What a run before found gone: a window is laid out at the canvas's size and again at its place's.</summary>
	private static void Clear(CUiBox box)
	{
		box.Starved = box.Overflows = false;
		foreach (CUiBox child in box.Children)
		{
			Clear(child);
		}
	}

	/// <summary>
	/// A node whose width and height are both fixed is a layout boundary (10.1): a change inside it lays out what is inside
	/// it alone, where it stands.
	/// </summary>
	public static bool IsBoundary(CUiBox box) => box.Width.IsFixed && box.Height.IsFixed;

	/// <summary>Lays out again what a boundary holds, in the rectangle it has.</summary>
	public static void Relayout(CUiBox boundary, CUiLayoutOptions options)
	{
		if (!IsBoundary(boundary))
		{
			throw new ArgumentException("only a node of fixed width and height is laid out alone", nameof(boundary));
		}
		Within(boundary, options);
	}

	/// <summary>The same for a node known to be as large whatever it holds, though its own keys do not fix it: one that fills a parent that is.</summary>
	public static void Within(CUiBox held, CUiLayoutOptions options) => Run(held, options, held.W, held.H, held.Exact.X, held.Exact.Y, held.WholeW - held.W);

	private static double RootSize(CUiBox root, bool h, double available)
	{
		CUiLength length = Len(root, h);
		return length.Kind switch
		{
			EUiLength.Fixed => Hold(length.Value, Lo(root, h), Hi(root, h)),
			EUiLength.Fill => Hold(available, Least(root, h), Hi(root, h)),
			EUiLength.Percent or EUiLength.Computed => length.Of(available),
			_ => Wish(root, h),
		};
	}

	// ---- one axis, the other --------------------------------------------------------------------------------------

	private static CUiLength Len(CUiBox b, bool h) => h ? b.Width : b.Height;
	private static double Lo(CUiBox b, bool h) => h ? b.LeastWidth : b.LeastHeight;
	private static double Hi(CUiBox b, bool h) => h ? b.MostWidth : b.MostHeight;
	private static double Wish(CUiBox b, bool h) => h ? b.WishW : b.WishH;
	private static double Least(CUiBox b, bool h) => h ? b.LeastW : b.LeastH;
	private static double Size(CUiBox b, bool h) => h ? b.W : b.H;
	private static double PadStart(CUiBox b, bool h) => h ? b.Pad.Left : b.Pad.Top;
	private static double PadSum(CUiBox b, bool h) => h ? b.Pad.Across + (b.Stripped ? b.Strip : 0) : b.Pad.Down;
	private static double MarginStart(CUiBox b, bool h) => h ? b.Margin.Left : b.Margin.Top;
	private static double MarginSum(CUiBox b, bool h) => h ? b.Margin.Across : b.Margin.Down;
	private static bool Clips(CUiBox b, bool h) => h ? b.ClipX : b.ClipY;
	private static bool Along(CUiBox b, bool h) => (b.Kind == EUiBoxKind.Row && h) || (b.Kind == EUiBoxKind.Column && !h);

	private static void SetWish(CUiBox b, bool h, double wish, double least)
	{
		if (h)
		{
			b.WishW = wish;
			b.LeastW = least;
		}
		else
		{
			b.WishH = wish;
			b.LeastH = least;
		}
	}

	private static void SetSize(CUiBox b, bool h, double size)
	{
		if (h)
		{
			b.W = size;
		}
		else
		{
			b.H = size;
		}
	}

	private static void SetFrom(CUiBox b, bool h, double from)
	{
		if (h)
		{
			b.FromX = from;
		}
		else
		{
			b.FromY = from;
		}
	}

	private static double Hold(double value, double least, double most) => Math.Max(least, Math.Min(value, most));

	/// <summary>Where a child stands across: its own word, or its parent's for its children.</summary>
	private static EUiAlign AlignAcross(CUiBox parent, CUiBox child, bool h) =>
		child.Self ?? (parent.Kind is EUiBoxKind.Stack or EUiBoxKind.Free && !h ? parent.Valign : parent.Align);

	/// <summary>One thing shared along a direction: a child, or a grid's track.</summary>
	private sealed class Item
	{
		public EUiLength Kind;
		public double Value;          // a fixed figure, a share's figure, or a fit's wish
		public double Least;
		public double Most = double.PositiveInfinity;
		public double Grow = 1;
		public double Margin;
		public double Size;
		public bool Frozen;
		public bool Yields;
	}

	/// <summary>The work of one run, and what a flow's lines and a grid's cells came to between the passes.</summary>
	private sealed class Pass
	{
		private readonly CUiLayoutOptions _options;
		private readonly Dictionary<CUiBox, List<List<CUiBox>>> _flowLines = new();
		private readonly Dictionary<CUiBox, List<(CUiBox Child, int Col, int Row)>> _cells = new();
		private readonly Dictionary<CUiBox, List<CUiTrack>> _rows = new();
		private readonly Dictionary<CUiBox, double> _textHeight = new();

		public Pass(CUiLayoutOptions options)
		{
			_options = options;
		}

		// ---- passes 1 and 4: leaves up ---------------------------------------------------------------------------

		public void Up(CUiBox box, bool h)
		{
			foreach (CUiBox child in box.Children)
			{
				Up(child, h);
			}
			(double cw, double cl) = Content(box, h);
			double pad = PadSum(box, h);
			CUiLength length = Len(box, h);
			switch (length.Kind)
			{
				case EUiLength.Fixed:
					double fixedSize = Hold(length.Value, Lo(box, h), Hi(box, h));
					SetWish(box, h, fixedSize, fixedSize);
					break;
				case EUiLength.Fill:
					SetWish(box, h, Hold(0, Lo(box, h), Hi(box, h)), Hold(cl + pad, Lo(box, h), Hi(box, h)));
					break;
				case EUiLength.Percent:
				case EUiLength.Computed:
					SetWish(box, h, 0, 0);
					break;
				default:
					if (!h && box.HoldsItsFills)
					{
						box.NeededHeight = Math.Max(cw, cl) + pad;
					}
					SetWish(box, h, Hold((!h && box.HoldsItsFills ? Math.Max(cw, cl) : cw) + pad, Lo(box, h), Hi(box, h)), Hold(cl + pad, Lo(box, h), Hi(box, h)));
					break;
			}
		}

		/// <summary>What a box's content wishes and needs at least along an axis, its pad not counted.</summary>
		private (double Wish, double Least) Content(CUiBox box, bool h)
		{
			bool clips = Clips(box, h);
			List<CUiBox> children = box.Children;
			switch (box.Kind)
			{
				case EUiBoxKind.Leaf:
					if (box.Text is not null)
					{
						if (!h)
						{
							double height = _textHeight.GetValueOrDefault(box);
							return (height, height);
						}
						double size = DrawSize(box.TextStyle);
						double wish = _options.Measure.Measure(box.Text, box.TextStyle, size, 0, EUiMeasureMode.Unbounded).Width;
						// What may be drawn smaller needs no more than its widest word does at its smallest.
						double smallest = box.TextStyle.Fit == EUiTextFit.Shrink ? Math.Min(size, Math.Max(box.TextStyle.Least, Floor)) : size;
						double least = _options.Measure.Measure(box.Text, box.TextStyle, smallest, 0, EUiMeasureMode.AtMost).Width;
						if (box.TextStyle.Columns is > 1 and var columns)
						{
							double gaps = box.TextStyle.ColumnGap * (columns - 1);
							return (wish * columns + gaps, Math.Min(least, wish) * columns + gaps);
						}
						return (wish, Math.Min(least, wish));
					}
					double own = (h ? box.IntrinsicWidth : box.IntrinsicHeight) ?? 0;
					// Told to fill, it gives way to less than its picture is large; and so does one that yields, to the least it says.
					return (own, Len(box, h).Kind == EUiLength.Fill || (box.Yields && Lo(box, h) > 0) ? 0 : own);
				case EUiBoxKind.Row:
				case EUiBoxKind.Column:
					if (children.Count == 0)
					{
						return (0, 0);
					}
					if (Along(box, h))
					{
						double gaps = box.Gap * (children.Count - 1);
						return (children.Sum(c => Wish(c, h) + MarginSum(c, h)) + gaps,
							clips ? 0 : children.Sum(c => Least(c, h) + MarginSum(c, h)) + gaps);
					}
					return (children.Max(c => Wish(c, h) + MarginSum(c, h)), clips ? 0 : children.Max(c => Least(c, h) + MarginSum(c, h)));
				case EUiBoxKind.Free:
					if (children.Count == 0)
					{
						return (0, 0);
					}
					foreach (CUiBox child in children)
					{
						// As far as is known now, for whatever beside it is measured from it.
						SetFrom(child, h, FreeStart(child, h) + MarginStart(child, h));
						SetSize(child, h, Len(child, h) is { Beside: true } beside ? Math.Max(0, beside.Of(0)) : Wish(child, h));
					}
					return (children.Max(c => FreeStart(c, h) + Wish(c, h) + MarginSum(c, h) - PastEnd(c, h)),
						clips ? 0 : children.Max(c => FreeStart(c, h) + FreeLeast(c, h) + MarginSum(c, h) - PastEnd(c, h)));
				case EUiBoxKind.Grid:
					return h ? GridColumnsUp(box) : GridRowsUp(box);
				case EUiBoxKind.Flow:
					if (children.Count == 0)
					{
						return (0, 0);
					}
					if (box.Down)
					{
						List<List<CUiBox>> columns = Down(box);
						double Along(Func<CUiBox, double> of) => h
							? columns.Sum(line => line.Max(of)) + box.LineGap * (columns.Count - 1)
							: columns.Max(line => line.Sum(of) + box.Gap * (line.Count - 1));
						return (Along(c => Wish(c, h) + MarginSum(c, h)), clips ? 0 : Along(c => Least(c, h) + MarginSum(c, h)));
					}
					if (h)
					{
						int per = box.PerLine > 0 ? box.PerLine : children.Count;
						double widest = children.Chunk(per).Max(line => line.Sum(c => Wish(c, true) + MarginSum(c, true)) + box.Gap * (line.Length - 1));
						return (widest, clips ? 0 : children.Max(c => Least(c, true) + MarginSum(c, true)));
					}
					List<List<CUiBox>> lines = _flowLines.GetValueOrDefault(box) ?? new List<List<CUiBox>> { children };
					double tall = lines.Sum(line => line.Max(c => Wish(c, false) + MarginSum(c, false))) + box.LineGap * (lines.Count - 1);
					return (tall, clips ? 0 : tall);
				default:
					if (children.Count == 0)
					{
						return (0, 0);
					}
					return (children.Max(c => Wish(c, h) + MarginSum(c, h)), clips ? 0 : children.Max(c => Least(c, h) + MarginSum(c, h)));
			}
		}

		/// <summary>
		/// The least a child of a <c>free</c> asks of it: pinned at both its ends it is stretched between them, whatever it is itself, and asks
		/// for no more than where its far end is pinned. It asked for its own width: a name of 206 in the interface files, pinned in a column
		/// that had 184 for it, pushed the column and the slider beside it out of the options' plate.
		/// </summary>
		private static double FreeLeast(CUiBox child, bool h) => (h ? child.Left : child.Top) is null || (h ? child.Right : child.Bottom) is not { } end ? Least(child, h)
			: end is { Kind: EUiLength.Fixed } pinned ? Math.Abs(pinned.Value) : 0;     // hung out past the edge: PastEnd takes that away again

		/// <summary>How far into a <c>free</c> a child starts along an axis, for what the <c>free</c> must hold.</summary>
		private static double FreeStart(CUiBox child, bool h)
		{
			if ((h ? child.Left : child.Top) is { Kind: EUiLength.Fixed } pinned)
			{
				return pinned.Value;
			}
			if ((h ? child.Left : child.Top) is { Beside: true } beside)
			{
				return Math.Max(0, beside.Of(0));
			}
			if (child.At is { } at && (h ? child.From is "upper_left" or "lower_left" : child.From is "upper_left" or "upper_right"))
			{
				return Math.Max(0, h ? at.X : at.Y);
			}
			if (child.Declared is { } declared)
			{
				return Math.Max(0, h ? declared.X : declared.Y);
			}
			return 0;
		}

		/// <summary>
		/// How far past a <c>free</c>'s far edge a child pinned at both edges is hung out on purpose, room the <c>free</c> need not
		/// have: a bar whose ends are never to be seen.
		/// </summary>
		private static double PastEnd(CUiBox child, bool h) =>
			(h ? child.Left : child.Top) is not null && (h ? child.Right : child.Bottom) is { Kind: EUiLength.Fixed, Value: < 0 } end ? -end.Value : 0;

		// ---- passes 2 and 5: root down ---------------------------------------------------------------------------

		public void Down(CUiBox box, bool h)
		{
			double inner = Math.Max(0, Size(box, h) - PadSum(box, h));
			switch (box.Kind)
			{
				case EUiBoxKind.Row when h:
				case EUiBoxKind.Column when !h:
					AlongDown(box, inner, h);
					break;
				case EUiBoxKind.Grid:
					GridDown(box, inner, h);
					break;
				case EUiBoxKind.Flow when box.Down:
					foreach (List<CUiBox> column in Down(box))
					{
						double wide = column.Max(c => Wish(c, true) + MarginSum(c, true));
						foreach (CUiBox child in column)
						{
							SetSize(child, h, Across(box, child, h ? wide : Wish(child, false) + MarginSum(child, false), h));
						}
					}
					break;
				case EUiBoxKind.Flow when !h:
					foreach (List<CUiBox> line in _flowLines.GetValueOrDefault(box) ?? new List<List<CUiBox>> { box.Children })
					{
						double lineHeight = line.Max(c => Wish(c, false) + MarginSum(c, false));
						foreach (CUiBox child in line)
						{
							SetSize(child, false, Across(box, child, lineHeight, false));
						}
					}
					break;
				case EUiBoxKind.Free:
					foreach (CUiBox child in box.Children)
					{
						SetSize(child, h, FreeSize(box, child, inner, h));
						SetFrom(child, h, FreePos(child, new CUiRect(0, 0, inner, inner), h));
					}
					break;
				default:
					foreach (CUiBox child in box.Children)
					{
						SetSize(child, h, Across(box, child, inner, h));
					}
					break;
			}
			if (box.Kind == EUiBoxKind.Flow && h && !box.Down)
			{
				_flowLines[box] = FlowLines(box, inner);
			}
			foreach (CUiBox child in box.Children)
			{
				Down(child, h);
			}
		}

		/// <summary>A child across its parent's direction: held to the inner size, never under its least; a <c>fill</c> takes it.</summary>
		private static double Across(CUiBox parent, CUiBox child, double inner, bool h)
		{
			double room = Math.Max(0, inner - MarginSum(child, h));
			CUiLength length = Len(child, h);
			switch (length.Kind)
			{
				case EUiLength.Fixed:
					return Hold(length.Value, Lo(child, h), Hi(child, h));
				case EUiLength.Percent:
				case EUiLength.Computed:
					return length.Of(inner);
				case EUiLength.Fill:
					return Math.Max(Least(child, h), Math.Min(room, Hi(child, h)));
				default:
					double wish = AlignAcross(parent, child, h) == EUiAlign.Stretch ? room : Math.Min(Wish(child, h), room);
					return Math.Max(Least(child, h), Math.Min(wish, Hi(child, h)));
			}
		}

		private void AlongDown(CUiBox box, double inner, bool h)
		{
			List<CUiBox> children = box.Children;
			if (children.Count == 0)
			{
				return;
			}
			double gaps = box.Gap * (children.Count - 1);
			List<Item> items = children.Select(child => ItemOf(child, h, inner - gaps)).ToList();
			bool overflows = Share(items, inner - gaps, Clips(box, h));
			box.Overflows |= overflows;
			for (int i = 0; i < children.Count; i++)
			{
				SetSize(children[i], h, items[i].Size);
				children[i].Starved |= items[i].Kind == EUiLength.Fill && items[i].Size <= Epsilon;
			}
		}

		private static Item ItemOf(CUiBox child, bool h, double shareBase)
		{
			CUiLength length = Len(child, h);
			var item = new Item
			{
				Kind = length.Kind == EUiLength.Computed ? EUiLength.Percent : length.Kind,
				Least = Least(child, h), Most = Hi(child, h), Grow = child.Grow, Margin = MarginSum(child, h), Yields = child.Yields,
			};
			item.Value = length.Kind switch
			{
				EUiLength.Fixed => Hold(length.Value, Lo(child, h), Hi(child, h)),
				EUiLength.Percent or EUiLength.Computed => length.Of(shareBase),
				EUiLength.Fit => Wish(child, h),
				_ => 0,
			};
			return item;
		}

		/// <summary>
		/// Room along a direction shared among items: fixed and shares as they are, fits at their wish, fills at their least;
		/// room to spare to the fills by the flexbox loop; too little taken from the widest first. True where, every item at
		/// its least, there is still too little.
		/// </summary>
		private static bool Share(List<Item> items, double room, bool clips)
		{
			foreach (Item item in items)
			{
				item.Size = item.Kind == EUiLength.Fill ? Hold(0, item.Least, item.Most) : item.Value;
			}
			double spare = room - items.Sum(item => item.Size + item.Margin);
			List<Item> fills = items.Where(item => item.Kind == EUiLength.Fill).ToList();
			if (spare > Epsilon && fills.Count > 0)
			{
				Flex(fills, room - items.Where(item => item.Kind != EUiLength.Fill).Sum(item => item.Size) - items.Sum(item => item.Margin));
				return false;
			}
			if (spare < -Epsilon)
			{
				if (clips)
				{
					return false;                           // what clips or scrolls is meant to be larger than it
				}
				List<Item> loose = items.Where(item => item.Kind is EUiLength.Fit or EUiLength.Fill).ToList();
				double still = spare;
				if (loose.Any(item => item.Yields))
				{
					still = ShrinkWidest(loose.Where(item => item.Yields).ToList(), still);     // those that say so first (`yields`)
				}
				return ShrinkWidest(loose, still) < -Epsilon;
			}
			return false;
		}

		/// <summary>
		/// CSS Flexbox's resolving of flexible lengths (section 9.7), growing: each starts at a base of nought, unfrozen; the
		/// room left is shared among the unfrozen by grow - only that fraction of it where their grows add up to less than one -
		/// each then held to its least and most; the sign of the adjustments' sum freezes one kind, those raised to their
		/// least, or those cut to their most, or all where it is nought.
		/// </summary>
		private static void Flex(List<Item> fills, double free)
		{
			foreach (Item item in fills)
			{
				item.Frozen = item.Grow <= 0;
				item.Size = item.Frozen ? Hold(0, item.Least, item.Most) : 0;
			}
			double initial = free - fills.Where(item => item.Frozen).Sum(item => item.Size);
			while (fills.Any(item => !item.Frozen))
			{
				List<Item> open = fills.Where(item => !item.Frozen).ToList();
				double remaining = free - fills.Where(item => item.Frozen).Sum(item => item.Size);
				double grows = open.Sum(item => item.Grow);
				if (grows < 1 && Math.Abs(initial * grows) < Math.Abs(remaining))
				{
					remaining = initial * grows;
				}
				double total = 0;
				var violation = new Dictionary<Item, double>();
				foreach (Item item in open)
				{
					double target = remaining * item.Grow / grows;
					double held = Hold(target, item.Least, item.Most);
					violation[item] = held - target;
					total += held - target;
					item.Size = held;
				}
				foreach (Item item in open)
				{
					if (Math.Abs(total) < Epsilon || (total > 0 && violation[item] > Epsilon) || (total < 0 && violation[item] < -Epsilon))
					{
						item.Frozen = true;
					}
				}
			}
		}

		/// <summary>Too little room: the widest brought down first, to the next widest, never under their least. What is still short.</summary>
		private static double ShrinkWidest(List<Item> items, double shortfall)
		{
			var resizable = items.Where(item => item.Size > item.Least + Epsilon).ToList();
			while (shortfall < -Epsilon && resizable.Count > 0)
			{
				double largest = resizable.Max(item => item.Size);
				List<Item> widest = resizable.Where(item => Math.Abs(item.Size - largest) < Epsilon).ToList();
				double next = resizable.Where(item => item.Size < largest - Epsilon).Select(item => item.Size).DefaultIfEmpty(double.NegativeInfinity).Max();
				double step = Math.Max(next - largest, shortfall / widest.Count);
				foreach (Item item in widest)
				{
					double before = item.Size;
					item.Size = Math.Max(item.Least, item.Size + step);
					if (item.Size <= item.Least + Epsilon)
					{
						resizable.Remove(item);
					}
					shortfall -= item.Size - before;
				}
			}
			return shortfall;
		}

		private static double FreeSize(CUiBox free, CUiBox child, double inner, bool h)
		{
			CUiLength? start = h ? child.Left : child.Top;
			CUiLength? end = h ? child.Right : child.Bottom;
			if (start is { } s && end is { } e)
			{
				return Math.Max(0, inner - s.Of(inner) - e.Of(inner) - MarginSum(child, h));
			}
			if (Len(child, h).Kind == EUiLength.Fit && child.Declared is { } declared && child.At is null && start is null && end is null)
			{
				return h ? declared.W : declared.H;
			}
			return Across(free, child, inner, h);
		}

		/// <summary>A flow's columns, where it goes down: so many a column as it says, and one where it says none.</summary>
		private static List<List<CUiBox>> Down(CUiBox flow) =>
			flow.Children.Chunk(flow.PerLine > 0 ? flow.PerLine : Math.Max(1, flow.Children.Count)).Select(line => line.ToList()).ToList();

		private static List<List<CUiBox>> FlowLines(CUiBox flow, double inner)
		{
			var lines = new List<List<CUiBox>>();
			var line = new List<CUiBox>();
			double used = 0;
			foreach (CUiBox child in flow.Children)
			{
				double outer = child.W + MarginSum(child, true);
				bool full = flow.PerLine > 0 ? line.Count >= flow.PerLine : line.Count > 0 && used + flow.Gap + outer > inner + Epsilon;
				if (full)
				{
					lines.Add(line);
					line = new List<CUiBox>();
					used = 0;
				}
				used += (line.Count > 0 ? flow.Gap : 0) + outer;
				line.Add(child);
			}
			if (line.Count > 0)
			{
				lines.Add(line);
			}
			return lines;
		}

		// ---- grids -----------------------------------------------------------------------------------------------

		private List<(CUiBox Child, int Col, int Row)> Cells(CUiBox grid)
		{
			if (_cells.TryGetValue(grid, out var known))
			{
				return known;
			}
			List<CUiTrack> columns = Columns(grid);
			var cells = new List<(CUiBox, int, int)>();
			int col = 0, row = 0;
			foreach (CUiBox child in grid.Children)
			{
				int span = Math.Clamp(child.Span, 1, columns.Count);
				int wanted = child.Col.Length > 0 ? columns.FindIndex(track => track.Name.Equals(child.Col, StringComparison.OrdinalIgnoreCase)) : -1;
				if (wanted >= 0)
				{
					if (wanted < col)
					{
						row++;
					}
					col = wanted;
				}
				if (col + span > columns.Count)
				{
					row++;
					col = 0;
				}
				cells.Add((child, col, row));
				col += span;
			}
			_cells[grid] = cells;
			return cells;
		}

		private static List<CUiTrack> Columns(CUiBox grid)
		{
			if (grid.Columns is null || grid.Columns.Count == 0)
			{
				grid.Columns = new List<CUiTrack> { new(CUiLength.Fill) };
			}
			return grid.Columns;
		}

		private (double, double) GridColumnsUp(CUiBox grid)
		{
			List<CUiTrack> columns = Columns(grid);
			var cells = Cells(grid);
			double wish = 0, least = 0;
			for (int i = 0; i < columns.Count; i++)
			{
				(double w, double l) = TrackUp(columns[i], cells.Where(cell => cell.Col == i && cell.Child.Span <= 1).Select(cell => cell.Child), true);
				wish += w;
				least += l;
			}
			double gaps = grid.Gap * (columns.Count - 1);
			return (wish + gaps, Clips(grid, true) ? 0 : least + gaps);
		}

		private (double, double) GridRowsUp(CUiBox grid)
		{
			var cells = Cells(grid);
			int count = cells.Count == 0 ? 0 : cells.Max(cell => cell.Row) + 1;
			List<CUiTrack> rows = grid.Rows is { Count: > 0 } given
				? Enumerable.Range(0, count).Select(i => given[Math.Min(i, given.Count - 1)] with { }).ToList()
				: Enumerable.Range(0, count).Select(_ => new CUiTrack(CUiLength.Fit)).ToList();
			_rows[grid] = rows;
			double wish = 0, least = 0;
			for (int i = 0; i < rows.Count; i++)
			{
				(double w, double l) = TrackUp(rows[i], cells.Where(cell => cell.Row == i).Select(cell => cell.Child), false);
				wish += w;
				least += l;
			}
			double gaps = grid.Gap * Math.Max(0, rows.Count - 1);
			return (wish + gaps, Clips(grid, false) ? 0 : least + gaps);
		}

		/// <summary>A track's wish and least: fixed its figure; fit its widest child's; fill nought and its widest child's least.</summary>
		private static (double, double) TrackUp(CUiTrack track, IEnumerable<CUiBox> children, bool h)
		{
			List<CUiBox> list = children.ToList();
			double wish = list.Count == 0 ? 0 : list.Max(c => Wish(c, h) + MarginSum(c, h));
			double least = list.Count == 0 ? 0 : list.Max(c => Least(c, h) + MarginSum(c, h));
			least = Math.Max(least, track.Least);
			return track.Length.Kind switch
			{
				EUiLength.Fixed => (track.Length.Value, track.Length.Value),
				EUiLength.Fill => (0, least),
				EUiLength.Percent or EUiLength.Computed => (0, 0),
				_ => (Hold(wish, track.Least, track.Most), least),
			};
		}

		private void GridDown(CUiBox grid, double inner, bool h)
		{
			var cells = Cells(grid);
			List<CUiTrack> tracks = h ? Columns(grid) : _rows.GetValueOrDefault(grid) ?? new List<CUiTrack>();
			if (tracks.Count == 0)
			{
				return;
			}
			double gaps = grid.Gap * (tracks.Count - 1);
			var items = new List<Item>();
			for (int i = 0; i < tracks.Count; i++)
			{
				CUiTrack track = tracks[i];
				(double wish, double least) = TrackUp(track, cells.Where(cell => (h ? cell.Col : cell.Row) == i && (!h || cell.Child.Span <= 1))
					.Select(cell => cell.Child), h);
				items.Add(new Item
				{
					Kind = track.Length.Kind == EUiLength.Computed ? EUiLength.Percent : track.Length.Kind,
					Value = track.Length.Kind switch
					{
						EUiLength.Fixed => track.Length.Value,
						EUiLength.Percent or EUiLength.Computed => track.Length.Of(inner - gaps),
						_ => wish,
					},
					Least = least, Most = track.Most, Grow = track.Grow,
				});
			}
			grid.Overflows |= Share(items, inner - gaps, Clips(grid, h));
			double at = 0;
			for (int i = 0; i < tracks.Count; i++)
			{
				tracks[i].Size = items[i].Size;
				tracks[i].Start = at;
				at += items[i].Size + grid.Gap;
			}
			foreach ((CUiBox child, int col, int row) in cells)
			{
				double cell = h
					? Enumerable.Range(col, Math.Min(child.Span, tracks.Count - col)).Sum(i => tracks[i].Size) + grid.Gap * (Math.Min(child.Span, tracks.Count - col) - 1)
					: tracks[row].Size;
				SetSize(child, h, Across(grid, child, cell, h));
			}
		}

		// ---- pass 3: words -----------------------------------------------------------------------------------------

		/// <summary>The size a text is drawn at before any shrink: its own, or the least size in the screen's pixels where its own comes out under it.</summary>
		private double DrawSize(CUiTextStyle style) => Math.Max(style.Size, Floor);

		private double Floor => _options.LeastText / Math.Max(_options.Scale, Epsilon);

		public void Wrap(CUiBox box)
		{
			foreach (CUiBox child in box.Children)
			{
				Wrap(child);
			}
			if (box.Text is null)
			{
				return;
			}
			IUiTextMeasure measure = _options.Measure;
			CUiTextStyle style = box.TextStyle;
			box.TextRoom = Math.Max(0, box.W - box.Pad.Across);
			double room = style.ColumnWidth(box.TextRoom);
			bool raised = style.Size < Floor - Epsilon;
			double size = DrawSize(style);
			box.TextCut = false;
			box.Wrapped = false;
			CUiTextSize OneLine(double at) => measure.Measure(box.Text, style, at, 0, EUiMeasureMode.Unbounded);
			bool Fits(double at) => OneLine(at).Width <= room + Epsilon;
			CUiTextSize result;
			switch (style.Fit)
			{
				case EUiTextFit.Shrink:
				{
					double least = Math.Max(style.Least, Floor);
					// Given several lines it shrinks no further than it must to be on so many, broken by words.
					int onto = style.Lines ?? 1;
					CUiTextSize Broken(double at) => measure.Measure(box.Text, style, at, room, EUiMeasureMode.AtMost);
					bool FitsOnto(double at) => Fits(at) || (onto > 1 && Broken(at) is var broken && broken.Lines <= onto && broken.Width <= room + Epsilon);
					while (size > least + Epsilon && !FitsOnto(size))
					{
						size = Math.Max(least, size - style.Step);
					}
					if (onto > 1 && !Fits(size))
					{
						result = Broken(size);              // more lines still are cut to so many, below
						break;
					}
					if (Fits(size))
					{
						result = OneLine(size);
					}
					else if (least <= Floor + Epsilon)
					{
						result = measure.Measure(box.Text, style, size, room, EUiMeasureMode.AtMost);
						box.Wrapped = true;
					}
					else
					{
						result = OneLine(size) with { Width = room };
						box.TextCut = true;
					}
					break;
				}
				case EUiTextFit.Ellipsis:
				case EUiTextFit.Clip:
				case EUiTextFit.Overflow:
					if (Fits(size))
					{
						result = OneLine(size);
					}
					else if (raised && style.Fit != EUiTextFit.Overflow)
					{
						result = measure.Measure(box.Text, style, size, room, EUiMeasureMode.AtMost);
						box.Wrapped = true;
					}
					else
					{
						result = OneLine(size);
						box.TextCut = style.Fit != EUiTextFit.Overflow;
						if (box.TextCut)
						{
							result = result with { Width = room };     // cut to its room
						}
						box.Overflows |= style.Fit == EUiTextFit.Overflow;
					}
					break;
				default:
					result = measure.Measure(box.Text, style, size, room, EUiMeasureMode.AtMost);
					// Wrapped for the floor: more lines than its own size wraps to in the same room, not more than one.
					box.Wrapped = raised && result.Lines > measure.Measure(box.Text, style, style.Size, room, EUiMeasureMode.AtMost).Lines;
					break;
			}
			int lines = result.Lines;
			double height = result.Height;
			if (style.Columns > 1 && lines > 0)
			{
				// Its lines side by side: as high as its deepest column.
				int shown = Math.Min(lines, style.Most ?? lines);
				box.TextCut |= shown < lines;
				height = height / lines * style.Deep(shown);
				lines = shown;
			}
			else if (style.Lines is { } most && lines > most)
			{
				height = height / lines * most;
				lines = most;
				box.TextCut = true;
			}
			box.TextSize = size;
			box.Lines = lines;
			box.TextWidth = result.Width;
			box.TextHeight = height;
			_textHeight[box] = height;
		}

		// ---- pass 6: positions ----------------------------------------------------------------------------------

		public void Place(CUiBox box, double x, double y)
		{
			box.Exact = new CUiRect(x, y, box.W, box.H);
			CUiRect inner = box.Exact.Inside(box.Stripped ? box.Pad with { Right = box.Pad.Right + box.Strip } : box.Pad);
			switch (box.Kind)
			{
				case EUiBoxKind.Row:
				case EUiBoxKind.Column:
					PlaceLine(box, inner, box.Kind == EUiBoxKind.Row, box.Reverse ? Enumerable.Reverse(box.Children).ToList() : box.Children);
					break;
				case EUiBoxKind.Free:
					foreach (CUiBox child in box.Children)
					{
						Place(child, FreePos(child, inner, true), FreePos(child, inner, false));
					}
					break;
				case EUiBoxKind.Grid:
					PlaceGrid(box, inner);
					break;
				case EUiBoxKind.Flow:
					PlaceFlow(box, inner);
					break;
				default:
					foreach (CUiBox child in box.Children)
					{
						Place(child, AcrossPos(box, child, inner.X, inner.W, true), AcrossPos(box, child, inner.Y, inner.H, false));
					}
					break;
			}
		}

		private static double AcrossPos(CUiBox parent, CUiBox child, double start, double room, bool h)
		{
			double space = room - Size(child, h) - MarginSum(child, h);
			if (space < 0)
			{
				return start + MarginStart(child, h);       // what overflows runs off the end
			}
			return AlignAcross(parent, child, h) switch
			{
				EUiAlign.Centre => start + space / 2 + MarginStart(child, h),
				EUiAlign.End => start + space + MarginStart(child, h),
				_ => start + MarginStart(child, h),
			};
		}

		private void PlaceLine(CUiBox box, CUiRect inner, bool h, List<CUiBox> children)
		{
			if (children.Count == 0)
			{
				return;
			}
			double room = h ? inner.W : inner.H;
			double content = children.Sum(c => Size(c, h) + MarginSum(c, h)) + box.Gap * (children.Count - 1);
			double free = room - content;
			double lead = 0, between = 0;
			if (free > Epsilon)
			{
				switch (box.Justify)
				{
					case EUiJustify.Centre:
						lead = free / 2;
						break;
					case EUiJustify.End:
						lead = free;
						break;
					case EUiJustify.Between when children.Count > 1:
						between = free / (children.Count - 1);
						break;
				}
			}
			double cursor = (h ? inner.X : inner.Y) + lead;
			foreach (CUiBox child in children)
			{
				double along = cursor + MarginStart(child, h);
				double across = h ? AcrossPos(box, child, inner.Y, inner.H, false) : AcrossPos(box, child, inner.X, inner.W, true);
				Place(child, h ? along : across, h ? across : along);
				cursor = along + Size(child, h) + (h ? child.Margin.Right : child.Margin.Bottom) + box.Gap + between;
			}
		}

		private static double FreePos(CUiBox child, CUiRect inner, bool h)
		{
			double start = h ? inner.X : inner.Y;
			double room = h ? inner.W : inner.H;
			CUiLength? first = h ? child.Left : child.Top;
			CUiLength? last = h ? child.Right : child.Bottom;
			if (first is { } pinned)
			{
				return start + pinned.Of(room) + MarginStart(child, h);
			}
			if (last is { } end)
			{
				return start + room - end.Of(room) - Size(child, h) - (h ? child.Margin.Right : child.Margin.Bottom);
			}
			if (child.At is { } at)
			{
				double point = child.From switch
				{
					"upper_right" or "lower_right" when h => room,
					"centre_up" or "centre_down" or "centre" when h => room / 2,
					"lower_left" or "lower_right" or "centre_down" when !h => room,
					"centre" when !h => room / 2,
					_ => 0,
				};
				return start + point + (h ? at.X : at.Y);
			}
			if (child.Declared is { } declared)
			{
				return start + (h ? declared.X : declared.Y);
			}
			return start + MarginStart(child, h);
		}

		private void PlaceGrid(CUiBox grid, CUiRect inner)
		{
			List<CUiTrack> columns = Columns(grid);
			List<CUiTrack> rows = _rows.GetValueOrDefault(grid) ?? new List<CUiTrack>();
			foreach ((CUiBox child, int col, int row) in Cells(grid))
			{
				int span = Math.Min(child.Span, columns.Count - col);
				double width = Enumerable.Range(col, span).Sum(i => columns[i].Size) + grid.Gap * (span - 1);
				double height = row < rows.Count ? rows[row].Size : child.H;
				EUiAlign across = child.Self ?? columns[col].Align;
				double spaceX = width - child.W - child.Margin.Across;
				double x = inner.X + columns[col].Start + child.Margin.Left + (spaceX < 0 ? 0 : across switch
				{
					EUiAlign.Centre => spaceX / 2,
					EUiAlign.End => spaceX,
					_ => 0,
				});
				double y = AcrossPos(grid, child, inner.Y + (row < rows.Count ? rows[row].Start : 0), height, false);
				Place(child, x, y);
			}
		}

		private void PlaceFlow(CUiBox flow, CUiRect inner)
		{
			if (flow.Down)
			{
				double left = flow.Reverse ? inner.Right : inner.X;
				foreach (List<CUiBox> column in Down(flow))
				{
					double wide = column.Max(c => c.W + c.Margin.Across);
					left -= flow.Reverse ? wide : 0;
					double y = inner.Y;
					foreach (CUiBox child in column)
					{
						Place(child, AcrossPos(flow, child, left, wide, true), y + child.Margin.Top);
						y += child.H + child.Margin.Down + flow.Gap;
					}
					left += flow.Reverse ? -flow.LineGap : wide + flow.LineGap;
				}
				return;
			}
			double top = inner.Y;
			foreach (List<CUiBox> line in _flowLines.GetValueOrDefault(flow) ?? new List<List<CUiBox>>())
			{
				double lineHeight = line.Max(c => c.H + c.Margin.Down);
				double x = inner.X;
				foreach (CUiBox child in line)
				{
					Place(child, x + child.Margin.Left, AcrossPos(flow, child, top, lineHeight, false));
					x += child.W + child.Margin.Across + flow.Gap;
				}
				top += lineHeight + flow.LineGap;
			}
		}

		// ---- edges on pixels ------------------------------------------------------------------------------------

		/// <summary>
		/// Every edge rounded by its node's <c>snap</c>: on the screen's pixels (the scale from canvas units to pixels, a half
		/// going up, within a ten-thousandth of a whole pixel that pixel), on whole units, or not at all. A node's place and
		/// size both come from its rounded absolute edges. A text's box is never rounded smaller: its start down, its end
		/// up. A node of <c>snap = none</c> between snapped neighbours takes their rounded edges where it meets them.
		/// </summary>
		public void Snap(CUiBox box)
		{
			CUiRect exact = box.Exact;
			if (box.Snap == EUiSnap.None)
			{
				box.Rect = exact;
			}
			else
			{
				double k = box.Snap == EUiSnap.Pixel ? _options.Scale : 1;
				bool text = box.Text is not null;
				box.Rect = CUiRect.FromEdges(
					Edge(exact.Left, k, text ? -1 : 0), Edge(exact.Top, k, text ? -1 : 0),
					Edge(exact.Right, k, text ? 1 : 0), Edge(exact.Bottom, k, text ? 1 : 0));
			}
			foreach (CUiBox child in box.Children)
			{
				Snap(child);
			}
			if (box.Kind is EUiBoxKind.Row or EUiBoxKind.Column)
			{
				Neighbours(box.Children, box.Kind == EUiBoxKind.Row);
			}
		}

		/// <param name="way">Below nought rounded down, above nought up, nought to the nearest, a half going up.</param>
		private static double Edge(double value, double scale, int way)
		{
			double pixels = value * scale;
			double nearest = Math.Floor(pixels + 0.5);
			if (Math.Abs(pixels - nearest) < 1e-4)
			{
				return nearest / scale;
			}
			return (way < 0 ? Math.Floor(pixels) : way > 0 ? Math.Ceiling(pixels) : nearest) / scale;
		}

		private static void Neighbours(List<CUiBox> children, bool h)
		{
			List<CUiBox> laid = children.OrderBy(c => h ? c.Exact.X : c.Exact.Y).ToList();
			for (int i = 0; i < laid.Count; i++)
			{
				CUiBox child = laid[i];
				if (child.Snap != EUiSnap.None)
				{
					continue;
				}
				CUiRect rect = child.Rect;
				double start = h ? rect.Left : rect.Top, end = h ? rect.Right : rect.Bottom;
				if (i > 0 && laid[i - 1].Snap != EUiSnap.None
					&& Math.Abs((h ? laid[i - 1].Exact.Right : laid[i - 1].Exact.Bottom) - start) < 1e-6)
				{
					start = h ? laid[i - 1].Rect.Right : laid[i - 1].Rect.Bottom;
				}
				if (i + 1 < laid.Count && laid[i + 1].Snap != EUiSnap.None
					&& Math.Abs((h ? laid[i + 1].Exact.Left : laid[i + 1].Exact.Top) - end) < 1e-6)
				{
					end = h ? laid[i + 1].Rect.Left : laid[i + 1].Rect.Top;
				}
				child.Rect = h ? CUiRect.FromEdges(start, rect.Top, end, rect.Bottom) : CUiRect.FromEdges(rect.Left, start, rect.Right, end);
			}
		}
	}
}
