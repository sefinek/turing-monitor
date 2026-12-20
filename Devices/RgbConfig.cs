using System.Globalization;
using System.Text.RegularExpressions;

namespace TuringMonitor.Devices;

// ARGB settings kept by the controller:
// "RGB mode=wave color=ff8800 color2=000000 speed=50 reverse=0 brightness=50 count=30".
public sealed partial record RgbConfig(string Mode, string Color, string Color2, int Speed, bool Reverse, int Brightness, int Count)
{
	public const string Request = "rgb";
	public const int MaxCount = 100;

	public static readonly string[] Modes =
	[
		"off", "static", "breathe", "rainbow", "temp", "cycle", "wave", "comet",
		"chase", "split", "twinkle", "fire", "heartbeat", "alternate"
	];

	public static RgbConfig? TryParse(string line)
	{
		Match match = Line().Match(line);
		return match.Success
			? new RgbConfig(match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value, Number(4),
				match.Groups[5].Value == "1", Number(6), Number(7))
			: null;

		int Number(int group)
		{
			return int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
		}
	}

	// Returns null when a color or the LED count is invalid.
	public static string? BuildCommand(string mode, string color, string color2, int speed, bool reverse, int brightness, string count)
	{
		string hex = color.Trim().TrimStart('#');
		string hex2 = color2.Trim().TrimStart('#');
		return Modes.Contains(mode) && Hex().IsMatch(hex) && Hex().IsMatch(hex2)
		       && int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out int leds) && leds is >= 1 and <= MaxCount
			? string.Create(CultureInfo.InvariantCulture, $"{Request} {mode} {hex} color2 {hex2} speed {Math.Clamp(speed, 1, 100)} reverse {(reverse ? 1 : 0)} brightness {Math.Clamp(brightness, 0, 100)} count {leds}")
			: null;
	}

	[GeneratedRegex(@"^RGB mode=([a-z]+) color=([0-9a-f]{6}) color2=([0-9a-f]{6}) speed=(\d{1,3}) reverse=([01]) brightness=(\d{1,3}) count=(\d{1,3})\z")]
	private static partial Regex Line();

	[GeneratedRegex(@"^[0-9A-Fa-f]{6}\z")]
	private static partial Regex Hex();
}
