using System.Globalization;

namespace TuringMonitor.Devices;

public readonly record struct FanCurvePoint(int Temperature, int Percent);

// Stored and sent to the controller as "50:25 60:35 ...".
public static class FanCurve
{
	public const int PointCount = 5;
	public const int MaxTemperature = 100;
	public const string Default = "50:25 60:35 70:55 80:80 87:100";

	public static FanCurvePoint[] Parse(string text)
	{
		return TryParse(text) ?? TryParse(Default)!;
	}

	// The controller needs strictly increasing temperatures, so equal ones are pushed apart.
	public static string Format(IEnumerable<FanCurvePoint> points)
	{
		int previous = -1;
		var parts = new List<string>();
		foreach (FanCurvePoint point in points.OrderBy(p => p.Temperature).ThenBy(p => p.Percent))
		{
			previous = Math.Max(point.Temperature, previous + 1);
			parts.Add(string.Create(CultureInfo.InvariantCulture, $"{previous}:{Math.Clamp(point.Percent, 0, 100)}"));
		}

		return string.Join(' ', parts);
	}

	private static FanCurvePoint[]? TryParse(string text)
	{
		string[] parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length != PointCount)
			return null;

		var points = new FanCurvePoint[PointCount];
		for (int i = 0; i < parts.Length; i++)
		{
			string[] pair = parts[i].Split(':');
			if (pair.Length != 2
			    || !int.TryParse(pair[0], NumberStyles.None, CultureInfo.InvariantCulture, out int temperature)
			    || !int.TryParse(pair[1], NumberStyles.None, CultureInfo.InvariantCulture, out int percent)
			    || percent > 100
			    || (i > 0 && temperature <= points[i - 1].Temperature))
				return null;

			points[i] = new FanCurvePoint(temperature, percent);
		}

		return points;
	}
}
