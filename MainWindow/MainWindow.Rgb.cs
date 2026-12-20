using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using TuringMonitor.Devices;

namespace TuringMonitor;

public partial class MainWindow
{
	private static readonly RgbModeOption[] RgbModeOptions =
	[
		new("off", "Off", "The lights are off."),
		new("static", "Static color", "One color on all fans.", RgbUses.Color, RgbEffects.Static),
		new("breathe", "Breathing", "Slowly fades in and out.", RgbUses.Color | RgbUses.Speed, RgbEffects.Breathing),
		new("breathe2", "Two-color breathing", "The two colors take turns breathing.", RgbUses.Color | RgbUses.Color2 | RgbUses.Speed, RgbEffects.DuoBreathing),
		new("heartbeat", "Heartbeat", "Two quick beats and a pause.", RgbUses.Color | RgbUses.Speed, RgbEffects.Heartbeat),
		new("alternate", "Alternating", "Switches between the two colors.", RgbUses.Color | RgbUses.Color2 | RgbUses.Speed, RgbEffects.Alternating),
		new("rainbow", "Rainbow", "All colors rotating around the fans.", RgbUses.Speed | RgbUses.Direction),
		new("cycle", "Color cycle", "All fans slowly change their color together.", RgbUses.Speed, RgbEffects.ColorCycle),
		new("wave", "Wave", "A smooth wave of two colors.", RgbUses.Color | RgbUses.Color2 | RgbUses.Speed | RgbUses.Direction, RgbEffects.Wave),
		new("split", "Halves", "Two rotating halves.", RgbUses.Color | RgbUses.Color2 | RgbUses.Speed | RgbUses.Direction, RgbEffects.Halves),
		new("comet", "Comet", "A rotating dot with a tail, over the second color.", RgbUses.Color | RgbUses.Color2 | RgbUses.Speed | RgbUses.Direction, RgbEffects.Comet),
		new("chase", "Chase", "Every third LED, moving.", RgbUses.Color | RgbUses.Color2 | RgbUses.Speed | RgbUses.Direction, RgbEffects.Chase),
		new("twinkle", "Twinkle", "Random sparks over the second color.", RgbUses.Color | RgbUses.Color2 | RgbUses.Speed, RgbEffects.Twinkle),
		new("fire", "Fire", "Flickering flames.", RgbUses.Speed, RgbEffects.Fire),
		new("police", "Police lights", "A light bar with fast flashes and strobes. Flashing light can be uncomfortable.", RgbUses.Color | RgbUses.Color2 | RgbUses.Speed, RgbEffects.Police),
		new("temp", "By temperature", "From blue at 45° to red at 85°, by the higher of CPU and GPU.", RgbUses.Nothing, RgbEffects.Temperature)
	];

	private static readonly string[] RgbSwatches =
		["ff0000", "ff5000", "ffb000", "ffff00", "80ff00", "00ff00", "00ff80", "00ffff", "0080ff", "0000ff", "8000ff", "ff00ff", "ff0080", "ffffff", "000000"];

	private readonly string[] _rgbColors = [RgbColor.Default, "000000"];
	private readonly string[] _rgbConfirmed = [RgbColor.Default, "000000"];
	private DispatcherTimer? _rgbSendTimer;
	private int _rgbSlot;
	private string _rgbSent = "";
	private bool _showingRgb;

	private void BuildRgbChoices()
	{
		if (cmbRgbMode.ItemsSource is not null)
			return;

		cmbRgbMode.ItemsSource = RgbModeOptions;
		ShowRgbPresets();

		foreach (string color in RgbSwatches)
		{
			var swatch = new Button { Style = (Style)FindResource("ColorSwatch"), Background = RgbBrush(color), ToolTip = color };
			swatch.Click += (_, _) =>
			{
				txtRgbColor.Text = color;
				SendRgbSettings();
			};
			pnlRgbSwatches.Children.Add(swatch);
		}
	}

