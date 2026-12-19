using System.Globalization;

namespace TuringMonitor.Devices;

public sealed record FanStatus(int PwmPercent, IReadOnlyList<int> Rpm)
{
	public static FanStatus? TryParse(string line)
	{
		if (!line.StartsWith("STATE ", StringComparison.Ordinal))
			return null;

		int? pwm = null;
		var rpm = new List<int>();

		foreach (string field in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
		{
			if (field.StartsWith("pwm=", StringComparison.Ordinal))
			{
				if (!TryParseNumber(field[4..], out int value))
					return null;
				pwm = value;
			}
			else if (field.StartsWith("rpm=", StringComparison.Ordinal))
			{
				foreach (string item in field[4..].Split(','))
				{
					if (!TryParseNumber(item, out int value))
						return null;
					rpm.Add(value);
				}
			}
		}

		return pwm is { } percent && rpm.Count > 0 ? new FanStatus(percent, rpm) : null;
	}

	private static bool TryParseNumber(string text, out int value)
	{
		return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
	}
}
