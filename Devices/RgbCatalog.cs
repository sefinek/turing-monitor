using TuringMonitor.Configuration;

namespace TuringMonitor.Devices;

[Flags]
public enum RgbUses
{
	Nothing = 0,
	Color = 1,
	Color2 = 2,
	Speed = 4,
	Direction = 8
}

// The colors, speed and direction are the ones the effect starts with.
public sealed record RgbModeOption(
	string Value,
	string Name,
	string Hint,
	RgbUses Uses = RgbUses.Nothing,
	RgbEffect? Effect = null,
	string Color = "0000ff",
	string Color2 = "000000",
	int Speed = 50,
	int Direction = 0)
{
	public string FirmwareMode => Effect is null ? Value : RgbConfig.EffectMode;

	public bool Addressable => Effect?.Addressable ?? Value == "rainbow";

	public bool Has(RgbUses uses)
	{
		return (Uses & uses) == uses;
	}

	public LightingPreset ToPreset()
	{
		return new LightingPreset(Name, Value, Color, Color2, Speed, Direction);
	}
}

public static class RgbCatalog
{
	private const RgbUses OneColor = RgbUses.Color | RgbUses.Speed;
	private const RgbUses TwoColors = OneColor | RgbUses.Color2;
	private const RgbUses Moving = TwoColors | RgbUses.Direction;
	private const RgbUses Rotating = RgbUses.Speed | RgbUses.Direction;

	public static readonly IReadOnlyList<RgbModeOption> Modes =
	[
		new("off", "Off", "The lights are off."),

		new("static", "Static", "One color on all fans.", RgbUses.Color, RgbEffects.Static),
		new("breathe", "Breathing", "Slowly fades in and out.", OneColor, RgbEffects.Breathing),
		new("breathe2", "Duo breathing", "The two colors take turns breathing.", TwoColors, RgbEffects.DuoBreathing, Color2: "ff00ff"),
		new("heartbeat", "Heartbeat", "Two quick beats and a pause.", OneColor, RgbEffects.Heartbeat, "ff0000"),
		new("alternate", "Alternating", "Switches between the two colors.", TwoColors, RgbEffects.Alternating, "ff0000", "0000ff"),
		new("fade", "Color fade", "Glides from one color to the other and back.", TwoColors, RgbEffects.ColorFade, "0040ff", "ff0080"),
		new("cycle", "Color cycle", "All fans slowly change their color together.", RgbUses.Speed, RgbEffects.ColorCycle),
		new("doubleflash", "Double flash", "Two short flashes and a pause. Flashing light can be uncomfortable.", OneColor, RgbEffects.DoubleFlash, "ffffff"),
		new("strobe", "Strobe", "Fast flashing. Flashing light can be uncomfortable.", OneColor, RgbEffects.Strobe, "ffffff"),
		new("storm", "Thunderstorm", "Lightning strikes over a dark sky. Flashing light can be uncomfortable.", TwoColors, RgbEffects.Thunderstorm, "ffffff", "00001c"),
		new("sos", "SOS", "The distress signal in Morse code.", OneColor, RgbEffects.Sos, "ff0000"),
		new("temp", "Temperature", "From blue at 45° to red at 85°, by the higher of CPU and GPU.", RgbUses.Nothing, RgbEffects.Temperature),
		new("temppulse", "Thermal pulse", "Breathes in the color of the temperature.", RgbUses.Speed, RgbEffects.TemperaturePulse),

		new("rainbow", "Rainbow", "All colors rotating around the fans.", Rotating),
		new("doublerainbow", "Double rainbow", "A rotating rainbow with the colors packed twice as tightly.", Rotating, RgbEffects.DoubleRainbow),
		new("rainbowbreathe", "Rainbow breathing", "A rotating spectrum which fades in and out.", Rotating, RgbEffects.RainbowBreathing),
		new("rainbowcomet", "Rainbow comet", "A comet which keeps changing its color.", Rotating, RgbEffects.RainbowComet),
		new("rainbowchase", "Rainbow chase", "Every fourth LED lit, moving and shifting through the colors.", Rotating, RgbEffects.RainbowChase),
		new("rainbowwipe", "Rainbow wipe", "Each color paints over the previous one.", Rotating, RgbEffects.RainbowWipe),
		new("confetti", "Confetti", "Colorful sparks over a background color.", RgbUses.Color2 | RgbUses.Speed, RgbEffects.Confetti),
		new("wave", "Wave", "A smooth wave of two colors.", Moving, RgbEffects.Wave, Color2: "00ffff"),
		new("plasma", "Plasma", "Two colors flowing into each other like liquid.", Moving, RgbEffects.Plasma, "ff0080", "0040ff"),
		new("split", "Halves", "Two rotating halves.", Moving, RgbEffects.Halves, "ff0000", "0000ff"),
		new("pinwheel", "Pinwheel", "Four alternating blades.", Moving, RgbEffects.Pinwheel, "ff5000", "0030ff"),
		new("wipe", "Color wipe", "The two colors paint over each other.", Moving, RgbEffects.ColorWipe, "00ffff", "8000ff"),
		new("comet", "Comet", "A rotating dot with a tail, over the second color.", Moving, RgbEffects.Comet, "ffffff"),
		new("twincomets", "Twin comets", "Two comets on opposite sides.", Moving, RgbEffects.TwinComets, "00ffff"),
		new("colorcomets", "Color comets", "A new color with every lap.", Rotating, RgbEffects.ColorComets),
		new("spinner", "Spinner", "A comet which speeds up and slows down.", Moving, RgbEffects.Spinner, "0080ff"),
		new("meteor", "Meteor shower", "A meteor with a crumbling, sparkling trail.", Moving, RgbEffects.MeteorShower, "ffc060"),
		new("duel", "Duel", "Two colors sweep down both sides of the ring, one after the other.", Moving, RgbEffects.Duel, "ff0000", "0040ff"),
		new("chase", "Chase", "Every fourth LED, moving.", Moving, RgbEffects.Chase, "ffb000"),
		new("hyperspace", "Hyperspace", "A small dot rushing around.", Moving, RgbEffects.Hyperspace, "ffffff", "000018"),
		new("twinkle", "Twinkle", "Random sparks over the second color.", TwoColors, RgbEffects.Twinkle, "ffffff"),
		new("fire", "Fire", "Flickering flames.", RgbUses.Speed, RgbEffects.Fire),
		new("candle", "Candlelight", "A flicker between two colors of your choice.", TwoColors, RgbEffects.Candlelight, "ff4000", "ffa020"),
		new("thermalring", "Thermal ring", "Two comets in the color of the temperature.", Rotating, RgbEffects.ThermalRing),
		new("police", "Police lights", "A light bar with fast flashes and strobes. Flashing light can be uncomfortable.", TwoColors, RgbEffects.Police, "ff0000", "0000ff", 65)
	];

