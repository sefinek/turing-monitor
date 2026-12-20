namespace TuringMonitor.Devices;

[Flags]
public enum FanStat
{
	None = 0,
	Cpu = 1,
	Gpu = 2,
	Pwm = 4,
	Rpm = 8,
	Chip = 16,
	Wifi = 32,
	All = Cpu | Gpu | Pwm | Rpm | Chip | Wifi
}

// What the controller records and shows: "STATS cpu gpu pwm rpm chip wifi" or "STATS none".
public static class FanStats
{
	public const string Request = "stats";

	private const string Prefix = "STATS ";

	private static readonly FanStat[] Single = [FanStat.Cpu, FanStat.Gpu, FanStat.Pwm, FanStat.Rpm, FanStat.Chip, FanStat.Wifi];

	public static FanStat? TryParse(string line)
	{
		if (!line.StartsWith(Prefix, StringComparison.Ordinal))
			return null;

		FanStat stats = FanStat.None;
		foreach (string name in line[Prefix.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries))
			// A name from a newer firmware is skipped.
			stats |= Single.FirstOrDefault(stat => Name(stat) == name);

		return stats;
	}

	public static string BuildCommand(FanStat stats)
	{
		string names = stats == FanStat.None ? "none" : string.Join(' ', Single.Where(stat => stats.HasFlag(stat)).Select(Name));
		return $"{Request} {names}";
	}

	private static string Name(FanStat stat)
	{
		return stat.ToString().ToLowerInvariant();
	}
}
