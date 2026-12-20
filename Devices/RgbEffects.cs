namespace TuringMonitor.Devices;

// Every effect except the rainbow, which is built into the controller.
public static class RgbEffects
{
	public static readonly RgbEffect Static = new(new RgbEffectStep(500, "solid", "1"));

	public static readonly RgbEffect Temperature = new(new RgbEffectStep(500, "solid", "t"));

	public static readonly RgbEffect Breathing = new(new RgbEffectStep(4000, "solid", "1", Light: "swell"));

	public static readonly RgbEffect DuoBreathing = new(
		new(4000, "solid", "1", Light: "swell"),
		new(4000, "solid", "2", Light: "swell"));

	public static readonly RgbEffect Heartbeat = new(new RgbEffectStep(1200, "solid", "1", Light: "beat"));

	public static readonly RgbEffect Alternating = new(
		new(500, "solid", "1"),
		new(500, "solid", "2"));

	public static readonly RgbEffect ColorCycle = new(
		new(2000, "fade", "ff0000", "ffff00"), new(2000, "fade", "ffff00", "00ff00"),
		new(2000, "fade", "00ff00", "00ffff"), new(2000, "fade", "00ffff", "0000ff"),
		new(2000, "fade", "0000ff", "ff00ff"), new(2000, "fade", "ff00ff", "ff0000"));

	public static readonly RgbEffect Wave = new(new RgbEffectStep(3000, "smooth", "1", "2", Turns: 1));

	public static readonly RgbEffect Halves = new(new RgbEffectStep(3000, "split", "1", "2", Turns: 1));

	public static readonly RgbEffect Comet = new(new RgbEffectStep(1500, "tail", "1", "2", Turns: 1));

	public static readonly RgbEffect Chase = new(new RgbEffectStep(600, "dots", "1", "2", Parts: 3, Turns: 1));

	public static readonly RgbEffect Twinkle = new(new RgbEffectStep(1200, "sparkle", "1", "2"));

	public static readonly RgbEffect Fire = new(new RgbEffectStep(200, "flicker", "ff1400", "ff9600"));

	// Two rounds of triple flashes, a fast wig-wag, then spinning halves and a white flash without a pause after it.
	public static readonly RgbEffect Police = new(
		new(600, "split", "1", Blinks: 3), new(600, "split", "000000", "2", Blinks: 3),
		new(600, "split", "1", Blinks: 3), new(600, "split", "000000", "2", Blinks: 3),
		new(160, "split", "1"), new(160, "split", "000000", "2"),
		new(160, "split", "1"), new(160, "split", "000000", "2"),
		new(160, "split", "1"), new(160, "split", "000000", "2"),
		new(1000, "split", "1", "2", Turns: 2),
		new(120, "solid", "ffffff"));
}
