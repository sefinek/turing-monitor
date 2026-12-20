using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using TuringMonitor.Configuration;
using TuringMonitor.Devices;

namespace TuringMonitor;

public partial class MainWindow
{
	// One per effect, so whatever the controller plays has its tile.
	private static readonly LightingPreset[] RgbEffectPresets =
	[
		new("Off", "off", "000000", "000000", 50, 0),
		new("Static", "static", "0000ff", "000000", 50, 0),
		new("Breathing", "breathe", "0000ff", "000000", 50, 0),
		new("Duo breathing", "breathe2", "0000ff", "ff00ff", 50, 0),
		new("Heartbeat", "heartbeat", "ff0000", "000000", 50, 0),
		new("Alternating", "alternate", "ff0000", "0000ff", 50, 0),
		new("Rainbow", "rainbow", "000000", "000000", 50, 0),
		new("Color cycle", "cycle", "000000", "000000", 50, 0),
		new("Wave", "wave", "0000ff", "00ffff", 50, 0),
		new("Halves", "split", "ff0000", "0000ff", 50, 0),
		new("Comet", "comet", "ffffff", "000000", 50, 0),
		new("Chase", "chase", "ffb000", "000000", 50, 0),
		new("Twinkle", "twinkle", "ffffff", "000000", 50, 0),
		new("Fire", "fire", "000000", "000000", 50, 0),
		new("Police lights", "police", "ff0000", "0000ff", 65, 0),
		new("Temperature", "temp", "000000", "000000", 50, 0)
	];

	private static readonly LightingPreset[] RgbThemePresets =
	[
		new("Ocean", "wave", "0040ff", "00ffc0", 40, 0),
		new("Lava", "wave", "ff0000", "ff8000", 35, 0),
		new("Cyberpunk", "split", "ff00ff", "00ffff", 45, 2),
		new("Aurora", "breathe2", "00ff80", "8000ff", 35, 0),
		new("Meteor", "comet", "ffffff", "000040", 60, 2),
		new("Starry night", "twinkle", "ffffff", "000030", 45, 0)
	];

	private readonly Dictionary<string, (Button Tile, Border Strip)> _rgbPresetTiles = new(StringComparer.OrdinalIgnoreCase);

	private static IEnumerable<LightingPreset> BuiltInRgbPresets => RgbEffectPresets.Concat(RgbThemePresets);

	private LightingPreset? ActiveRgbPreset => BuiltInRgbPresets.Concat(_settings.LightingPresets)
		.FirstOrDefault(p => SameRgbName(p.Name, _settings.ActiveLightingPreset));

	private static bool SameRgbName(string first, string second)
	{
		return first.Equals(second, StringComparison.OrdinalIgnoreCase);
	}

	// A built-in preset as the user left it.
	private LightingPreset CurrentRgbPreset(LightingPreset preset)
	{
		return _settings.LightingPresetChanges.FirstOrDefault(p => SameRgbName(p.Name, preset.Name)) ?? preset;
	}

	private void ShowRgbPresets()
	{
		_rgbPresetTiles.Clear();
		FillRgbGallery(pnlRgbEffects, RgbEffectPresets, false);
		FillRgbGallery(pnlRgbThemes, RgbThemePresets, false);
		FillRgbGallery(pnlRgbPresets, _settings.LightingPresets, true);
		lblRgbMine.Visibility = _settings.LightingPresets.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
		UpdateRgbPresetState();
	}

	private void FillRgbGallery(UniformGrid gallery, LightingPreset[] presets, bool removable)
	{
		gallery.Children.Clear();
		foreach (LightingPreset preset in presets)
			gallery.Children.Add(RgbPresetTile(preset, removable));
	}

	private Grid RgbPresetTile(LightingPreset preset, bool removable)
	{
		var strip = new Border { Height = 8, CornerRadius = new CornerRadius(4), Background = RgbPreviewBrush(CurrentRgbPreset(preset)) };
		var content = new StackPanel();
		content.Children.Add(strip);
		content.Children.Add(new TextBlock
		{
			Text = preset.Name,
			Margin = new Thickness(0, 6, 0, 0),
			HorizontalAlignment = HorizontalAlignment.Center,
			TextTrimming = TextTrimming.CharacterEllipsis
		});

		var tile = new Button { Style = (Style)FindResource("PresetTile"), Content = content, ToolTip = preset.Name };
		tile.Click += (_, _) => SelectRgbPreset(preset.Name);
		_rgbPresetTiles[preset.Name] = (tile, strip);

		var item = new Grid { Margin = new Thickness(4, 0, 4, 8) };
		item.Children.Add(tile);
		if (!removable)
			return item;

		var delete = new Button
		{
			Style = (Style)FindResource("ColorSwatch"),
			Background = (Brush)FindResource("SurfaceHoverBrush"),
			Width = 20,
			Height = 20,
			Margin = new Thickness(0, -6, -4, 0),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Top,
			ToolTip = $"Delete {preset.Name}"
		};
		delete.Click += (_, _) => DeleteRgbPreset(preset.Name);
		item.Children.Add(delete);
		item.Children.Add(new TextBlock
		{
			Text = "✕",
			Margin = new Thickness(0, -3, 2, 0),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Top,
			Foreground = (Brush)FindResource("TextBrush"),
			FontSize = 11,
			IsHitTestVisible = false
		});
		return item;
	}

