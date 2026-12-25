using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>Which counter on the map is drawn over which, by where they stand (<c>docs/mechanics/mapunits.md</c>, section 15).</summary>
public class CounterOrderTests
{
	private const float Frame = 1f / 60f;
	private const float Half = 2.5f;
	private const float Reach = 2f * Half;
	private static readonly CCounterMotionLook Look = new(Move: 0.3f, Turn: 0.24f, Fade: 0.18f, Touch: 0.2f, Way: 160f);
	private static readonly CCounterType Near = new() { Name = "near", Scale = 2.5f };
	private static readonly CCounterType Far = new() { Name = "far", Scale = 3f, LevelScale = 0.2f };

	private static CMapCounter Counter(int unit, int size = 1, int listed = 0) => new()
	{
		Unit = new CUnit(EUnitKind.Division, new CCountryTag("ITA")) { Id = unit }, Colour = default, TypeKey = "", Size = size, Figures = "", Name = "",
		ListIndex = listed,
	};

	/// <summary>A stack of counters of those sizes, the top one first.</summary>
	private static CMapStack Stack(params int[] sizes)
	{
		var stack = new CMapStack(1, EMapStack.Standing);
		for (int listed = sizes.Length - 1; listed >= 0; listed--)
		{
			stack.Counters.Add(Counter(listed + 1, sizes[listed], listed));
		}
		return stack;
	}

	private static CCounterDepth At(float row, int province = 1, EMapStack stack = EMapStack.Standing, int part = 0) => new(row + Half, province, stack, part);

	[Fact]
	public void What_stands_farther_south_is_drawn_over_what_stands_north_of_it()
	{
		// The Alps north-west of Turin: the army to the north is made after the one south of it, and is of a later kind.
		var order = new List<CCounterDepth> { At(105f, 7, EMapStack.Standing), At(100f, 9, EMapStack.Moving), At(98f, 3, EMapStack.Air) };

		order.Sort();

		Assert.Equal(new[] { 3, 9, 7 }, order.Select(depth => depth.Province));
	}

	[Fact]
	public void The_stacks_of_one_province_keep_the_originals_order_and_level_ones_never_change()
	{
		var order = new List<CCounterDepth>
		{
			At(100f, 4, EMapStack.Air), At(100f, 2, EMapStack.Moving), At(100f, 4, EMapStack.Standing, 1), At(100f, 4, EMapStack.Standing), At(100f, 2, EMapStack.Standing),
		};
		List<CCounterDepth> other = Enumerable.Reverse(order).ToList();

		order.Sort();
		other.Sort();

		Assert.Equal(new[] { (2, EMapStack.Standing, 0), (2, EMapStack.Moving, 0), (4, EMapStack.Standing, 0), (4, EMapStack.Standing, 1), (4, EMapStack.Air, 0) },
			order.Select(depth => (depth.Province, depth.Stack, depth.Part)));
		Assert.Equal(order, other);                          // however they were found
	}

	[Fact]
	public void Only_a_sea_battles_sides_stand_by_themselves()
	{
		Assert.True(CCounterOrder.StandsApart(EMapStack.Attacking, sea: true));
		Assert.True(CCounterOrder.StandsApart(EMapStack.Defending, sea: true));
		Assert.False(CCounterOrder.StandsApart(EMapStack.Defending, sea: false));
		Assert.False(CCounterOrder.StandsApart(EMapStack.Moving, sea: true));
		Assert.False(CCounterOrder.StandsApart(EMapStack.Air, sea: true));
	}

	[Fact]
	public void A_stacks_foot_is_the_lowest_edge_drawn_of_it()
	{
		// All of a size: the bottom one's, whatever lies on it, and longer on the ground the farther the camera leans.
		Assert.Equal(2.5f, CCounterOrder.LowestEdge(Stack(4, 1, 1), 0, Near, 1f), 3);
		Assert.Equal(5f, CCounterOrder.LowestEdge(Stack(1), 0, Near, 1f, CCounterOrder.Stretch(System.MathF.PI / 3f)), 3);
		// A theatre's of 5.4 over two divisions of 3, two steps of the fan up from the place.
		Assert.Equal(5.4f - 0.6f, CCounterOrder.LowestEdge(Stack(5, 1, 1), 0, Far, 1f), 3);
		// The second of the list selected, the theatre is the bottom one.
		Assert.Equal(5.4f, CCounterOrder.LowestEdge(Stack(5, 1, 1), 1, Far, 1f), 3);
		// Of eight only six are drawn: a theatre at the bottom of all is not there to be seen.
		Assert.Equal(3f, CCounterOrder.LowestEdge(Stack(1, 1, 1, 1, 1, 1, 1, 5), 0, Far, 1f), 3);
		// The player's counter_scale at nought: all as a division.
		Assert.Equal(3f, CCounterOrder.LowestEdge(Stack(5, 1), 0, Far, 0f), 3);
	}

