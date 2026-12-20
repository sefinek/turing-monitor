using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class RgbColorTests
{
	[TestMethod]
	[DataRow("ff0000")]
	[DataRow("00ff00")]
	[DataRow("0000ff")]
	[DataRow("ff8000")]
	[DataRow("ff00ff")]
	[DataRow("ffffff")]
	public void KeepsBrightColors(string color)
	{
		Assert.IsTrue(RgbColor.TryGetHueSaturation(color, out double hue, out double saturation));
		Assert.AreEqual(color, RgbColor.FromHueSaturation(hue, saturation));
	}

	[TestMethod]
	[DataRow("")]
	[DataRow("ff00")]
	[DataRow("zzzzzz")]
	public void RejectsInvalidText(string color)
	{
		Assert.IsFalse(RgbColor.TryGetHueSaturation(color, out _, out _));
	}
}
