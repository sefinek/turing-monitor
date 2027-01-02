using System.Globalization;

namespace TuringMonitor.Devices;

// Mirrors effectColor() in rgb.ino, so the preview shows what the fans do. Change both together.
// A null effect is the rainbow built into the controller.
public sealed record RgbFrame(RgbEffect? Effect, int Color, int Color2, int Direction, int Count, int Temperature)
{
	private const int RainbowPeriod = 3600;
	// Even, so whatever alternates between cycles stays in order when the counter wraps.
	public const float CycleWrap = 1000f;

	private const int SpectrumLeds = 40;
	private const int ColdTemperature = 45;
	private const int HotTemperature = 85;

	public int Period => Effect?.Duration ?? RainbowPeriod;

	public static float Rate(int speed)
	{
		return MathF.Pow(2, (speed - 50) / 25f);
	}

	// The color of one LED as 0xRRGGBB, dimmed as far as the effect dims it.
	public int Led(int index, float cycle)
	{
		bool backward = Direction == 1 || (Direction == 2 && (int)cycle % 2 == 1);
		float position = (float)index / Count;
		if (Effect is null)
		{
			float phase = Fraction(cycle);
			float start = (float)index / Math.Max(Count, SpectrumLeds);
			return Hue((int)(Fraction(start + (backward ? phase : 1 - phase)) * 360) % 360);
		}

		IReadOnlyList<RgbEffectStep> steps = Effect.Timeline;
		float time = Fraction(cycle) * Effect.Duration;
		int current = 0;
		while (current + 1 < steps.Count && time >= steps[current].Milliseconds)
		{
			time -= steps[current].Milliseconds;
			current++;
		}

		RgbEffectStep step = steps[current];
		float progress = MathF.Min(time / step.Milliseconds, 1);
		int turns = backward ? -step.Turns : step.Turns;
		float place = Fraction(Fraction(position - turns * progress) * step.Parts);
		float hue = step.Shape != "solid" ? place
			: Fraction(((float)index / Math.Max(Count, SpectrumLeds) - turns * progress) * step.Parts);
		int first = StepColor(step.ColorA, hue, cycle);
		int second = StepColor(step.ColorB, hue, cycle);

		float scale = 1;
		if (step.Light == "swell")
			scale = Swell(progress) * Swell(progress);
		else if (step.Light == "beat")
			scale = Heartbeat(progress);

		if (step.Blinks > 0 && Fraction(progress * step.Blinks) >= 0.5f)
			scale = 0;

		int color;
		switch (step.Shape)
		{
			case "split":
				color = place < 0.5f ? first : second;
				break;
			case "smooth":
				color = Mix(first, second, Swell(place));
				break;
			case "tail":
			case "meteor":
			{
				float behind = turns >= 0 ? 1 - place : place;
				float tail = MathF.Max(0, 1 - behind / 0.6f);
				if (step.Shape == "meteor" && behind > 0.1f)
					tail *= 0.35f + 0.65f * Noise(index, (uint)(cycle * 24));
				color = Mix(second, first, tail * tail);
				break;
			}
			case "dots":
			{
				int parts = step.Parts;
				int offset = (int)MathF.Floor(turns * progress * parts);
				color = ((index - offset) % parts + parts) % parts == 0 ? first : second;
				break;
			}
			case "sparkle":
			{
				float local = cycle + Noise(index, 0);
				bool lit = Noise(index, (uint)local + 1) < 0.25f;
				color = Mix(second, first, lit ? Swell(Fraction(local)) : 0);
				break;
			}
			case "flicker":
			{
				uint whole = (uint)cycle;
				float heat = Noise(index, whole) * (1 - Fraction(cycle)) + Noise(index, whole + 1) * Fraction(cycle);
				scale *= 0.25f + 0.75f * heat;
				color = Mix(first, second, heat * heat);
				break;
			}
			case "fade":
				color = Mix(first, second, progress);
				break;
			case "wipe":
			{
				float cell = Fraction(position * step.Parts);
				color = (turns >= 0 ? cell : 1 - cell) < progress ? first : second;
				break;
			}
			case "mirror":
			{
				float side = 1 - MathF.Abs(2 * Fraction(position * step.Parts) - 1);
				float behind = progress * 1.6f - (turns >= 0 ? side : 1 - side);
				float tail = behind is >= 0 and < 0.6f ? 1 - behind / 0.6f : 0;
				color = Mix(second, first, tail * tail);
				break;
			}
			case "plasma":
			{
				float a = MathF.Sin(place * MathF.Tau);
				float b = MathF.Sin((Fraction(position * (step.Parts + 1)) + Fraction(2 * turns * progress)) * MathF.Tau);
				color = Mix(first, second, 0.5f + 0.25f * (a + b));
				break;
			}
			default:
				color = first;
				break;
		}

		return Scale(color, scale);
	}

	private int StepColor(string color, float place, float cycle)
	{
		return color switch
		{
			"1" => Color,
			"2" => Color2,
			"t" => TemperatureColor(Temperature),
			"h" => Hue((int)(Fraction(cycle / 4) * 360) % 360),
			"p" => Hue((int)(place * 360) % 360),
			_ => int.Parse(color, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)
		};
	}

	private static int TemperatureColor(int temperature)
	{
		int clamped = Math.Clamp(temperature, ColdTemperature, HotTemperature);
		return Hue((clamped - ColdTemperature) * -240 / (HotTemperature - ColdTemperature) + 240);
	}

	private static int Hue(int hue)
	{
		int rising = hue % 60 * 255 / 60;
		int falling = 255 - rising;
		return (hue / 60 % 6) switch
		{
			0 => 0xff0000 | rising << 8,
			1 => falling << 16 | 0x00ff00,
			2 => 0x00ff00 | rising,
			3 => falling << 8 | 0x0000ff,
			4 => rising << 16 | 0x0000ff,
			_ => 0xff0000 | falling
		};
	}

	private static int Mix(int from, int to, float amount)
	{
		int result = 0;
		for (int shift = 0; shift <= 16; shift += 8)
		{
			int low = (from >> shift) & 0xff;
			int high = (to >> shift) & 0xff;
			result |= (low + (int)MathF.Round((high - low) * amount, MidpointRounding.AwayFromZero)) << shift;
		}

		return result;
	}

	private static int Scale(int color, float scale)
	{
		int result = 0;
		for (int shift = 0; shift <= 16; shift += 8)
			result |= (int)(((color >> shift) & 0xff) * scale) << shift;

		return result;
	}

	private static float Noise(int x, uint y)
	{
		uint hash = unchecked((uint)x * 374761393u + y * 668265263u);
		hash = unchecked((hash ^ (hash >> 13)) * 1274126177u);
		return ((hash ^ (hash >> 16)) & 0xffff) / 65535f;
	}

	private static float Fraction(float value)
	{
		return value - MathF.Floor(value);
	}

	private static float Swell(float phase)
	{
		return 0.5f - 0.5f * MathF.Cos(phase * MathF.Tau);
	}

	private static float Heartbeat(float phase)
	{
		float first = 1 - MathF.Abs(phase - 0.1f) / 0.1f;
		float second = 0.7f * (1 - MathF.Abs(phase - 0.35f) / 0.1f);
		return MathF.Max(0, MathF.Max(first, second));
	}
}
