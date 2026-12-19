using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class FanStatusTests
{
	[TestMethod]
	public void ReadsPwmAndRpmFromStateLine()
	{
		FanStatus? status = FanStatus.TryParse("STATE mode=auto pwm=95 cpu=86 gpu=41 rpm=1050,1470,0");

		Assert.IsNotNull(status);
		Assert.AreEqual(95, status.PwmPercent);
		CollectionAssert.AreEqual(new[] { 1050, 1470, 0 }, status.Rpm.ToArray());
	}

	[TestMethod]
	[DataRow("")]
	[DataRow("OK: curve updated")]
	[DataRow("> status")]
	[DataRow("STATE mode=auto pwm=95 cpu=86 gpu=41")]
	[DataRow("STATE mode=auto cpu=86 gpu=41 rpm=1050,1470,1500")]
	[DataRow("STATE mode=auto pwm= rpm=1050")]
	[DataRow("STATE mode=auto pwm=-5 rpm=1050")]
	[DataRow("STATE mode=auto pwm=40 rpm=1050,,1500")]
	[DataRow("STATE mode=auto pwm=40 rpm=10x0")]
	[DataRow("u=41 rpm=1020,1500,1500")]
	public void RejectsOtherAndDamagedLines(string line)
	{
		Assert.IsNull(FanStatus.TryParse(line));
	}
}
