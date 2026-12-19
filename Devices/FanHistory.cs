using System.Globalization;

namespace TuringMonitor.Devices;

public sealed record FanSample(DateTimeOffset Time, int? CpuTemp, int? GpuTemp, int PwmPercent, IReadOnlyList<int> Rpm);

// Rows of the controller history: "LOG 1766168000,67,42,58,600,780,930".
public static class FanHistory
{
	public const string Prefix = "LOG ";
	// Rows of a replaced request can still be on the way, so the list starts over here.
	public const string Begin = "LOG BEGIN";
	public const string End = "LOG END";
	public const int FanCount = 3;
	public const string CsvHeader = "time,cpu_c,gpu_c,pwm_percent,fan1_rpm,fan2_rpm,fan3_rpm";

	private const int FieldCount = 4 + FanCount;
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
		var values = new int?[FieldCount - 1];
		for (int i = 1; i < fields.Length; i++)
		{
			// -1 marks an unknown temperature.
			if (i <= 2 && fields[i] == "-1")
				continue;
			if (!int.TryParse(fields[i], NumberStyles.None, CultureInfo.InvariantCulture, out int value))
				return null;
			values[i - 1] = value;
		}

		return new FanSample(time, values[0], values[1], values[2]!.Value,
			values[3..].Select(v => v!.Value).ToArray());
	}

	public static string ToCsv(FanSample sample, TimeZoneInfo zone)
	{
		string time = TimeZoneInfo.ConvertTime(sample.Time, zone).ToString(ControllerTimeFormat, CultureInfo.InvariantCulture);
		return string.Create(CultureInfo.InvariantCulture,
			$"{time},{sample.CpuTemp},{sample.GpuTemp},{sample.PwmPercent},{string.Join(',', sample.Rpm)}");
	}
}
