using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TuringMonitor.Configuration;
using TuringMonitor.Devices;

namespace TuringMonitor;

public partial class MainWindow
{
	// Without a brightness, which depends on the room rather than on the effect.
	private static readonly LightingPreset[] BuiltInRgbPresets =
	[
		new("Police", "police", "ff0000", "0000ff", 65, 0),
		new("Ocean", "wave", "0040ff", "00ffc0", 40, 0),
		new("Lava", "wave", "ff0000", "ff8000", 35, 0),
		new("Cyberpunk", "split", "ff00ff", "00ffff", 45, 2),
		new("Aurora", "breathe2", "00ff80", "8000ff", 35, 0),
		new("Meteor", "comet", "ffffff", "000040", 60, 2),
		new("Starry night", "twinkle", "ffffff", "000030", 45, 0),
		new("Campfire", "fire", "ff5000", "000000", 50, 0)
	];

	private readonly Dictionary<LightingPreset, Button> _rgbPresetTiles = new(ReferenceEqualityComparer.Instance);

	private LightingPreset? ActiveRgbPreset => BuiltInRgbPresets.Concat(_settings.LightingPresets)
		.FirstOrDefault(p => p.Name.Equals(_settings.ActiveLightingPreset, StringComparison.OrdinalIgnoreCase));

	private void ShowRgbPresets()
	{
		pnlRgbPresets.Children.Clear();
		_rgbPresetTiles.Clear();

		foreach (LightingPreset preset in BuiltInRgbPresets)
			pnlRgbPresets.Children.Add(RgbPresetTile(preset, false));
		foreach (LightingPreset preset in _settings.LightingPresets)
			pnlRgbPresets.Children.Add(RgbPresetTile(preset, true));

		UpdateRgbPresetState();
	}

