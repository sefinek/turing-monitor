using TuringMonitor.Devices;

namespace TuringMonitor.Configuration;

// The built-in presets with the user's changes, and the user's own ones. Every change is stored at once.
public sealed class LightingPresetLibrary(MonitorSettings settings, Action<MonitorSettings> save)
{
	private static readonly IReadOnlyList<LightingPreset> BuiltIn = [.. RgbCatalog.Modes.Select(m => m.ToPreset()), .. RgbCatalog.Themes];

	public IReadOnlyList<LightingPreset> Own => settings.LightingPresets;

	// The user's presets come first, one saved before a built-in got the same name stays reachable.
	public LightingPreset? Active => settings.LightingPresets.Concat(BuiltIn)
		.FirstOrDefault(p => SameName(p.Name, settings.ActiveLightingPreset));

	public static bool SameName(string first, string second)
	{
		return first.Equals(second, StringComparison.OrdinalIgnoreCase);
	}

	public bool IsOwn(LightingPreset preset)
	{
		return settings.LightingPresets.Contains(preset);
	}

	// A built-in preset as the user left it.
	public LightingPreset Current(LightingPreset preset)
	{
		return IsOwn(preset)
			? preset
			: settings.LightingPresetChanges.FirstOrDefault(p => SameName(p.Name, preset.Name)) ?? preset;
	}

	public bool IsChanged(LightingPreset preset)
	{
		return !IsOwn(preset) && Current(preset) != preset;
	}

	public void Select(string name)
	{
		if (settings.ActiveLightingPreset == name)
			return;

		settings.ActiveLightingPreset = name;
		save(settings);
	}

	// Keeps the selection in step with what the controller plays.
	public void Follow(RgbModeOption? mode)
	{
		if (mode is null)
			Select("");
		else if (Active?.Mode != mode.Value)
			Select(mode.Name);
	}

	// Changes stay with the selected preset, only in what its mode uses. Returns the preset if something changed.
	public LightingPreset? Remember(RgbModeOption mode, LightingPreset values)
	{
		if (Active is not { } preset || preset.Mode != mode.Value)
			return null;

		LightingPreset before = Current(preset);
		LightingPreset after = before with
		{
			Color = mode.Has(RgbUses.Color) ? values.Color : before.Color,
			Color2 = mode.Has(RgbUses.Color2) ? values.Color2 : before.Color2,
			Speed = mode.Has(RgbUses.Speed) ? values.Speed : before.Speed,
			Direction = mode.Has(RgbUses.Direction) ? values.Direction : before.Direction
		};
		if (after == before)
			return null;

		if (IsOwn(preset))
		{
			settings.LightingPresets = [.. settings.LightingPresets.Select(p => SameName(p.Name, preset.Name) ? after : p)];
		}
		else
		{
			IEnumerable<LightingPreset> others = settings.LightingPresetChanges.Where(p => !SameName(p.Name, preset.Name));
			settings.LightingPresetChanges = after == preset ? [.. others] : [.. others, after];
		}

		save(settings);
		return after;
	}

	// The same name replaces the preset in its place. False when a built-in preset has the name.
	public bool Add(LightingPreset preset)
	{
		if (BuiltIn.Any(p => SameName(p.Name, preset.Name)))
			return false;

		List<LightingPreset> presets = [.. settings.LightingPresets];
		int index = presets.FindIndex(p => SameName(p.Name, preset.Name));
		if (index < 0)
			presets.Add(preset);
		else
			presets[index] = preset;

		settings.LightingPresets = [.. presets];
		settings.ActiveLightingPreset = preset.Name;
		save(settings);
		return true;
	}

	public void Delete(string name)
	{
		settings.LightingPresets = [.. settings.LightingPresets.Where(p => !SameName(p.Name, name))];
		save(settings);
	}

	public void Restore(LightingPreset preset)
	{
		settings.LightingPresetChanges = [.. settings.LightingPresetChanges.Where(p => !SameName(p.Name, preset.Name))];
		save(settings);
	}
}
