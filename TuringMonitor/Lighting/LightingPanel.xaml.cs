using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using TuringMonitor.Charts;
using TuringMonitor.Configuration;
using TuringMonitor.Devices;
using TuringMonitor.Sensors;

namespace TuringMonitor.Lighting;

public partial class LightingPanel : UserControl
{
	private const int PreviewTemperature = 60;

	private static readonly string[] RgbSwatches =
		["ff0000", "ff5000", "ffb000", "ffff00", "80ff00", "00ff00", "00ff80", "00ffff", "0080ff", "0000ff", "8000ff", "ff00ff", "ff0080", "ffffff", "000000"];

	private readonly string[] _rgbColors = [RgbColor.Default, "000000"];
	private readonly string[] _rgbConfirmed = [RgbColor.Default, "000000"];
	private DispatcherTimer? _rgbSendTimer;
	private RgbModeOption? _rgbMode;
	private int _rgbSlot;
	private string _rgbSent = "";
	private bool _showingRgb;
	private LightingPresetLibrary _presets = null!;
	// Null when the firmware is too old to have the setting, so it is neither shown nor sent.
	private string? _rgbOrder;
	private Func<string, bool> _send = null!;
	private Func<SystemStats?> _stats = null!;

	public LightingPanel()
	{
		// The values set by the markup are not changes made by the user.
		_showingRgb = true;
		InitializeComponent();
		_showingRgb = false;

		IsVisibleChanged += (_, e) =>
		{
			if ((bool)e.NewValue)
				RequestConfig();
		};
	}

	// Has to be called before the panel is shown.
	public void Initialize(MonitorSettings settings, Func<string, bool> send, Func<SystemStats?> stats, Func<FanStatus?> fans)
	{
		rgbPreview.Fans = fans;
		_presets = new LightingPresetLibrary(settings, SettingsStore.Save);
		_send = send;
		_stats = stats;
	}

	public void ShowRejected()
	{
		// Forgotten, so the same choice can be sent again after an upload.
		_rgbSent = "";
		lblRgbStatus.Text = "The controller rejected these settings. Upload the current sketch to the ESP32.";
	}

	public void RequestConfig()
	{
		if (IsVisible)
			SendRgbCommand(RgbConfig.Request);
	}

	private void BuildRgbChoices()
	{
		if (pnlRgbSwatches.Children.Count > 0)
			return;

		ShowRgbPresets();
		rgbPreview.State = RgbPreviewState;
		cmbRgbOrder.ItemsSource = RgbConfig.Orders.Select(o => o.ToUpperInvariant()).ToArray();

		foreach (string color in RgbSwatches)
		{
			var swatch = new Button { Style = (Style)FindResource("ColorSwatch"), Background = RgbBrush(color), ToolTip = color };
			AutomationProperties.SetName(swatch, $"Color {color}");
			swatch.Click += (_, _) =>
			{
				txtRgbColor.Text = color;
				SendRgbSettings();
			};
			pnlRgbSwatches.Children.Add(swatch);
		}
	}

	private FanPreviewState? RgbPreviewState()
	{
		if (_rgbMode is not { } mode || mode.Value == "off")
			return null;

		int count = int.TryParse(txtRgbCount.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int leds)
			? Math.Clamp(leds, 1, RgbConfig.MaxCount)
			: 8;
		var frame = new RgbFrame(mode.Effect, RgbValue(_rgbColors[0]), RgbValue(_rgbColors[1]),
			mode.Has(RgbUses.Direction) ? RgbDirection() : 0, count, RgbTemperature());
		return new FanPreviewState(frame, (int)sldRgbSpeed.Value, (int)sldRgbBrightness.Value);
	}

	private int RgbTemperature()
	{
		if (_stats() is not { } stats)
			return PreviewTemperature;

		double temperature = Math.Max(stats.CpuTempAvailable ? stats.CpuTempC : 0, stats.GpuAvailable ? stats.GpuTempC : 0);
		return temperature > 0 ? (int)temperature : PreviewTemperature;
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
			? new SolidColorBrush(RgbMediaColor(value))
			: null;
	}

	private static Color RgbMediaColor(int value)
	{
		return Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
	}

	private static int RgbValue(string color)
	{
		return RgbBrush(color) is SolidColorBrush brush ? brush.Color.R << 16 | brush.Color.G << 8 | brush.Color.B : 0;
	}

