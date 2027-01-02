using System.Globalization;
using System.Text.RegularExpressions;

namespace TuringMonitor.Devices;

// ARGB settings kept by the controller:
// "RGB mode=wave color=ff8800 color2=000000 speed=50 direction=0 brightness=50 count=30 effect=00000000".
public sealed partial record RgbConfig(
	string Mode, string Color, string Color2, int Speed, int Direction, int Brightness, int Count, string Effect,
	string? Order = null)
{
	// The order in which the LEDs expect the channels, the first one is the most common.
	public static readonly string[] Orders = ["grb", "rgb", "brg", "rbg", "gbr", "bgr"];

	public const string Request = "rgb";
	// The controller's answer to a command it does not understand.
	public const string Rejected = "ERROR: use rgb";
	public const int MaxCount = 100;
	// Plays the steps of the stored RgbEffect.
	public const string EffectMode = "effect";

	private static readonly string[] Modes = ["off", "rainbow", EffectMode];

	public static RgbConfig? TryParse(string line)
	{
		Match match = Line().Match(line);
		return match.Success
			? new RgbConfig(match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value, Number(4),
				Number(5), Number(6), Number(7), match.Groups[8].Value, match.Groups[9].Success ? match.Groups[9].Value : null)
			: null;

		int Number(int group)
		{
			return int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
		}
	}

	// Returns null when a color or the LED count is invalid. An effect is sent together with its settings.
	public static string? BuildCommand(string mode, string color, string color2, int speed, int direction, int brightness, string count,
		RgbEffect? effect = null, string? order = null)
	{
		string hex = color.Trim().TrimStart('#');
		string hex2 = color2.Trim().TrimStart('#');
		if (!Modes.Contains(mode) || !Hex().IsMatch(hex) || !Hex().IsMatch(hex2)
		    || !int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out int leds) || leds is < 1 or > MaxCount)
			return null;

		string command = string.Create(CultureInfo.InvariantCulture, $"{Request} {mode} {hex} color2 {hex2} speed {Math.Clamp(speed, 1, 100)} direction {Math.Clamp(direction, 0, 2)} brightness {Math.Clamp(brightness, 0, 100)} count {leds}");
		if (order is not null && Orders.Contains(order))
			command = $"{command} order {order}";
		return effect is null ? command : $"{command} steps {effect.Id} {effect.Steps}";
	}

	[GeneratedRegex(@"^RGB mode=([a-z]+) color=([0-9a-f]{6}) color2=([0-9a-f]{6}) speed=(\d{1,3}) direction=([012]) brightness=(\d{1,3}) count=(\d{1,3}) effect=([0-9a-f]{8})(?: order=([rgb]{3}))?\z")]
	private static partial Regex Line();

	[GeneratedRegex(@"^[0-9A-Fa-f]{6}\z")]
	private static partial Regex Hex();
}
