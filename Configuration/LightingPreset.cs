namespace TuringMonitor.Configuration;

public sealed record LightingPreset(string Name, string Mode, string Color, string Color2, int Speed, int Direction, int? Brightness = null);
