using System.Globalization;

namespace TuringMonitor.Devices;

// Fully bright colors as "rrggbb", the LED brightness is a separate setting.
public static class RgbColor
{
	public const string Default = "0000ff";

	public static string FromHueSaturation(double hue, double saturation)
	{
		return string.Create(CultureInfo.InvariantCulture, $"{Channel(5):x2}{Channel(3):x2}{Channel(1):x2}");

		int Channel(int offset)
		{
			double k = (offset + hue / 60) % 6;
			return (int)Math.Round(255 * (1 - Math.Clamp(saturation, 0, 1) * Math.Clamp(Math.Min(k, 4 - k), 0, 1)));
		}
	}

	public static bool TryGetHueSaturation(string text, out double hue, out double saturation)
	{
		hue = saturation = 0;
		string hex = text.Trim().TrimStart('#');
		if (hex.Length != 6 || !int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int value))
			return false;

		int r = value >> 16, g = (value >> 8) & 0xff, b = value & 0xff;
		int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
		if (max == min)
			return true;

		double delta = max - min;
		double sector = max == r ? (g - b) / delta : max == g ? (b - r) / delta + 2 : (r - g) / delta + 4;
		hue = (sector * 60 + 360) % 360;
		saturation = delta / max;
		return true;
	}
}
