using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class FanStatsTests
{
	[TestMethod]
	public void ReadsAndWritesTheSelection()
	{
		Assert.AreEqual(FanStat.Cpu | FanStat.Wifi, FanStats.TryParse("STATS cpu wifi"));
		Assert.AreEqual(FanStat.None, FanStats.TryParse("STATS none"));
		Assert.IsNull(FanStats.TryParse("STATE mode=auto"));
		Assert.AreEqual("stats cpu wifi", FanStats.BuildCommand(FanStat.Cpu | FanStat.Wifi));
		Assert.AreEqual("stats none", FanStats.BuildCommand(FanStat.None));
	}
}
