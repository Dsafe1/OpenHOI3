using System.Numerics;
using OpenHOI3.Interface.Screens;
using Xunit;

namespace OpenHOI3.Tests.Interface;

public class HudTiltTests
{
	[Fact]
	public void NoTiltLeavesAPointWhereItIs()
	{
		Vector2 at = CHudTilt.Forward(new Vector2(700f, -400f), 1080f, 0f, 0f, 0f);
		Assert.Equal(700f, at.X, 3);
		Assert.Equal(-400f, at.Y, 3);
	}

	[Fact]
	public void APitchBringsTheTopNearerAndTakesTheFootAway()
	{
		Vector2 top = CHudTilt.Forward(new Vector2(500f, -500f), 1080f, 0.1f, 0f, 0f);
		Vector2 foot = CHudTilt.Forward(new Vector2(500f, 500f), 1080f, 0.1f, 0f, 0f);
		Assert.True(top.X > 500f);
		Assert.True(foot.X < 500f);
	}
}
