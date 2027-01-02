namespace TuringMonitor.Devices;

// Every effect except the rainbow, which is built into the controller.
public static class RgbEffects
{
	public static readonly RgbEffect Static = new(new RgbEffectStep(500, "solid", "1"));

	public static readonly RgbEffect Temperature = new(new RgbEffectStep(500, "solid", "t"));

	public static readonly RgbEffect TemperaturePulse = new(new RgbEffectStep(3000, "solid", "t", Light: "swell"));

	public static readonly RgbEffect Breathing = new(new RgbEffectStep(4000, "solid", "1", Light: "swell"));

	public static readonly RgbEffect DuoBreathing = new(
		new(4000, "solid", "1", Light: "swell"),
		new(4000, "solid", "2", Light: "swell"));

	public static readonly RgbEffect Heartbeat = new(new RgbEffectStep(1200, "solid", "1", Light: "beat"));

	public static readonly RgbEffect Alternating = new(
		new(500, "solid", "1"),
		new(500, "solid", "2"));

	public static readonly RgbEffect Strobe = new(new RgbEffectStep(200, "solid", "1", Blinks: 1));

	public static readonly RgbEffect DoubleFlash = new(
		new(400, "solid", "1", Blinks: 2),
		new(800, "solid", "000000"));

	public static readonly RgbEffect ColorFade = new(
		new(3000, "fade", "1", "2"),
		new(3000, "fade", "2", "1"));

	public static readonly RgbEffect Sos = new(
		new(1200, "solid", "1", Blinks: 3),
		new(2400, "solid", "1", Blinks: 3),
		new(1200, "solid", "1", Blinks: 3),
		new(1800, "solid", "000000"));

	public static readonly RgbEffect Thunderstorm = new(
		new(1800, "solid", "2"),
		new(140, "solid", "1", Blinks: 2),
		new(500, "solid", "2"),
		new(60, "solid", "1"),
		new(2600, "solid", "2"),
		new(220, "solid", "1", Blinks: 3),
		new(900, "solid", "2"));

	public static readonly RgbEffect ColorCycle = new(
		new(2000, "fade", "ff0000", "ffff00"), new(2000, "fade", "ffff00", "00ff00"),
		new(2000, "fade", "00ff00", "00ffff"), new(2000, "fade", "00ffff", "0000ff"),
		new(2000, "fade", "0000ff", "ff00ff"), new(2000, "fade", "ff00ff", "ff0000"));

	public static readonly RgbEffect Wave = new(new RgbEffectStep(3000, "smooth", "1", "2", Turns: 1));

	public static readonly RgbEffect Halves = new(new RgbEffectStep(3000, "split", "1", "2", Turns: 1));

	public static readonly RgbEffect Pinwheel = new(new RgbEffectStep(3000, "split", "1", "2", Parts: 2, Turns: 1));

	public static readonly RgbEffect Comet = new(new RgbEffectStep(1500, "tail", "1", "2", Turns: 1));

	public static readonly RgbEffect TwinComets = new(new RgbEffectStep(1500, "tail", "1", "2", Parts: 2, Turns: 1));

	public static readonly RgbEffect ColorComets = new(
		new(1400, "tail", "ff0040", Turns: 1),
		new(1400, "tail", "00ff80", Turns: 1),
		new(1400, "tail", "0080ff", Turns: 1),
		new(1400, "tail", "ffa000", Turns: 1));

	public static readonly RgbEffect Spinner = new(
		new(1400, "tail", "1", "2", Turns: 1),
		new(1000, "tail", "1", "2", Turns: 2),
		new(700, "tail", "1", "2", Turns: 2),
		new(1000, "tail", "1", "2", Turns: 2));

	public static readonly RgbEffect Hyperspace = new(new RgbEffectStep(500, "dots", "1", "2", Parts: 8, Turns: 1));

	public static readonly RgbEffect Chase = new(new RgbEffectStep(600, "dots", "1", "2", Parts: 4, Turns: 1));

	public static readonly RgbEffect Twinkle = new(new RgbEffectStep(1200, "sparkle", "1", "2"));

	public static readonly RgbEffect Fire = new(new RgbEffectStep(200, "flicker", "ff1400", "ff9600"));

	public static readonly RgbEffect Candlelight = new(new RgbEffectStep(450, "flicker", "1", "2"));

	public static readonly RgbEffect ThermalRing = new(new RgbEffectStep(2000, "tail", "t", Parts: 2, Turns: 1));

	// Two rounds of triple flashes, a fast wig-wag, then spinning halves and a white flash without a pause after it.
	public static readonly RgbEffect Police = new(
		new(600, "split", "1", Blinks: 3), new(600, "split", "000000", "2", Blinks: 3),
		new(600, "split", "1", Blinks: 3), new(600, "split", "000000", "2", Blinks: 3),
		new(160, "split", "1"), new(160, "split", "000000", "2"),
		new(160, "split", "1"), new(160, "split", "000000", "2"),
		new(160, "split", "1"), new(160, "split", "000000", "2"),
		new(1000, "split", "1", "2", Turns: 2),
		new(120, "solid", "ffffff"));

	public static readonly RgbEffect RainbowComet = new(new RgbEffectStep(1500, "tail", "h", Turns: 1));

	public static readonly RgbEffect RainbowChase = new(new RgbEffectStep(900, "dots", "p", Parts: 4, Turns: 1));

	public static readonly RgbEffect RainbowBreathing = new(new RgbEffectStep(4000, "solid", "p", Light: "swell", Turns: 1));

	public static readonly RgbEffect DoubleRainbow = new(new RgbEffectStep(2500, "solid", "p", Parts: 2, Turns: 1));

	public static readonly RgbEffect Confetti = new(new RgbEffectStep(700, "sparkle", "p", "2"));

	public static readonly RgbEffect ColorWipe = new(
		new(1200, "wipe", "1", "2", Turns: 1),
		new(1200, "wipe", "2", "1", Turns: 1));

	public static readonly RgbEffect RainbowWipe = new(
		new(1000, "wipe", "ff0000", "8000ff", Turns: 1), new(1000, "wipe", "ffb000", "ff0000", Turns: 1),
		new(1000, "wipe", "00ff00", "ffb000", Turns: 1), new(1000, "wipe", "00ffff", "00ff00", Turns: 1),
		new(1000, "wipe", "0000ff", "00ffff", Turns: 1), new(1000, "wipe", "8000ff", "0000ff", Turns: 1));

	public static readonly RgbEffect Duel = new(
		new(1100, "mirror", "1", Turns: 1),
		new(1100, "mirror", "2", Turns: -1));

	public static readonly RgbEffect Plasma = new(new RgbEffectStep(6000, "plasma", "1", "2", Turns: 1));

	public static readonly RgbEffect MeteorShower = new(new RgbEffectStep(1300, "meteor", "1", "2", Turns: 1));
}