	public void ShowConfig(RgbConfig config)
	{
		// An older answer must not undo a change which is about to be sent.
		if (_rgbSendTimer?.IsEnabled == true)
			return;

		_showingRgb = true;
		BuildRgbChoices();
		RgbModeOption? option = RgbCatalog.Modes.FirstOrDefault(m => config.Mode == RgbConfig.EffectMode
			? m.Effect?.Id == config.Effect
			: m.Value == config.Mode);
		SetRgbMode(option);
		_presets.Follow(option);
		_rgbOrder = config.Order;
		pnlRgbOrder.Visibility = _rgbOrder is null ? Visibility.Collapsed : Visibility.Visible;
		cmbRgbOrder.SelectedItem = _rgbOrder?.ToUpperInvariant();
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
			config.Brightness, config.Count.ToString(), option?.Effect, config.Order) ?? "";
		pnlRgb.IsEnabled = true;
		lblRgbStatus.Text = option is null
			? "The controller plays an effect from another version of the app. Pick one."
			: "Saved on the controller. Changes apply immediately.";
		ShowRgbCategoryOfActivePreset();
		UpdateRgbPresetState();
	}

	private void SetRgbMode(RgbModeOption? mode)
	{
		_rgbMode = mode;
		bool lit = mode is not null && mode.Value != "off";
		lblRgbHint.Text = mode?.Hint ?? "";
		lblRgbKind.Text = mode?.Addressable == true ? "ARGB" : "RGB";
		pnlRgbKind.Visibility = lit ? Visibility.Visible : Visibility.Collapsed;
		btnRgbOff.Visibility = lit ? Visibility.Visible : Visibility.Collapsed;
		pnlRgbLight.Visibility = lit ? Visibility.Visible : Visibility.Collapsed;
		pnlRgbAdjust.Visibility = lit ? Visibility.Visible : Visibility.Collapsed;
		pnlRgbColor.Visibility = mode?.Has(RgbUses.Color) == true || mode?.Has(RgbUses.Color2) == true
			? Visibility.Visible
			: Visibility.Collapsed;
		bool both = mode?.Has(RgbUses.Color | RgbUses.Color2) == true;
		pnlRgbSlots.Visibility = both ? Visibility.Visible : Visibility.Collapsed;
		// An effect may use only the second color, so the only slot it has gets selected.
		if (mode?.Has(RgbUses.Color) == true && !both)
			btnRgbColor1.IsChecked = true;
		else if (mode?.Has(RgbUses.Color2) == true && !both)
			btnRgbColor2.IsChecked = true;
		lblRgbColors.Text = both ? "COLORS" : mode?.Has(RgbUses.Color) == true ? "COLOR" : "BACKGROUND COLOR";
		pnlRgbSpeed.Visibility = VisibleFor(mode, RgbUses.Speed);
		pnlRgbDirection.Visibility = VisibleFor(mode, RgbUses.Direction);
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

		_rgbSlot = ReferenceEquals(sender, btnRgbColor2) ? 1 : 0;
		txtRgbColor.Text = _rgbColors[_rgbSlot];
	}

	private void cmbRgbOrder_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (_showingRgb || cmbRgbOrder.SelectedItem is not string order)
			return;

		_rgbOrder = order.ToLowerInvariant();
		SendRgbSettings();
	}

	private void btnRgbOff_Click(object sender, RoutedEventArgs e)
	{
		SelectRgbPreset(RgbCatalog.Modes[0].Name);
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
		if (_rgbMode is not { } mode)
			return;

		UpdateRgbPresetState();

		string color = mode.Has(RgbUses.Color) ? _rgbColors[0] : _rgbConfirmed[0];
		string color2 = mode.Has(RgbUses.Color2) ? _rgbColors[1] : _rgbConfirmed[1];
		int direction = mode.Has(RgbUses.Direction) ? RgbDirection() : 0;
		if (RgbConfig.BuildCommand(mode.FirmwareMode, color, color2, (int)sldRgbSpeed.Value, direction,
			    (int)sldRgbBrightness.Value, txtRgbCount.Text, mode.Effect, _rgbOrder) is not { } command)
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
		RememberRgbSettings(mode);
	}

	private bool SendRgbCommand(string command)
	{
		if (_send(command))
			return true;

		lblRgbStatus.Text = MainWindow.FanDisabledMessage;
		return false;
	}
}
