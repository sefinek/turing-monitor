using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TuringMonitor.Configuration;
using TuringMonitor.Devices;

namespace TuringMonitor.Lighting;

public partial class LightingPanel
{
	// Enough LEDs for the strips of the spectrum effects to show all colors.
	private const int RgbStripSamples = 40;

	// One per effect, so whatever the controller plays has its preset.
	private static readonly LightingPreset[] RgbEffectPresets = [.. RgbCatalog.Modes.Select(m => m.ToPreset())];

	private readonly Dictionary<string, (Button Tile, Border Strip)> _rgbPresetTiles = new(StringComparer.OrdinalIgnoreCase);
	private RgbCategory _rgbCategory = RgbCategory.Argb;
	private bool _rgbCategoryShown;

	private static RgbModeOption? RgbModeOf(string value)
	{
		return RgbCatalog.Modes.FirstOrDefault(m => m.Value == value);
	}

	private void ShowRgbPresets()
	{
		_rgbPresetTiles.Clear();
		pnlRgbGallery.Children.Clear();

		(IEnumerable<LightingPreset> presets, bool removable) = _rgbCategory switch
		{
			RgbCategory.Rgb => (RgbEffectPresets.Where(p => p.Mode != "off" && RgbModeOf(p.Mode)?.Addressable == false), false),
			RgbCategory.Argb => (RgbEffectPresets.Where(p => RgbModeOf(p.Mode)?.Addressable == true), false),
			RgbCategory.Themes => (RgbCatalog.Themes, false),
			_ => (_presets.Own, true)
		};
		foreach (LightingPreset preset in presets)
			pnlRgbGallery.Children.Add(RgbPresetTile(preset, removable));

		(_rgbCategory switch
		{
			RgbCategory.Rgb => btnRgbCategoryRgb,
			RgbCategory.Argb => btnRgbCategoryArgb,
			RgbCategory.Themes => btnRgbCategoryThemes,
			_ => btnRgbCategoryMine
		}).IsChecked = true;
		lblRgbEmpty.Visibility = pnlRgbGallery.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
		UpdateRgbPresetState();
	}

	private void btnRgbCategory_Click(object sender, RoutedEventArgs e)
	{
		_rgbCategory = ReferenceEquals(sender, btnRgbCategoryRgb) ? RgbCategory.Rgb
			: ReferenceEquals(sender, btnRgbCategoryArgb) ? RgbCategory.Argb
			: ReferenceEquals(sender, btnRgbCategoryThemes) ? RgbCategory.Themes
			: RgbCategory.Mine;
		_rgbCategoryShown = true;
		ShowRgbPresets();
	}

	// Once, later answers of the controller must not move the gallery under the pointer.
	private void ShowRgbCategoryOfActivePreset()
	{
		if (_rgbCategoryShown || _presets.Active is not { } preset || preset.Mode == "off")
			return;

		_rgbCategory = _presets.IsOwn(preset) ? RgbCategory.Mine
			: RgbCatalog.Themes.Contains(preset) ? RgbCategory.Themes
			: RgbModeOf(preset.Mode)?.Addressable == true ? RgbCategory.Argb
			: RgbCategory.Rgb;
		_rgbCategoryShown = true;
		ShowRgbPresets();
	}