	private void SetRgbColors(string color, string color2)
	{
		_rgbColors[0] = color;
		_rgbColors[1] = color2;
		ShowRgbSwatches();
		txtRgbColor.Text = _rgbColors[_rgbSlot];
	}

	private void ShowRgbSwatches()
	{
		swRgbColor1.Background = RgbBrush(_rgbColors[0]);
		swRgbColor2.Background = RgbBrush(_rgbColors[1]);
	}

	// Null while the typed color is incomplete.
	private static Brush? RgbBrush(string color)
	{
		string hex = color.Trim().TrimStart('#');
		return hex.Length == 6 && int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int value)
			? new SolidColorBrush(Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value))
			: null;
	}

	private void ShowRgbConfig(RgbConfig config)
	{
		// An older answer must not undo a change which is about to be sent.
		if (_rgbSendTimer?.IsEnabled == true)
			return;

		_showingRgb = true;
		BuildRgbChoices();
		RgbModeOption? option = RgbModeOptions.FirstOrDefault(m => config.Mode == RgbConfig.EffectMode
			? m.Effect?.Id == config.Effect
			: m.Value == config.Mode);
		cmbRgbMode.SelectedItem = option;
		if (txtRgbColor.IsKeyboardFocused)
		{
			_rgbColors[1 - _rgbSlot] = _rgbSlot == 0 ? config.Color2 : config.Color;
			ShowRgbSwatches();
		}
		else
		{
			SetRgbColors(config.Color, config.Color2);
		}

		sldRgbSpeed.Value = config.Speed;
		// Effects without a direction are sent with none, the chosen one stays for the others.
		if (option?.Has(RgbUses.Direction) == true)
			SetRgbDirection(config.Direction);
		sldRgbBrightness.Value = config.Brightness;
		if (!txtRgbCount.IsKeyboardFocused)
			txtRgbCount.Text = config.Count.ToString();
		_showingRgb = false;

		_rgbConfirmed[0] = config.Color;
		_rgbConfirmed[1] = config.Color2;
		_rgbSent = RgbConfig.BuildCommand(config.Mode, config.Color, config.Color2, config.Speed, config.Direction,
			config.Brightness, config.Count.ToString(), option?.Effect) ?? "";
		pnlRgb.IsEnabled = true;
		lblRgbStatus.Text = option is null
			? "The controller plays an effect from another version of the app. Pick one."
			: "Saved on the controller.";
		UpdateRgbPresetState();
	}

	private void cardRgb_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		if ((bool)e.NewValue)
			SendRgbCommand(RgbConfig.Request);
	}

	private void cmbRgbMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		var mode = cmbRgbMode.SelectedItem as RgbModeOption;
		lblRgbHint.Text = mode?.Hint ?? "";
		pnlRgbColor.Visibility = VisibleFor(mode, RgbUses.Color);
		pnlRgbSlots.Visibility = VisibleFor(mode, RgbUses.Color2);
		if (mode?.Has(RgbUses.Color2) != true)
			btnRgbColor1.IsChecked = true;
		pnlRgbSpeed.Visibility = VisibleFor(mode, RgbUses.Speed);
		pnlRgbDirection.Visibility = VisibleFor(mode, RgbUses.Direction);
		pnlRgbLight.Visibility = mode is null || mode.Value == "off" ? Visibility.Collapsed : Visibility.Visible;
		ScheduleRgbSend();
	}

	private static Visibility VisibleFor(RgbModeOption? mode, RgbUses uses)
	{
		return mode?.Has(uses) == true ? Visibility.Visible : Visibility.Collapsed;
	}

	private void btnRgbSlot_Checked(object sender, RoutedEventArgs e)
	{
		// Also raised while the markup loads, before the box exists.
		if (txtRgbColor is null)
			return;

		_rgbSlot = sender == btnRgbColor2 ? 1 : 0;
		txtRgbColor.Text = _rgbColors[_rgbSlot];
	}

	private void sldRgbSpeed_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		// The minimum set by the markup raises this before the label exists.
		if (lblRgbSpeed is null)
			return;

		lblRgbSpeed.Text = $"SPEED {(int)e.NewValue}";
		ScheduleRgbSend();
	}

	private int RgbDirection()
	{
		return btnRgbBounce.IsChecked == true ? 2 : btnRgbBackward.IsChecked == true ? 1 : 0;
	}

	private void SetRgbDirection(int direction)
	{
		(direction switch { 2 => btnRgbBounce, 1 => btnRgbBackward, _ => btnRgbForward }).IsChecked = true;
	}

	private void btnRgbDirection_Checked(object sender, RoutedEventArgs e)
	{
		ScheduleRgbSend();
	}

	private void sldRgbBrightness_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		lblRgbBrightness.Text = $"BRIGHTNESS {(int)e.NewValue}%";
		ScheduleRgbSend();
	}

	private void txtRgbColor_TextChanged(object sender, TextChangedEventArgs e)
	{
		_rgbColors[_rgbSlot] = txtRgbColor.Text;
		ShowRgbSwatches();
		rgbPicker.Show(txtRgbColor.Text);
	}

	private void txtRgb_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key != Key.Enter)
			return;

		e.Handled = true;
		SendRgbSettings();
	}

	private void txtRgb_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
	{
		SendRgbSettings();
	}

	private void rgbPicker_ColorChanged(string color)
	{
		txtRgbColor.Text = color;
	}

	private void rgbPicker_ColorPicked()
	{
		SendRgbSettings();
	}

	// The controller writes every change to its flash, so a dragged slider is sent once it settles.
	private void ScheduleRgbSend()
	{
		if (_showingRgb)
			return;

		UpdateRgbPresetState();
		_rgbSendTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(400), DispatcherPriority.Background,
			(_, _) => SendRgbSettings(), Dispatcher);
		_rgbSendTimer.Stop();
		_rgbSendTimer.Start();
	}

	private void SendRgbSettings()
	{
		_rgbSendTimer?.Stop();
		if (cmbRgbMode.SelectedItem is not RgbModeOption mode)
			return;

		UpdateRgbPresetState();

		string color = mode.Has(RgbUses.Color) ? _rgbColors[0] : _rgbConfirmed[0];
		string color2 = mode.Has(RgbUses.Color2) ? _rgbColors[1] : _rgbConfirmed[1];
		int direction = mode.Has(RgbUses.Direction) ? RgbDirection() : 0;
		if (RgbConfig.BuildCommand(mode.FirmwareMode, color, color2, (int)sldRgbSpeed.Value, direction,
			    (int)sldRgbBrightness.Value, txtRgbCount.Text, mode.Effect) is not { } command)
		{
			lblRgbStatus.Text = $"Enter a color such as ff8800 and 1 to {RgbConfig.MaxCount} LEDs.";
			return;
		}

		if (command == _rgbSent || !SendRgbCommand(command))
			return;

		_rgbSent = command;
		// Switching the mode before the answer must not bring the previous color back.
		_rgbConfirmed[0] = color;
		_rgbConfirmed[1] = color2;
		lblRgbStatus.Text = "Saving...";
	}

	private bool SendRgbCommand(string command)
	{
		if (_service.SendFanCommand(command))
			return true;

		lblRgbStatus.Text = FanDisabledMessage;
		return false;
	}

	[Flags]
	private enum RgbUses
	{
		Nothing = 0,
		Color = 1,
		Color2 = 2,
		Speed = 4,
		Direction = 8
	}

	private sealed record RgbModeOption(string Value, string Name, string Hint, RgbUses Uses = RgbUses.Nothing, RgbEffect? Effect = null)
	{
		public string FirmwareMode => Effect is null ? Value : RgbConfig.EffectMode;

		public bool Has(RgbUses uses)
		{
			return (Uses & uses) == uses;
		}

		public override string ToString()
		{
			return Name;
		}
	}
}
