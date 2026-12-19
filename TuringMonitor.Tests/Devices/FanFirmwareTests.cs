using NuGet.Versioning;
using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class FanFirmwareTests
{
	[TestMethod]
	public void ReadsVersionLine()
	{
		Assert.AreEqual(new SemanticVersion(1, 2, 3), FanFirmware.TryParse("VERSION 1.2.3"));
	}

	[TestMethod]
	[DataRow("VERSION x")]
	[DataRow("VERSION 10")]
	[DataRow("VERSION ")]
	[DataRow("INFO firmware=10")]
	public void IgnoresOtherLines(string line)
	{
		Assert.IsNull(FanFirmware.TryParse(line));
	}

	[TestMethod]
	public void NewerReleasesOfTheSameMajorAreCompatible()
	{
		SemanticVersion required = FanFirmware.RequiredVersion;

		Assert.IsTrue(FanFirmware.IsCompatible(required));
		Assert.IsTrue(FanFirmware.IsCompatible(new SemanticVersion(required.Major, required.Minor + 1, 0)));
		Assert.IsFalse(FanFirmware.IsCompatible(new SemanticVersion(required.Major + 1, 0, 0)));
		Assert.IsFalse(FanFirmware.IsCompatible(FanFirmware.Unanswered));
	}
}
