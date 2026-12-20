using System.Globalization;

namespace TuringMonitor.Devices;

// One step of an effect. Colors are "1" or "2" for the ones chosen by the user, "t" for the temperature, "h" for a hue
// changing over time, "p" for a spectrum around the fan, or "rrggbb".
// Shapes: solid, split, smooth, tail, dots, sparkle, flicker, fade, wipe, mirror, plasma, meteor. Lights: steady, swell, beat.
public sealed record RgbEffectStep(
	int Milliseconds,
	string Shape,
	string ColorA,
	string ColorB = "000000",
	string Light = "steady",
	int Parts = 1,
	int Turns = 0,
	int Blinks = 0)
{
	public override string ToString()
	{
		return string.Create(CultureInfo.InvariantCulture, $"{Milliseconds}:{Shape}:{Light}:{ColorA}:{ColorB}:{Parts}:{Turns}:{Blinks}");
	}
}

// An animation defined here and played by the controller, so new ones made of known parts need no new firmware.
public sealed class RgbEffect
{
	public const int MaxSteps = 16;

	public RgbEffect(params RgbEffectStep[] steps)
	{
		if (steps.Length is 0 or > MaxSteps)
			throw new ArgumentException($"An effect has 1 to {MaxSteps} steps.", nameof(steps));

		Timeline = steps;
		Steps = string.Join(',', steps.Select(s => s.ToString()));
		Duration = steps.Sum(s => s.Milliseconds);

		// FNV-1a: stable between runs, so the controller's report can be matched after a restart.
		uint hash = 2166136261;
		foreach (char c in Steps)
			hash = unchecked((hash ^ c) * 16777619);

		Id = hash.ToString("x8", CultureInfo.InvariantCulture);
	}

	public string Id { get; }

	public string Steps { get; }

	public IReadOnlyList<RgbEffectStep> Timeline { get; }

	public int Duration { get; }

	// Whether the LEDs of a fan can differ from each other.
	public bool Addressable => Timeline.Any(s => s.Shape is not ("solid" or "fade") || s.ColorA == "p");
}
