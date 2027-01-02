namespace TuringMonitor.Configuration;

// Without a brightness, which depends on the room rather than on the effect.
public sealed record LightingPreset(string Name, string Mode, string Color, string Color2, int Speed, int Direction);
