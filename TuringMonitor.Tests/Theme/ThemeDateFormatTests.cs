using System.Globalization;
using TuringMonitor.Theme;

namespace TuringMonitor.Tests.Theme;

[TestClass]
public sealed class ThemeDateFormatTests
{
	private static readonly DateTime Now = new(2023, 9, 6, 15, 36, 49, DateTimeKind.Unspecified);

	[TestMethod]
	[DataRow("en-US", "short", "3:36 PM")]
	[DataRow("en-US", "medium", "3:36:49 PM")]
	[DataRow("en-US", "", "3:36:49 PM")]
	[DataRow("pl-PL", "short", "15:36")]
	[DataRow("pl-PL", "medium", "15:36:49")]
	[DataRow("pl-PL", "h:mm a", "3:36 PM")]
	[DataRow("pl-PL", "H", "15")]
	public void FormatsTime(string culture, string format, string expected)
	{
		Assert.AreEqual(expected, ThemeDateFormat.FormatTime(Now, format, CultureInfo.GetCultureInfo(culture)));
	}

	[TestMethod]
	[DataRow("en-US", "short", "9/6/2023")]
	[DataRow("en-US", "medium", "Sep 6, 2023")]
	[DataRow("en-US", "", "Sep 6, 2023")]
	[DataRow("en-US", "long", "September 6, 2023")]
	[DataRow("en-US", "full", "Wednesday, September 6, 2023")]
	[DataRow("pl-PL", "medium", "6 wrz 2023")]
	[DataRow("pl-PL", "long", "6 września 2023")]
	[DataRow("pl-PL", "yyyy.MM.dd", "2023.09.06")]
	[DataRow("pl-PL", "d/M/y", "6/9/2023")]
	[DataRow("en-US", "EEE d 'day'", "Wed 6 day")]
	[DataRow("en-US", "EEEE", "Wednesday")]
	public void FormatsDate(string culture, string format, string expected)
	{
		Assert.AreEqual(expected, ThemeDateFormat.FormatDate(Now, format, CultureInfo.GetCultureInfo(culture)));
	}

	[TestMethod]
	public void UnfinishedCustomPatternFallsBack()
	{
		Assert.AreEqual("15:36:49", ThemeDateFormat.FormatTime(Now, "HH 'x", CultureInfo.InvariantCulture));
	}
}
