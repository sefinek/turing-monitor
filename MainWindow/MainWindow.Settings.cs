using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Microsoft.Win32;
using TuringMonitor.Configuration;
using TuringMonitor.Display;
using TuringMonitor.Logging;
using TuringMonitor.Platform;
using TuringMonitor.Rendering;
using TuringMonitor.Theme;
using Orientation = TuringMonitor.Display.Orientation;

namespace TuringMonitor;

public partial class MainWindow
{
	private const string FanPortOff = "Off";
	private bool _pendingUpdate;
	private DispatcherTimer? _settingsSaveTimer;

	private void InitializeOptionLists(List<ThemeItem> themes)
	{
		cmbOrientation.ItemsSource = new[]
		{
			new OrientationOption("Landscape", Orientation.Landscape),
			new OrientationOption("Portrait", Orientation.Portrait),
			new OrientationOption("Landscape (flipped)", Orientation.ReverseLandscape),
			new OrientationOption("Portrait (flipped)", Orientation.ReversePortrait)
		};
		cmbOrientation.SelectedIndex = 0;

		cmbInterval.ItemsSource = new[]
		{
			new IntervalOption("1 second", 1000),
			new IntervalOption("2 seconds", 2000),
			new IntervalOption("3 seconds", 3000),
			new IntervalOption("5 seconds", 5000)
		};

		cmbLocale.ItemsSource = new[]
		{
			new LocaleOption("System default", ""),
			new LocaleOption("English", "en-US"),
			new LocaleOption("Polski", "pl-PL")
		};

		cmbLinkSpeed.ItemsSource = new[]
		{
			new LinkSpeedOption("Auto-detect", 0),
			new LinkSpeedOption("100 Mb/s", 100),
			new LinkSpeedOption("1000 Mb/s", 1000),
			new LinkSpeedOption("2500 Mb/s", 2500)
		};

		cmbUnits.ItemsSource = new[]
		{
			new UnitsOption("Bytes (KB/s, MB/s)", "bytes"),
			new UnitsOption("Bits (Kbit/s, Mbit/s)", "bits")
		};

		var nics = new List<NetInterfaceOption> { new("Auto (busiest)", "") };
		try
		{
			foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
			{
				if (ni.OperationalStatus != OperationalStatus.Up)
					continue;
				if (ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
					continue;
				nics.Add(new NetInterfaceOption(ni.Name, ni.Id));
			}
		}
		catch (Exception ex)
		{
			AppLog.Warn($"Failed to list network interfaces: {ex.Message}");
		}

		cmbNetInterface.ItemsSource = nics;

		var disks = new List<DiskOption> { new("System drive", "") };
		try
		{
			foreach (DriveInfo drive in DriveInfo.GetDrives())
			{
				// DriveType first: IsReady can block on optical drives and disconnected network shares.
				if (drive is { DriveType: DriveType.Fixed, IsReady: true })
					disks.Add(new DiskOption(drive.Name.TrimEnd('\\'), drive.Name));
			}
		}
		catch (Exception ex)
		{
			AppLog.Warn($"Failed to list drives: {ex.Message}");
		}

		cmbDisk.ItemsSource = disks;

		cmbPhotoAnimation.ItemsSource = new[]
		{
			new AnimationOption("Dots", "dots"),
			new AnimationOption("Paw prints", "paws"),
			new AnimationOption("None", "none")
		};

		cmbTheme.ItemsSource = themes;
	}

	// Safe off the UI thread: reads the theme folders only, so startup can overlap it with loading the XAML.
	private static List<ThemeItem> ListThemeItems()
	{
		var themes = new List<ThemeItem>
		{
			new("Built-in dashboard 1", true, DashboardRenderer.ClassicStyle),
			new("Built-in dashboard 2", true, DashboardRenderer.LargeStyle)
		};
		themes.AddRange(ResourceLocator.ListThemes().ToArray()
			.AsParallel().AsOrdered()
			.Select(name => new ThemeItem(name, IsThemeCompatible(name))));
		return themes;
	}

	private void btnSettings_Click(object sender, RoutedEventArgs e)
	{
		EnsureEnvironment();
		UpdateDateTimePreview();
		settingsOverlay.Visibility = Visibility.Visible;
		UpdateSaveButton();
		// Focusable only once laid out, otherwise the keyboard stays on the window behind.
		Dispatcher.BeginInvoke(DispatcherPriority.Input, () => (tabSettings.SelectedItem as TabItem)?.Focus());
	}

	// Closing without saving discards the edits, so they do not reappear or get saved later.
	private void btnSettingsClose_Click(object sender, RoutedEventArgs e)
	{
		settingsOverlay.Visibility = Visibility.Collapsed;
		btnSettings.Focus();
		LoadSettingsForm();
	}

	private void dateTimeFormat_Changed(object sender, RoutedEventArgs e)
	{
		UpdateDateTimePreview();
	}

	private void UpdateDateTimePreview()
	{
		if (lblDatePreview is null || txtDateFormat is null)
			return;

		CultureInfo culture = DashboardRenderer.ResolveCulture((cmbLocale.SelectedItem as LocaleOption)?.Culture ?? "");
		DateTime now = DateTime.Now;
		lblTimePreview.Text = DashboardRenderer.FormatTime(now, txtTimeFormat.Text, culture);
		lblDatePreview.Text = DashboardRenderer.FormatDate(now, txtDateFormat.Text, culture);
	}

	private void btnFolder_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			string dir = SettingsStore.DataDirectory;
			Directory.CreateDirectory(dir);
			Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
		}
		catch (Exception ex)
		{
			AppLog.Error(ex, "Failed to open data folder");
		}
	}

	private void btnLogsFolder_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			string dir = Path.Combine(SettingsStore.DataDirectory, "logs");
			Directory.CreateDirectory(dir);
			Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
		}
		catch (Exception ex)
		{
			AppLog.Error(ex, "Failed to open logs folder");
		}
	}

	private void btnPhotoFolder_Click(object sender, RoutedEventArgs e)
	{
		var dialog = new OpenFolderDialog { Title = "Choose a folder with photos" };
		if (Directory.Exists(txtPhotoFolder.Text))
			dialog.InitialDirectory = txtPhotoFolder.Text;
		if (dialog.ShowDialog(this) == true)
			txtPhotoFolder.Text = dialog.FolderName;
	}

	private void btnEditCaptions_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			string path = CaptionFiles.EnsureExists(SettingsStore.DataDirectory, (string)((Button)sender).Tag);
			// Going through Explorer keeps the editor unelevated when the app itself runs as administrator.
			Process.Start("explorer.exe", $"\"{path}\"");
		}
		catch (Exception ex)
		{
			AppLog.Error(ex, "Failed to open the captions file");
		}
	}

	private void btnRefresh_Click(object sender, RoutedEventArgs e)
	{
		RefreshPorts();
		AppLog.Info("COM ports refreshed");
	}

	private void btnSaveSettings_Click(object sender, RoutedEventArgs e)
	{
		_settings.ComPort = cmbPort.SelectedItem as string ?? "AUTO";
		_settings.Brightness = (int)sldBrightness.Value;
		_settings.Orientation = (cmbOrientation.SelectedItem as OrientationOption)?.Value ?? Orientation.Landscape;
		_settings.ThemeName = SelectedThemeName();
		ReadSettingsForm(_settings);
		LoadNtpServers();

		SettingsStore.Save(_settings);
		AppLog.Info("Settings saved");
		ApplyFanSettings(_settings);
		settingsOverlay.Visibility = Visibility.Collapsed;
		btnSettings.Focus();
		MarkPending();

		ApplyAutostart(_settings.Autostart, _settings.AutostartAsAdmin);
	}

	// The fields of the dialog only, the controls of the main window are saved as soon as they change.
	private void ReadSettingsForm(MonitorSettings target)
	{
		target.ResetOnStartup = chkResetOnStartup.IsChecked == true;
		target.StartMinimized = chkStartMinimized.IsChecked == true;
		target.StartMonitoringOnLaunch = chkAutoStartMonitor.IsChecked == true;
		target.IntervalMs = (cmbInterval.SelectedItem as IntervalOption)?.Ms ?? 1000;
		target.Autostart = chkAutostart.IsChecked == true;
		target.AutostartAsAdmin = target.Autostart && chkAutostartAdmin.IsChecked == true;
		target.TimeFormat = txtTimeFormat.Text;
		target.DateFormat = txtDateFormat.Text;
		target.DateCulture = (cmbLocale.SelectedItem as LocaleOption)?.Culture ?? "";
		target.NetLinkMbps = (cmbLinkSpeed.SelectedItem as LinkSpeedOption)?.Mbps ?? 0;
		target.NetUnits = (cmbUnits.SelectedItem as UnitsOption)?.Value ?? "bytes";
		target.NetInterface = (cmbNetInterface.SelectedItem as NetInterfaceOption)?.Id ?? "";
		target.DiskDrive = (cmbDisk.SelectedItem as DiskOption)?.Root ?? "";
		target.FanControllerPort = cmbFanPort.SelectedItem is string fanPort && fanPort != FanPortOff ? fanPort : "";
		target.FanCurve = ReadFanCurve();
		target.NtpServers = ReadNtpServers();
		target.ExitWhenNoEthernet = chkExitWhenNoEthernet.IsChecked == true;
		target.ExitWhenAway = chkExitWhenAway.IsChecked == true;
		target.AutoReconnect = chkAutoReconnect.IsChecked == true;
		target.CheckForUpdates = chkCheckForUpdates.IsChecked == true;
		target.PhotoFolder = txtPhotoFolder.Text.Trim();
		target.PhotoAnimation = (cmbPhotoAnimation.SelectedItem as AnimationOption)?.Value ?? "dots";
		target.PhotosOnLock = chkPhotosOnLock.IsChecked == true;
		target.PhotosOnStop = chkPhotosOnStop.IsChecked == true;
		target.CatCaptions = chkCatCaptions.IsChecked == true;
	}

	// The changes of any field reach the tab control, so new fields need no handler of their own.
	private void WatchSettingsForm()
	{
		RoutedEventHandler toggled = (_, _) => UpdateSaveButton();
		tabSettings.AddHandler(ToggleButton.CheckedEvent, toggled);
		tabSettings.AddHandler(ToggleButton.UncheckedEvent, toggled);
		tabSettings.AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler((_, _) => UpdateSaveButton()));
		tabSettings.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => UpdateSaveButton()), true);
		fanCurveEditor.PointsChanged += UpdateSaveButton;
		tabSettings.SelectionChanged += (_, e) =>
		{
			// The pages share one scroll viewer, and combo boxes inside them raise this event too.
			if (ReferenceEquals(e.OriginalSource, tabSettings))
				(tabSettings.Template?.FindName("pageScroll", tabSettings) as ScrollViewer)?.ScrollToTop();
		};
	}

	private void UpdateSaveButton()
	{
		if (settingsOverlay.Visibility != Visibility.Visible)
			return;

		MonitorSettings edited = _settings.Clone();
		ReadSettingsForm(edited);
		btnSaveSettings.IsEnabled = JsonSerializer.Serialize(edited) != JsonSerializer.Serialize(_settings);
	}

	private void ApplyAutostart(bool enabled, bool asAdmin)
	{
		chkAutostart.IsEnabled = false;
		chkAutostartAdmin.IsEnabled = false;

		Task.Run(() =>
		{
			try
			{
				AutostartManager.SetEnabled(enabled, asAdmin);
				AppLog.Info(enabled
					? $"Autostart: enabled ({(asAdmin ? "as administrator" : "normal")})"
					: "Autostart: disabled");
			}
			catch (Exception ex)
			{
				AppLog.Error(ex, "Failed to update autostart");
			}
			finally
			{
				Dispatcher.BeginInvoke(RefreshAutostartUi);
			}
		});
	}

	private async void RefreshAutostartUi()
	{
		chkAutostart.IsEnabled = false;
		chkAutostartAdmin.IsEnabled = false;

		(bool enabled, bool asAdmin) = await Task.Run(() =>
		{
			bool admin = AutostartManager.IsAdminEnabled();
			return (admin || AutostartManager.IsEnabled(), admin);
		});

		if (_settings.Autostart != enabled || _settings.AutostartAsAdmin != asAdmin)
		{
			_settings.Autostart = enabled;
			_settings.AutostartAsAdmin = asAdmin;
			SettingsStore.Save(_settings);
		}

		chkAutostart.IsChecked = enabled;
		chkAutostart.IsEnabled = true;
		chkAutostartAdmin.IsChecked = asAdmin;
		chkAutostartAdmin.IsEnabled = enabled;
		// The stored value may have changed without any field doing so.
		UpdateSaveButton();
	}

	private void chkAutostart_CheckedChanged(object sender, RoutedEventArgs e)
	{
		chkAutostartAdmin.IsEnabled = chkAutostart.IsChecked == true;
		if (chkAutostart.IsChecked != true)
			chkAutostartAdmin.IsChecked = false;
	}

	private void ApplySettingsToUi()
	{
		if (!string.IsNullOrEmpty(_settings.ComPort))
			cmbPort.SelectedItem = _settings.ComPort;
		cmbPort.SelectedItem ??= "AUTO";

		sldBrightness.Value = _settings.Brightness;

		SelectOrDefault<OrientationOption>(cmbOrientation, o => o.Value == _settings.Orientation);

		LoadSettingsForm();
		RefreshAutostartUi();

		// A missing theme falls back to the dashboard chosen last.
		ThemeItem[] items = cmbTheme.Items.OfType<ThemeItem>().ToArray();
		cmbTheme.SelectedItem = items.FirstOrDefault(t => !t.IsDashboard && t.Name == _settings.ThemeName)
		                        ?? items.FirstOrDefault(t => t.DashboardStyle == _settings.DashboardStyle)
		                        ?? items.First(t => t.DashboardStyle == DashboardRenderer.LargeStyle);

		if (_settings.StartMinimized)
			WindowState = WindowState.Minimized;
	}

	// The fields of the settings dialog.
	private void LoadSettingsForm()
	{
		chkResetOnStartup.IsChecked = _settings.ResetOnStartup;
		chkStartMinimized.IsChecked = _settings.StartMinimized;
		chkAutostart.IsChecked = _settings.Autostart;
		chkAutostartAdmin.IsChecked = _settings.AutostartAsAdmin;
		chkAutoStartMonitor.IsChecked = _settings.StartMonitoringOnLaunch;
		chkExitWhenNoEthernet.IsChecked = _settings.ExitWhenNoEthernet;
		chkExitWhenAway.IsChecked = _settings.ExitWhenAway;
		chkAutoReconnect.IsChecked = _settings.AutoReconnect;
		chkCheckForUpdates.IsChecked = _settings.CheckForUpdates;
		txtPhotoFolder.Text = _settings.PhotoFolder;
		SelectOrDefault<AnimationOption>(cmbPhotoAnimation, a => a.Value == _settings.PhotoAnimation);
		chkPhotosOnLock.IsChecked = _settings.PhotosOnLock;
		chkPhotosOnStop.IsChecked = _settings.PhotosOnStop;
		chkCatCaptions.IsChecked = _settings.CatCaptions;

		txtTimeFormat.Text = _settings.TimeFormat;
		txtDateFormat.Text = _settings.DateFormat;

		SelectOrDefault<IntervalOption>(cmbInterval, i => i.Ms == _settings.IntervalMs);
		SelectOrDefault<LocaleOption>(cmbLocale, l => l.Culture == _settings.DateCulture);
		SelectOrDefault<LinkSpeedOption>(cmbLinkSpeed, l => l.Mbps == _settings.NetLinkMbps);
		SelectOrDefault<UnitsOption>(cmbUnits, u => u.Value == _settings.NetUnits);

		SelectOrDefault<NetInterfaceOption>(cmbNetInterface, n => n.Id == _settings.NetInterface);
		_settings.NetInterface = (cmbNetInterface.SelectedItem as NetInterfaceOption)?.Id ?? "";

		SelectOrDefault<DiskOption>(cmbDisk, d => d.Root == _settings.DiskDrive);
		_settings.DiskDrive = (cmbDisk.SelectedItem as DiskOption)?.Root ?? "";

		LoadFanPorts();
		LoadFanCurve(_settings.FanCurve);
		// Written the way the editor does, so an untouched curve does not count as a change.
		_settings.FanCurve = ReadFanCurve();
		LoadNtpServers();
	}

	// A saved port stays on the list while the controller is unplugged, so saving does not turn it off.
	private void LoadFanPorts()
	{
		var items = new List<string> { FanPortOff };
		items.AddRange(cmbPort.Items.OfType<string>().Where(p => p != "AUTO"));
		if (_settings.FanControllerPort.Length > 0 && !items.Contains(_settings.FanControllerPort))
			items.Add(_settings.FanControllerPort);

		cmbFanPort.ItemsSource = items;
		cmbFanPort.SelectedItem = _settings.FanControllerPort.Length > 0 ? _settings.FanControllerPort : FanPortOff;
	}

	private static void SelectOrDefault<T>(ComboBox combo, Func<T, bool> predicate) where T : class
	{
		combo.SelectedItem = combo.Items.OfType<T>().FirstOrDefault(predicate) ?? combo.Items[0];
	}

	private static List<string> ListPorts()
	{
		var items = new List<string> { "AUTO" };
		try
		{
			foreach (SerialPortLocator.SerialDevice device in SerialPortLocator.EnumerateSerialDevices())
				items.Add(device.PortName);
		}
		catch (Exception ex)
		{
			AppLog.Warn($"Failed to list COM ports: {ex.Message}");
		}

		return items;
	}

	private void RefreshPorts(List<string>? preloaded = null)
	{
		List<string> items = preloaded ?? ListPorts();
		string? current = cmbPort.SelectedItem as string;
		cmbPort.ItemsSource = items;
		cmbPort.SelectedItem = current is not null && items.Contains(current) ? current : "AUTO";
	}

	// A snapshot, so later edits do not change a running session. Port and theme come from the lists,
	// which fall back to a default when the saved value no longer exists.
	private MonitorSettings BuildSettings()
	{
		MonitorSettings settings = _settings.Clone();
		settings.ComPort = cmbPort.SelectedItem as string ?? "AUTO";
		settings.ThemeName = SelectedThemeName();
		settings.DashboardStyle = SelectedDashboardStyle();
		return settings;
	}

	private string SelectedThemeName()
	{
		return cmbTheme.SelectedItem is ThemeItem { IsDashboard: false } item ? item.Name : string.Empty;
	}

	private int SelectedDashboardStyle()
	{
		return cmbTheme.SelectedItem is ThemeItem { IsDashboard: true } item ? item.DashboardStyle : _settings.DashboardStyle;
	}

	private static bool IsThemeCompatible(string name)
	{
		try
		{
			(int w, int h) = ThemeConfig.QuickCanvasSize(name);
			return Math.Min(w, h) == 320 && Math.Max(w, h) == 480;
		}
		catch
		{
			return false;
		}
	}

	private void cmbOrientation_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (!IsLoaded)
			return;
		_settings.Orientation = (cmbOrientation.SelectedItem as OrientationOption)?.Value ?? Orientation.Landscape;
		SettingsStore.Save(_settings);
		MarkPending();
	}

	private void cmbTheme_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (!IsLoaded)
			return;
		_settings.ThemeName = SelectedThemeName();
		_settings.DashboardStyle = SelectedDashboardStyle();
		SettingsStore.Save(_settings);
		AppLog.Info(string.IsNullOrEmpty(_settings.ThemeName)
			? $"Theme: built-in dashboard {_settings.DashboardStyle} (press Start/Update to apply)"
			: $"Theme: {_settings.ThemeName} (press Start/Update to apply)");

		ShowThemePreview();
		MarkPending();
		UpdateControlState();
	}

	private void cmbPort_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (!IsLoaded)
			return;
		_settings.ComPort = cmbPort.SelectedItem as string ?? "AUTO";
		SettingsStore.Save(_settings);
		MarkPending();
	}

	private void sldBrightness_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		if (lblBrightness is not null)
			lblBrightness.Text = $"{(int)e.NewValue}%";
		_service.SetBrightness((int)e.NewValue);

		if (!IsLoaded)
			return;
		_settings.Brightness = (int)e.NewValue;
		ScheduleSettingsSave();
	}

	// A dragged slider changes many times a second, so the file is written once it settles.
	private void ScheduleSettingsSave()
	{
		_settingsSaveTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(500), DispatcherPriority.Background,
			(_, _) => FlushSettingsSave(), Dispatcher);
		_settingsSaveTimer.Stop();
		_settingsSaveTimer.Start();
	}

	private void FlushSettingsSave()
	{
		if (_settingsSaveTimer is not { IsEnabled: true })
			return;

		_settingsSaveTimer.Stop();
		SettingsStore.Save(_settings);
	}

	private void MarkPending()
	{
		if (!_service.IsRunning)
			return;
		_pendingUpdate = true;
		UpdateControlState();
	}

	private void UpdateControlState()
	{
		bool running = _service.IsRunning;
		bool isDashboard = string.IsNullOrEmpty(SelectedThemeName());

		btnStop.IsEnabled = running;
		cmbPort.IsEnabled = !running;
		btnRefresh.IsEnabled = !running;
		cmbOrientation.IsEnabled = isDashboard;

		if (running && _pendingUpdate)
		{
			btnStart.IsEnabled = true;
			btnStart.Content = "Update";
		}
		else
		{
			btnStart.IsEnabled = !running;
			btnStart.Content = "Start";
		}
	}
}
