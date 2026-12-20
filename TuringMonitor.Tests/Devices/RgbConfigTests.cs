using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class RgbConfigTests
{
	[TestMethod]
	public void ReadsStateLine()
	{
		Assert.AreEqual(new RgbConfig("wave", "ff8800", "000000", 70, true, 40, 24),
			RgbConfig.TryParse("RGB mode=wave color=ff8800 color2=000000 speed=70 reverse=1 brightness=40 count=24"));
		Assert.IsNull(RgbConfig.TryParse("RGB mode=temp"));
	}

	[TestMethod]
	public void BuildsCommand()
	{
		Assert.AreEqual("rgb comet FF8800 color2 0000ff speed 100 reverse 1 brightness 100 count 30",
			RgbConfig.BuildCommand("comet", "#FF8800", "0000ff", 200, true, 120, "30"));
	}

	[TestMethod]
	[DataRow("static", "ff88", "000000", "30")]
	[DataRow("static", "ff8800", "00", "30")]
	[DataRow("static", "ff8800", "000000", "0")]
	[DataRow("static", "ff8800", "000000", "101")]
	[DataRow("party", "ff8800", "000000", "30")]
	public void RejectsInvalidValues(string mode, string color, string color2, string count)
	{
		Assert.IsNull(RgbConfig.BuildCommand(mode, color, color2, 50, false, 50, count));
	}
}