	// The strip on a tile shows the colors the effect really uses.
	private static Brush RgbPreviewBrush(LightingPreset preset)
	{
		string[] colors = preset.Mode switch
		{
			"rainbow" or "cycle" => ["ff0000", "ffff00", "00ff00", "00ffff", "0000ff", "ff00ff"],
			"temp" => ["0000ff", "00ff00", "ffff00", "ff0000"],
			"fire" => ["ff1400", "ff5000", "ff9600"],
			"off" => ["000000", "000000"],
			"static" or "breathe" or "heartbeat" => [preset.Color, preset.Color],
			_ => [preset.Color, preset.Color2]
		};

		var stops = new GradientStopCollection();
		for (int i = 0; i < colors.Length; i++)
			stops.Add(new GradientStop((RgbBrush(colors[i]) as SolidColorBrush)?.Color ?? Colors.Black, i / (double)(colors.Length - 1)));
		return new LinearGradientBrush(stops, 0);
	}

	private void SelectRgbPreset(string name)
	{
		// A change still waiting to be sent belongs to the preset being left.
		if (_rgbSendTimer?.IsEnabled == true)
			SendRgbSettings();

		SetActiveRgbPreset(name);
		if (ActiveRgbPreset is { } preset)
			ApplyRgbPreset(CurrentRgbPreset(preset));
	}

	private void ApplyRgbPreset(LightingPreset preset)
	{
		if (RgbModeOptions.FirstOrDefault(m => m.Value == preset.Mode) is not { } mode)
			return;

		_showingRgb = true;
		SetRgbMode(mode);
		// Only what the mode uses, so the hidden settings of other modes stay.
		SetRgbColors(mode.Has(RgbUses.Color) ? preset.Color : _rgbColors[0], mode.Has(RgbUses.Color2) ? preset.Color2 : _rgbColors[1]);
		if (mode.Has(RgbUses.Speed))
			sldRgbSpeed.Value = preset.Speed;
		if (mode.Has(RgbUses.Direction))
			SetRgbDirection(preset.Direction);
		if (sldRgbBrightness.Value == 0)
			sldRgbBrightness.Value = 50;
		_showingRgb = false;

		SendRgbSettings();
	}

	// Keeps the highlighted tile in step with what the controller reports.
	private void FollowRgbMode(RgbModeOption? mode)
	{
		if (mode is null)
			SetActiveRgbPreset("");
		else if (ActiveRgbPreset?.Mode != mode.Value)
			SetActiveRgbPreset(RgbEffectPresets.First(p => p.Mode == mode.Value).Name);
	}

	// Changes stay with the selected preset, so it looks the same when picked again.
	private void RememberRgbSettings(RgbModeOption mode)
	{
		if (ActiveRgbPreset is not { } preset || preset.Mode != mode.Value)
			return;

		LightingPreset before = CurrentRgbPreset(preset);
		LightingPreset after = before with
		{
			Color = mode.Has(RgbUses.Color) ? RgbHex(_rgbColors[0]) : before.Color,
			Color2 = mode.Has(RgbUses.Color2) ? RgbHex(_rgbColors[1]) : before.Color2,
			Speed = mode.Has(RgbUses.Speed) ? (int)sldRgbSpeed.Value : before.Speed,
			Direction = mode.Has(RgbUses.Direction) ? RgbDirection() : before.Direction
		};
		if (after == before)
			return;

		if (BuiltInRgbPresets.Contains(preset))
		{
			IEnumerable<LightingPreset> others = _settings.LightingPresetChanges.Where(p => !SameRgbName(p.Name, preset.Name));
			_settings.LightingPresetChanges = after == preset ? [.. others] : [.. others, after];
		}
		else
		{
			_settings.LightingPresets = [.. _settings.LightingPresets.Select(p => SameRgbName(p.Name, preset.Name) ? after : p)];
		}

		SettingsStore.Save(_settings);
		if (_rgbPresetTiles.TryGetValue(preset.Name, out (Button Tile, Border Strip) item))
			item.Strip.Background = RgbPreviewBrush(after);
		UpdateRgbPresetState();
	}

