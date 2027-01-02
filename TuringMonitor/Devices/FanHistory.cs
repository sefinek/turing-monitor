using System.Globalization;

namespace TuringMonitor.Devices;

public sealed record FanSample(
	DateTimeOffset Time, int? CpuTemp, int? GpuTemp, int? PwmPercent, IReadOnlyList<int?> Rpm,
	int? ChipTemp, int? SignalDbm);

// Rows of the controller history: "LOG 1766168000,67,42,58,600,780,930,48,-56", -1 marks an unknown value.
public static class FanHistory
{
	public const string Prefix = "LOG ";
	// Rows of a replaced request can still be on the way, so the list starts over here.
	public const string Begin = "LOG BEGIN";
	public const string End = "LOG END";
	public const int FanCount = 3;
	public const string CsvHeader = "time,cpu_c,gpu_c,pwm_percent,fan1_rpm,fan2_rpm,fan3_rpm,chip_c,wifi_dbm";

	private const int FieldCount = 6 + FanCount;
	private const string ControllerTimeFormat = "yyyy-MM-dd HH:mm:ss";

	public static FanSample? TryParse(string line)
	{
		if (!line.StartsWith(Prefix, StringComparison.Ordinal))
			return null;

		string[] fields = line[Prefix.Length..].Split(',');
		if (fields.Length != FieldCount || !uint.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out uint unix))
			return null;

		return Create(DateTimeOffset.FromUnixTimeSeconds(unix), fields);
	}

	// Rows of the CSV file served by the controller over Wi-Fi, with UTC time.
	public static FanSample? TryParseCsv(string line)
	{
		string[] fields = line.Split(',');
		return fields.Length == FieldCount && DateTimeOffset.TryParseExact(fields[0], ControllerTimeFormat,
			CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset time)
			? Create(time, fields)
			: null;
	}

	private static FanSample? Create(DateTimeOffset time, string[] fields)
	{
		int?[] values = new int?[FieldCount - 1];
		for (int i = 1; i < fields.Length; i++)
		{
			if (fields[i] == "-1")
				continue;
			// Only the chip temperature and the signal in the last two columns can be negative.
			NumberStyles style = i >= FieldCount - 2 ? NumberStyles.AllowLeadingSign : NumberStyles.None;
			if (!int.TryParse(fields[i], style, CultureInfo.InvariantCulture, out int value))
				return null;
			values[i - 1] = value;
		}

		return new FanSample(time, values[0], values[1], values[2], values[3..(3 + FanCount)], values[^2], values[^1]);
	}

	public static string ToCsv(FanSample sample, TimeZoneInfo zone)
	{
		string time = TimeZoneInfo.ConvertTime(sample.Time, zone).ToString(ControllerTimeFormat, CultureInfo.InvariantCulture);
		return string.Create(CultureInfo.InvariantCulture,
			$"{time},{sample.CpuTemp},{sample.GpuTemp},{sample.PwmPercent},{string.Join(',', sample.Rpm)},{sample.ChipTemp},{sample.SignalDbm}");
	}
}