	[Fact]
	public void Only_a_top_counters_pointer_beside_it_lies_over_the_counters_nearer()
	{
		Assert.True(CCounterOrder.PointerOver(top: true, offset: 4.5f, half: 2.5f));
		Assert.False(CCounterOrder.PointerOver(top: false, offset: 4.5f, half: 2.5f));
		Assert.False(CCounterOrder.PointerOver(top: true, offset: 4.5f, half: 5.4f));    // a theatre's, far: on its own counter, under its figures
	}

	/// <summary>A counter sent from one province to the next, and which depth it has in each frame.</summary>
	private static List<CCounterDepth> Walk(Vector2 from, Vector2 to, CCounterDepth left, CCounterDepth stands)
	{
		var motion = new CCounterMotion(Look, 5616f);
		CMapCounter counter = Counter(1);
		CCounterGlide Draw(int province, Vector2 at)
		{
			motion.Begin();
			CCounterGlide drawn = motion.Take(counter, province, at, null, 0f, true);
			motion.End(_ => true, _ => null);
			return drawn;
		}
		motion.Looked(100, 1000);
		Draw(left.Province, from).Depth = left;
		motion.Looked(101, 1001);
		CCounterGlide glide = Draw(stands.Province, to);
		var depths = new List<CCounterDepth>();
		for (int frame = 0; frame < 30; frame++)
		{
			CCounterDepth depth = CCounterOrder.OnTheWay(glide, stands, Half, Reach);
			glide.Depth = depth;
			depths.Add(depth);
			motion.Step(Frame);
		}
		Assert.False(glide.Travels);
		return depths;
	}

	[Fact]
	public void A_counter_on_its_way_belongs_to_the_stack_it_leaves_then_to_nobody_then_to_the_one_it_reaches()
	{
		CCounterDepth left = At(100f, 1, EMapStack.Moving, 2), stands = At(80f, 2, EMapStack.Standing, 1);

		List<CCounterDepth> depths = Walk(new Vector2(50f, 100f), new Vector2(50f, 80f), left, stands);

		Assert.Equal(left, depths[0]);                       // on top of those it stood on, not behind them as it sets out
		Assert.Equal(stands, depths[^1]);
		List<CCounterDepth> between = depths.Where(depth => depth != left && depth != stands).ToList();
		Assert.NotEmpty(between);
		Assert.All(between, depth => Assert.InRange(depth.Foot, 80f + Half, 100f + Half));
		// Each once and in turn: never back to one it has left, and going north only ever farther.
		Assert.Equal(depths.OrderByDescending(depth => depth.Foot), depths);
	}

	[Fact]
	public void Two_counters_passing_change_places_once()
	{
		List<CCounterDepth> north = Walk(new Vector2(50f, 100f), new Vector2(50f, 80f), At(100f, 1), At(80f, 2));
		List<CCounterDepth> south = Walk(new Vector2(52f, 80f), new Vector2(52f, 100f), At(80f, 2, part: 1), At(100f, 1, part: 1));

		List<bool> over = north.Zip(south, (a, b) => a.CompareTo(b) > 0).ToList();

		Assert.True(over[0]);
		Assert.False(over[^1]);
		Assert.Equal(1, over.Zip(over.Skip(1)).Count(pair => pair.First != pair.Second));
	}

	[Fact]
	public void A_step_within_its_province_leaves_a_counter_in_its_stack()
	{
		CCounterDepth stands = At(100f, 1, EMapStack.Moving);

		List<CCounterDepth> depths = Walk(new Vector2(50f, 100f), new Vector2(52.5f, 99f), At(100f, 1), stands);

		Assert.All(depths, depth => Assert.Equal(stands, depth));
	}

	[Fact]
	public void A_counter_whose_unit_is_gone_fades_where_it_stood()
	{
		var motion = new CCounterMotion(Look, 5616f);
		motion.Looked(100, 1000);
		motion.Begin();
		CCounterGlide glide = motion.Take(Counter(1), 1, new Vector2(50f, 100f), null, 0f, true);
		motion.End(_ => true, _ => null);
		CCounterDepth stood = At(100f, 1, EMapStack.Defending, 3);
		glide.Depth = stood;
		motion.Looked(101, 1001);
		motion.Begin();
		motion.End(_ => true, _ => null);

		CCounterGlide going = Assert.Single(motion.Leaving);
		Assert.Equal(stood, CCounterOrder.OnTheWay(going, going.Depth!.Value, Half, Reach));
	}
}
