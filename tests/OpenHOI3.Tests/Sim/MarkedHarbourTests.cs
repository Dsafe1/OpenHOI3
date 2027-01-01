using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Map;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A harbour whose province touches two seas and opens onto one of them, as Rhodes does: that one marked never closes it, and
/// no way leads in by the other (<c>docs/mechanics/ownconvoys.md</c>, section 3).
/// </summary>
public class MarkedHarbourTests : COwnConvoyWorld
{
	public MarkedHarbourTests()
	{
		_state.Rules.CopyFrom(new CRules(Array.Empty<EFix>(), new[] { EChoice.OwnConvoys, EChoice.ConvoySeaMarks }));
		// Tsingtao's harbour opens onto the last sea, and its land touches the one before as well.
		Touch(_tsingtao, _seas[2]);
		Touch(_seas[2], _tsingtao);
	}

	private void Touch(int from, int to) => _state.Province(from).Edges =
		_state.Province(from).Edges.Append(new CProvinceEdge(to, EProvinceEdgeKind.Plain, 0, CFixedPoint.FromInt(10))).ToArray();

	private void Mark(ESeaMark mark, params int[] seas) => new CMarkSeasCommand(Ger, seas, mark).Execute(_state);

	private int Arrows() => CConvoyArrows.Of(_state, _germany, new List<CMapPosition>(), _state.MapWidth).Count;

	private CConvoy At(int place) => _germany.Convoys[place];

	[Theory]
	[InlineData("own")]
	[InlineData("supplies")]
	[InlineData("resources")]
	[InlineData("trade")]
	public void The_sea_a_harbour_opens_onto_closes_it_for_every_kind_at_once(string kind)
	{
		CConvoy convoy = kind is "resources" ? Make(_tsingtao, _kiel, supplies: false) : Make(_kiel, _tsingtao, kind is "own" or "supplies", own: kind == "own");
		convoy.IsTrade = kind == "trade";
		convoy.Transports = 2;
		Assert.DoesNotContain(_seas[3], convoy.Path);
		Assert.Equal(1, Arrows());
		Assert.Equal(new[] { convoy }, CSeaMarkLook.Of(_state, _germany, new[] { _seas[3] }).Stopped);
		int drawn = _germany.ConvoyChanges;

		Mark(ESeaMark.Never, _seas[3]);
		Assert.Empty(At(0).Path);
		Assert.Equal(0, Arrows());
		Assert.NotEqual(drawn, _germany.ConvoyChanges);
		CConvoyStop stop = CConvoyStop.Of(_state, CSupplyNetworks.Refresh(_state), At(0));
		Assert.Equal(EConvoyStop.Never, stop.Reason);
		Assert.Equal(new[] { _seas[3] }, stop.Provinces);

		Mark(ESeaMark.None, _seas[3]);
		Assert.NotEmpty(At(0).Path);
		Assert.Equal(1, Arrows());
	}

	[Fact]
	public void Only_avoided_it_may_be_entered_from_the_other_sea()
	{
		CConvoy own = Own(_kiel, _tsingtao);
		own.Transports = 2;
		own.Daily[OpenHOI3.Sim.Economy.EGoods.Supplies] = new CFixedPoint(1);
		Mark(ESeaMark.Avoid, _seas[3]);
		Assert.NotEmpty(own.Path);
		Assert.Equal(EConvoyStop.None, CConvoyStop.Of(_state, CSupplyNetworks.Refresh(_state), own).Reason);
	}
}
