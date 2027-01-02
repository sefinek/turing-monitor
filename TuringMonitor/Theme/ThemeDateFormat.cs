using System.Globalization;
using System.Text.RegularExpressions;
using TuringMonitor.Rendering;

namespace TuringMonitor.Theme;

public static partial class ThemeDateFormat
{
	private const char NarrowNoBreakSpace = '\u202f';

	public static string FormatTime(DateTime now, string format, CultureInfo culture)
	{
		string pattern = format switch
		{
			"short" => culture.DateTimeFormat.ShortTimePattern,
			"" or "medium" => culture.DateTimeFormat.LongTimePattern,
			"long" or "full" => culture.DateTimeFormat.LongTimePattern + " zzz",
			_ => FromUnicodePattern(format)
		};
		return DashboardRenderer.FormatTime(now, pattern, culture).Replace(NarrowNoBreakSpace, ' ');
	}

	public static string FormatDate(DateTime now, string format, CultureInfo culture)
	{
		string pattern = format switch
		{
			"short" => culture.DateTimeFormat.ShortDatePattern,
			"" or "medium" => WithoutWeekday(culture).Replace("MMMM", "MMM"),
			"long" => WithoutWeekday(culture),
			"full" => culture.DateTimeFormat.LongDatePattern,
			_ => FromUnicodePattern(format)
		};
		return DashboardRenderer.FormatDate(now, pattern, culture).Replace(NarrowNoBreakSpace, ' ');
	}

	private static string WithoutWeekday(CultureInfo culture)
	{
		return Weekday().Replace(culture.DateTimeFormat.LongDatePattern, " ").Trim();
	}

	private static string FromUnicodePattern(string format)
	{
		string pattern = UnicodeDifference().Replace(format, match => match.Value switch
		{
			"/" or ":" => $"'{match.Value}'",
			"a" => "tt",
			"y" => "yyyy",
			['E', ..] => match.Length > 3 ? "dddd" : "ddd",
			_ => match.Value
		});
		return pattern.Length == 1 ? "%" + pattern : pattern;
	}

	[GeneratedRegex(@"[\s,]*d{3,4}[\s,]*")]
	private static partial Regex Weekday();

	[GeneratedRegex("'[^']*'|E+|a|/|:|(?<!y)y(?!y)")]
	private static partial Regex UnicodeDifference();
}
