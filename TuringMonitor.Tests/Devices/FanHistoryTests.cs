using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class FanHistoryTests
{
	[TestMethod]
	public void ReadsRowAndWritesCsvWithReadableTime()
	{
		FanSample? sample = FanHistory.TryParse("LOG 86410,67,42,58,600,780,930");

		Assert.IsNotNull(sample);
		Assert.AreEqual(58, sample.PwmPercent);
		Assert.AreEqual("1970-01-02 00:00:10,67,42,58,600,780,930", FanHistory.ToCsv(sample, TimeZoneInfo.Utc));
	}

	[TestMethod]
	public void ReadsControllerCsvRowAsUtc()
	{
		FanSample? sample = FanHistory.TryParseCsv("1970-01-02 00:00:10,-1,42,58,600,780,930");

		Assert.IsNotNull(sample);
		Assert.AreEqual(86410, sample.Time.ToUnixTimeSeconds());
		Assert.IsNull(sample.CpuTemp);
		Assert.AreEqual(42, sample.GpuTemp);
		Assert.IsNull(FanHistory.TryParseCsv("time_utc,cpu_c,gpu_c,pwm_percent,fan1_rpm,fan2_rpm,fan3_rpm"));
	}

	[TestMethod]
	public void LeavesUnknownTemperaturesEmpty()
	{
		FanSample? sample = FanHistory.TryParse("LOG 0,-1,-1,40,600,780,0");

		Assert.IsNotNull(sample);
		Assert.IsNull(sample.CpuTemp);
		Assert.AreEqual("1970-01-01 00:00:00,,,40,600,780,0", FanHistory.ToCsv(sample, TimeZoneInfo.Utc));
	}

	[TestMethod]
	[DataRow("LOG END 12")]
	[DataRow("LOG 86410,67,42,58,600,780")]
	[DataRow("LOG 86410,67,42,-1,600,780,930")]
	[DataRow("LOG x,67,42,58,600,780,930")]
	[DataRow("STATE mode=auto pwm=40 rpm=1")]
	public void RejectsOtherAndDamagedLines(string line)
	{
		Assert.IsNull(FanHistory.TryParse(line));
	}
}
