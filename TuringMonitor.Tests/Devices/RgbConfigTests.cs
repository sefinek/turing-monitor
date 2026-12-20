using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class RgbConfigTests
{
	[TestMethod]
	public void ReadsStateLine()
	{
		Assert.AreEqual(new RgbConfig("wave", "ff8800", "000000", 70, 2, 40, 24, "0a1b2c3d"),
			RgbConfig.TryParse("RGB mode=wave color=ff8800 color2=000000 speed=70 direction=2 brightness=40 count=24 effect=0a1b2c3d"));
		Assert.IsNull(RgbConfig.TryParse("RGB mode=temp"));
	}

	[TestMethod]
	public void ReadsAndSendsTheColorOrder()
	{
		RgbConfig? config = RgbConfig.TryParse("RGB mode=rainbow color=0000ff color2=000000 speed=50 direction=0 brightness=50 count=8 effect=00000000 order=rgb");

		Assert.AreEqual("rgb", config?.Order);
		Assert.EndsWith(" count 8 order brg", RgbConfig.BuildCommand("rainbow", "0000ff", "000000", 50, 0, 50, "8", order: "brg")!);
	}

	[TestMethod]
	public void BuildsCommand()
	{
		Assert.AreEqual("rgb rainbow FF8800 color2 0000ff speed 100 direction 2 brightness 100 count 30",
			RgbConfig.BuildCommand("rainbow", "#FF8800", "0000ff", 200, 5, 120, "30"));
	}

	[TestMethod]
	public void SendsEffectWithItsSettings()
	{
		RgbEffect effect = RgbEffects.Comet;

		Assert.AreEqual($"rgb effect ff8800 color2 000000 speed 50 direction 0 brightness 50 count 30 steps {effect.Id} {effect.Steps}",
			RgbConfig.BuildCommand(RgbConfig.EffectMode, "ff8800", "000000", 50, 0, 50, "30", effect));
	}

	[TestMethod]
	[DataRow("rainbow", "ff88", "000000", "30")]
	[DataRow("rainbow", "ff8800", "00", "30")]
	[DataRow("rainbow", "ff8800", "000000", "0")]
	[DataRow("rainbow", "ff8800", "000000", "101")]
	[DataRow("party", "ff8800", "000000", "30")]
	public void RejectsInvalidValues(string mode, string color, string color2, string count)
	{
		Assert.IsNull(RgbConfig.BuildCommand(mode, color, color2, 50, 0, 50, count));
	}
}