	private Grid RgbPresetTile(LightingPreset preset, bool removable)
	{
		var content = new StackPanel();
		content.Children.Add(new Border { Height = 8, CornerRadius = new CornerRadius(4), Background = RgbPreviewBrush(preset) });
		content.Children.Add(new TextBlock
		{
			Text = preset.Name,
			Margin = new Thickness(0, 6, 0, 0),
			HorizontalAlignment = HorizontalAlignment.Center,
			TextTrimming = TextTrimming.CharacterEllipsis
		});

		var tile = new Button { Style = (Style)FindResource("PresetTile"), Content = content, ToolTip = preset.Name };
		tile.Click += (_, _) => ApplyRgbPreset(preset);
		_rgbPresetTiles[preset] = tile;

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
		delete.Click += (_, _) => DeleteRgbPreset(preset);
		item.Children.Add(delete);
		var cross = new TextBlock
		{
			Text = "✕",
			Margin = new Thickness(0, -3, 2, 0),
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Top,
			Foreground = (Brush)FindResource("TextBrush"),
			FontSize = 11,
			IsHitTestVisible = false
		};
		item.Children.Add(cross);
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

	private void ApplyRgbPreset(LightingPreset preset)
	{
		if (RgbModeOptions.FirstOrDefault(m => m.Value == preset.Mode) is not { } mode)
			return;

		SetActiveRgbPreset(preset.Name);
		_showingRgb = true;
		cmbRgbMode.SelectedItem = mode;
		// Only what the mode uses, so the hidden settings of other modes stay.
		SetRgbColors(mode.Has(RgbUses.Color) ? preset.Color : _rgbColors[0], mode.Has(RgbUses.Color2) ? preset.Color2 : _rgbColors[1]);
		if (mode.Has(RgbUses.Speed))
			sldRgbSpeed.Value = preset.Speed;
		if (mode.Has(RgbUses.Direction))
			SetRgbDirection(preset.Direction);
		if (preset.Brightness is { } brightness)
			sldRgbBrightness.Value = brightness;
		else if (sldRgbBrightness.Value == 0)
			sldRgbBrightness.Value = 50;
		_showingRgb = false;

		SendRgbSettings();
	}

	private bool MatchesRgbSettings(LightingPreset preset)
	{
		if (cmbRgbMode.SelectedItem is not RgbModeOption mode || mode.Value != preset.Mode)
			return false;

		return (!mode.Has(RgbUses.Color) || SameColor(preset.Color, _rgbColors[0]))
		       && (!mode.Has(RgbUses.Color2) || SameColor(preset.Color2, _rgbColors[1]))
		       && (!mode.Has(RgbUses.Speed) || preset.Speed == (int)sldRgbSpeed.Value)
		       && (!mode.Has(RgbUses.Direction) || preset.Direction == RgbDirection())
		       && (preset.Brightness is null || preset.Brightness == (int)sldRgbBrightness.Value);

		static bool SameColor(string saved, string current)
		{
			return saved.TrimStart('#').Equals(current.Trim().TrimStart('#'), StringComparison.OrdinalIgnoreCase);
		}
	}

	private void UpdateRgbPresetState()
	{
		LightingPreset? active = ActiveRgbPreset;
		foreach ((LightingPreset preset, Button tile) in _rgbPresetTiles)
			tile.Tag = ReferenceEquals(preset, active) ? "Active" : null;

		if (active is null || MatchesRgbSettings(active))
		{
			pnlRgbModified.Visibility = Visibility.Collapsed;
			return;
		}

		bool builtIn = BuiltInRgbPresets.Contains(active);
		lblRgbModified.Text = $"{active.Name} has been modified.";
		btnRgbPresetUpdate.Visibility = builtIn ? Visibility.Collapsed : Visibility.Visible;
		btnRgbPresetRestore.Content = builtIn ? "Restore defaults" : "Discard changes";
		pnlRgbModified.Visibility = Visibility.Visible;
	}

	private void SetActiveRgbPreset(string name)
	{
		if (_settings.ActiveLightingPreset == name)
			return;

		_settings.ActiveLightingPreset = name;
		SettingsStore.Save(_settings);
	}

	// Stored at once, the Save button of the settings dialog is for the app settings.
	private void SaveRgbPreset(string name)
	{
		if (name.Length == 0 || cmbRgbMode.SelectedItem is not RgbModeOption mode)
			return;

		if (BuiltInRgbPresets.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
		{
			lblRgbStatus.Text = "A built-in preset has this name, choose another one.";
			return;
		}

		var preset = new LightingPreset(name, mode.Value,
			mode.Has(RgbUses.Color) ? _rgbColors[0] : _rgbConfirmed[0],
			mode.Has(RgbUses.Color2) ? _rgbColors[1] : _rgbConfirmed[1],
			(int)sldRgbSpeed.Value, RgbDirection(), (int)sldRgbBrightness.Value);
		if (RgbConfig.BuildCommand(mode.FirmwareMode, preset.Color,preset.Color2, preset.Speed, preset.Direction, preset.Brightness ?? 0, "1") is null)
		{
			lblRgbStatus.Text = "Enter a color such as ff8800.";
			return;
		}

		// The same name replaces the preset in its place.
		List<LightingPreset> presets = [.. _settings.LightingPresets];
		int index = presets.FindIndex(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
		if (index < 0)
			presets.Add(preset);
		else
			presets[index] = preset;

		_settings.ActiveLightingPreset = name;
		StoreRgbPresets([.. presets]);
		txtRgbPresetName.Clear();
		lblRgbStatus.Text = $"Preset \"{name}\" saved.";
	}

	private void DeleteRgbPreset(LightingPreset preset)
	{
		if (MessageBox.Show(this, $"Delete the preset \"{preset.Name}\"?", "Fan controller", MessageBoxButton.YesNo,
			    MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
			return;

		if (ReferenceEquals(preset, ActiveRgbPreset))
			_settings.ActiveLightingPreset = "";
		StoreRgbPresets(_settings.LightingPresets.Where(p => !ReferenceEquals(p, preset)).ToArray());
	}

	private void StoreRgbPresets(LightingPreset[] presets)
	{
		_settings.LightingPresets = presets;
		SettingsStore.Save(_settings);
		ShowRgbPresets();
	}

	private void btnRgbPresetRestore_Click(object sender, RoutedEventArgs e)
	{
		if (ActiveRgbPreset is { } preset)
			ApplyRgbPreset(preset);
	}

	private void btnRgbPresetUpdate_Click(object sender, RoutedEventArgs e)
	{
		if (ActiveRgbPreset is { } preset)
			SaveRgbPreset(preset.Name);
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