	private static string RgbHex(string color)
	{
		return color.Trim().TrimStart('#').ToLowerInvariant();
	}

	private void UpdateRgbPresetState()
	{
		LightingPreset? active = ActiveRgbPreset;
		foreach ((string name, (Button tile, _)) in _rgbPresetTiles)
			tile.Tag = active is not null && SameRgbName(name, active.Name) ? "Active" : null;

		lblRgbName.Text = active?.Name.ToUpperInvariant() ?? "EFFECT";
		bool changed = active is not null && BuiltInRgbPresets.Contains(active) && CurrentRgbPreset(active) != active;
		btnRgbPresetRestore.Visibility = changed ? Visibility.Visible : Visibility.Collapsed;
	}

	private void SetActiveRgbPreset(string name)
	{
		if (_settings.ActiveLightingPreset == name)
			return;

		_settings.ActiveLightingPreset = name;
		SettingsStore.Save(_settings);
		UpdateRgbPresetState();
	}

	// Stored at once, the Save button of the settings dialog is for the app settings.
	private void SaveRgbPreset(string name)
	{
		if (name.Length == 0 || _rgbMode is not { } mode)
			return;

		if (BuiltInRgbPresets.Any(p => SameRgbName(p.Name, name)))
		{
			lblRgbStatus.Text = "A built-in preset has this name, choose another one.";
			return;
		}

		var preset = new LightingPreset(name, mode.Value,
			RgbHex(mode.Has(RgbUses.Color) ? _rgbColors[0] : _rgbConfirmed[0]),
			RgbHex(mode.Has(RgbUses.Color2) ? _rgbColors[1] : _rgbConfirmed[1]),
			(int)sldRgbSpeed.Value, RgbDirection());
		if (RgbConfig.BuildCommand(mode.FirmwareMode, preset.Color, preset.Color2, preset.Speed, preset.Direction, 0, "1") is null)
		{
			lblRgbStatus.Text = "Enter a color such as ff8800.";
			return;
		}

		// The same name replaces the preset in its place.
		List<LightingPreset> presets = [.. _settings.LightingPresets];
		int index = presets.FindIndex(p => SameRgbName(p.Name, name));
		if (index < 0)
			presets.Add(preset);
		else
			presets[index] = preset;

		_settings.LightingPresets = [.. presets];
		_settings.ActiveLightingPreset = name;
		SettingsStore.Save(_settings);
		ShowRgbPresets();
		txtRgbPresetName.Clear();
		lblRgbStatus.Text = $"Preset \"{name}\" saved.";
	}

	private void DeleteRgbPreset(string name)
	{
		if (MessageBox.Show(this, $"Delete the preset \"{name}\"?", "Fan controller", MessageBoxButton.YesNo,
			    MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
			return;

		_settings.LightingPresets = _settings.LightingPresets.Where(p => !SameRgbName(p.Name, name)).ToArray();
		SettingsStore.Save(_settings);
		ShowRgbPresets();
		FollowRgbMode(_rgbMode);
	}

	private void btnRgbPresetRestore_Click(object sender, RoutedEventArgs e)
	{
		if (ActiveRgbPreset is not { } preset)
			return;

		_rgbSendTimer?.Stop();
		_settings.LightingPresetChanges = _settings.LightingPresetChanges.Where(p => !SameRgbName(p.Name, preset.Name)).ToArray();
		SettingsStore.Save(_settings);
		ShowRgbPresets();
		ApplyRgbPreset(preset);
	}

	private void btnRgbPresetSave_Click(object sender, RoutedEventArgs e)
	{
		SaveRgbPreset(txtRgbPresetName.Text.Trim());
	}

	private void txtRgbPresetName_TextChanged(object sender, TextChangedEventArgs e)
	{
		lblRgbPresetHint.Visibility = txtRgbPresetName.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
		btnRgbPresetSave.IsEnabled = !string.IsNullOrWhiteSpace(txtRgbPresetName.Text);
	}

	private void txtRgbPresetName_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key != Key.Enter)
			return;

		e.Handled = true;
		SaveRgbPreset(txtRgbPresetName.Text.Trim());
	}
}