	public static readonly IReadOnlyList<LightingPreset> Themes =
	[
		new("Ocean", "wave", "0040ff", "00ffc0", 40, 0),
		new("Lava", "wave", "ff0000", "ff8000", 35, 0),
		new("Cyberpunk", "split", "ff00ff", "00ffff", 45, 2),
		new("Synthwave", "plasma", "ff0090", "3000ff", 40, 0),
		new("Aurora", "breathe2", "00ff80", "8000ff", 35, 0),
		new("Nebula", "plasma", "8000ff", "000830", 30, 0),
		new("Sunset", "fade", "ff3000", "ff0060", 20, 0),
		new("Sakura", "twinkle", "ffffff", "ff2060", 35, 0),
		new("Meteor", "meteor", "ffffff", "000040", 60, 0),
		new("Starry night", "twinkle", "ffffff", "000030", 45, 0),
		new("Matrix", "meteor", "00ff30", "001000", 45, 0),
		new("Ice", "twincomets", "c0f0ff", "001850", 40, 0),
		new("Toxic", "pinwheel", "60ff00", "200040", 35, 0),
		new("Gold rush", "twincomets", "ffa000", "180800", 45, 0),
		new("Blood moon", "heartbeat", "ff0800", "000000", 35, 0),
		new("Fireplace", "candle", "ff2000", "ff8000", 45, 0),
		new("Deep sea", "candle", "0010ff", "00c0a0", 25, 0),
		new("Warm white", "static", "ff9030", "000000", 50, 0),
		new("Christmas", "duel", "ff0000", "00ff00", 45, 0),
		new("Red alert", "duel", "ff0000", "ff7000", 75, 2),
		new("UFO", "chase", "40ff00", "002018", 55, 0)
	];
}