	private Grid RgbPresetTile(LightingPreset preset, bool removable)
	{
		RgbModeOption? mode = RgbModeOf(preset.Mode);
		var strip = new Border { Height = 10, CornerRadius = new CornerRadius(5), Background = RgbPreviewBrush(_presets.Current(preset)) };
		var content = new StackPanel();
		content.Children.Add(strip);
		content.Children.Add(new TextBlock
		{
			Text = preset.Name,
			Margin = new Thickness(0, 6, 0, 0),
			FontSize = (double)FindResource("SecondaryFontSize"),
			HorizontalAlignment = HorizontalAlignment.Center,
			TextTrimming = TextTrimming.CharacterEllipsis
		});

		string tip = mode is null ? preset.Name : $"{preset.Name}\n{mode.Hint}";
		var tile = new Button { Style = (Style)FindResource("PresetTile"), Content = content, ToolTip = tip };
		AutomationProperties.SetName(tile, preset.Name);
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
		AutomationProperties.SetName(delete, $"Delete {preset.Name}");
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

	// Addressable effects show one moment around a fan, the others their colors over time.
	private static Brush RgbPreviewBrush(LightingPreset preset)
	{
		var stops = new GradientStopCollection();
		if (RgbModeOf(preset.Mode) is not { Value: not "off" } mode)
		{
			stops.Add(new GradientStop(Colors.Black, 0));
			return new LinearGradientBrush(stops, 0);
		}

		var frame = new RgbFrame(mode.Effect, RgbValue(preset.Color), RgbValue(preset.Color2), 0, RgbStripSamples, PreviewTemperature);
		float moment = mode.Effect is null ? 0 : RgbPreviewMoment(mode.Effect);
		bool thermal = !mode.Addressable && mode.Effect?.Timeline.All(s => s.ColorA == "t") == true;
		for (int i = 0; i < RgbStripSamples; i++)
		{
			float offset = i / (RgbStripSamples - 1f);
			int value = thermal ? (frame with { Temperature = 45 + (int)(40 * offset) }).Led(0, 0.5f)
				: mode.Addressable ? frame.Led(i, moment)
				: frame.Led(0, (i + 0.5f) / RgbStripSamples);
			stops.Add(new GradientStop(RgbMediaColor(value), offset));
		}

		return new LinearGradientBrush(stops, 0);
	}

	// A step showing both chosen colors if there is one, never in the dark half of a blink.
	private static float RgbPreviewMoment(RgbEffect effect)
	{
		RgbEffectStep step = effect.Timeline.FirstOrDefault(s => s is { ColorA: "1", ColorB: "2" }) ?? effect.Timeline[0];
		int start = effect.Timeline.TakeWhile(s => !ReferenceEquals(s, step)).Sum(s => s.Milliseconds);
		float progress = step.Blinks > 0 ? 0.25f / step.Blinks : 0.5f;
		return (start + step.Milliseconds * progress) / effect.Duration;
	}

	private void SelectRgbPreset(string name)
	{
		// A change still waiting to be sent belongs to the preset being left.
		if (_rgbSendTimer?.IsEnabled == true)
			SendRgbSettings();

		_presets.Select(name);
		UpdateRgbPresetState();
		if (_presets.Active is { } preset)
			ApplyRgbPreset(_presets.Current(preset));
	}

	private void ApplyRgbPreset(LightingPreset preset)
	{
		if (RgbModeOf(preset.Mode) is not { } mode)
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

	// Changes stay with the selected preset, so it looks the same when picked again.
	private void RememberRgbSettings(RgbModeOption mode)
	{
		var values = new LightingPreset("", mode.Value, RgbHex(_rgbColors[0]), RgbHex(_rgbColors[1]),
			(int)sldRgbSpeed.Value, RgbDirection());
		if (_presets.Remember(mode, values) is not { } changed)
			return;

		if (_rgbPresetTiles.TryGetValue(changed.Name, out (Button Tile, Border Strip) item))
			item.Strip.Background = RgbPreviewBrush(changed);
		UpdateRgbPresetState();
	}

	private static string RgbHex(string color)
	{
		return color.Trim().TrimStart('#').ToLowerInvariant();
	}

	private void UpdateRgbPresetState()
	{
		LightingPreset? active = _presets.Active;
		foreach ((string name, (Button tile, _)) in _rgbPresetTiles)
			tile.Tag = active is not null && LightingPresetLibrary.SameName(name, active.Name) ? "Active" : null;

		lblRgbName.Text = active?.Name ?? "Unknown effect";
		btnRgbPresetRestore.Visibility = active is not null && _presets.IsChanged(active) ? Visibility.Visible : Visibility.Collapsed;
	}

	// Stored at once, the Save button of the settings dialog is for the app settings.
	private void SaveRgbPreset(string name)
	{
		if (name.Length == 0 || _rgbMode is not { } mode)
			return;

		var preset = new LightingPreset(name, mode.Value,
			RgbHex(mode.Has(RgbUses.Color) ? _rgbColors[0] : _rgbConfirmed[0]),
			RgbHex(mode.Has(RgbUses.Color2) ? _rgbColors[1] : _rgbConfirmed[1]),
			(int)sldRgbSpeed.Value, RgbDirection());
		if (RgbConfig.BuildCommand(mode.FirmwareMode, preset.Color, preset.Color2, preset.Speed, preset.Direction, 0, "1") is null)
		{
			lblRgbStatus.Text = "Enter a color such as ff8800.";
			return;
		}

		if (!_presets.Add(preset))
		{
			lblRgbStatus.Text = "A built-in preset has this name, choose another one.";
			return;
		}

		_rgbCategory = RgbCategory.Mine;
		ShowRgbPresets();
		txtRgbPresetName.Clear();
		lblRgbStatus.Text = $"Preset \"{name}\" saved.";
	}

	private void DeleteRgbPreset(string name)
	{
		if (MessageBox.Show(Window.GetWindow(this)!, $"Delete the preset \"{name}\"?", "Fan controller", MessageBoxButton.YesNo,
			    MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
			return;

		bool wasActive = _presets.Active is { } active && LightingPresetLibrary.SameName(active.Name, name);
		_presets.Delete(name);
		ShowRgbPresets();
		// The fans would otherwise keep playing the deleted colors under the name of the built-in preset.
		if (wasActive && _rgbMode is { } mode)
			SelectRgbPreset(mode.Name);
	}

	private void btnRgbPresetRestore_Click(object sender, RoutedEventArgs e)
	{
		if (_presets.Active is not { } preset)
			return;

		_rgbSendTimer?.Stop();
		_presets.Restore(preset);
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

	private enum RgbCategory
	{
		Rgb,
		Argb,
		Themes,
		Mine
	}
}
