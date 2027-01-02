using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using NuGet.Versioning;
using TuringMonitor.Charts;
using TuringMonitor.Configuration;
using TuringMonitor.Devices;
using TuringMonitor.Logging;

namespace TuringMonitor;

public partial class MainWindow
{
	private const int MaxFanLines = 200;
	private const int MaxPausedFanLines = 2000;
	internal const string FanDisabledMessage = "The fan controller is off. Select its port and save.";

	private readonly Queue<string> _fanLines = new();
	private int _linesSinceRebuild;
	private List<FanSample> _historySamples = new();
	private FanHistoryWindow? _historyWindow;
	private CancellationTokenSource? _historyDownload;
	private bool _serialHistoryExpected;
	private bool _stateRequested;
	private bool _versionRequested;

	// Called on the monitor thread. History rows feed the charts only, there can be tens of thousands.
	private void OnFanLine(string line)
	{
		if (line.StartsWith(FanHistory.Prefix, StringComparison.Ordinal))
		{
			if (line == FanHistory.Begin)
			{
				Interlocked.Exchange(ref _historySamples, new List<FanSample>());
			}
			else if (line.StartsWith(FanHistory.End, StringComparison.Ordinal))
			{
				List<FanSample> samples = Interlocked.Exchange(ref _historySamples, new List<FanSample>());
				Dispatcher.BeginInvoke(() => ShowSerialHistory(samples));
			}
			else if (FanHistory.TryParse(line) is { } sample)
			{
				_historySamples.Add(sample);
			}

			return;
		}

		// Holds the password, so it stays out of the serial monitor.
		if (line.StartsWith(WifiConfig.Prefix, StringComparison.Ordinal))
		{
			if (WifiConfig.TryParse(line) is { } config)
				Dispatcher.BeginInvoke(() => ShowWifiConfig(config));
			return;
		}

		// A restart can follow a factory reset, which also resets the lighting.
		if (line == "BOOT")
		{
			Dispatcher.BeginInvoke(() =>
			{
				lightingPanel.RequestConfig();
				_service.SendFanCommand(FanStats.Request);
			});
		}

		if (FanStats.TryParse(line) is { } stats)
			Dispatcher.BeginInvoke(() => ShowFanStats(stats));

		if (RgbConfig.TryParse(line) is { } rgb)
			Dispatcher.BeginInvoke(() => lightingPanel.ShowConfig(rgb));
		else if (line.StartsWith(RgbConfig.Rejected, StringComparison.Ordinal))
			Dispatcher.BeginInvoke(() => lightingPanel.ShowRejected());

		if (FanFirmware.TryParse(line) is { } version)
		{
			Dispatcher.BeginInvoke(() =>
			{
				ShowFirmware(version);
				// Also asked for every 30 s, so it is listed only when typed.
				if (_versionRequested)
					AppendFanLine(line);
				_versionRequested = false;
			});
			return;
		}

		Dispatcher.BeginInvoke(() => AppendFanLine(line));
	}

	private void ApplyFanSettings(MonitorSettings settings)
	{
		if (_service.ConfigureFans(settings))
		{
			ResetFirmware();
			ResetFanStats();
		}
	}

	private void ShowSerialHistory(IReadOnlyList<FanSample> samples)
	{
		if (_serialHistoryExpected && _historyWindow is not null)
			_historyWindow.ShowSamples(samples, "USB");
		else
			AppendFanLine($"{samples.Count} history samples received, open History charts to see them.");

		_serialHistoryExpected = false;
	}

	private void ShowFirmware(SemanticVersion version)
	{
		lblFirmware.Text = FanFirmware.Describe(version);
		lblFirmware.Foreground = FanFirmware.IsCompatible(version) ? Brushes.LimeGreen : Brushes.Orange;

		// Covers a controller connected without restarting, which sends no BOOT line.
		if (FanFirmware.IsCompatible(version) && !pnlFanStats.IsEnabled)
			_service.SendFanCommand(FanStats.Request);
	}

	private void ResetFirmware()
	{
		lblFirmware.Text = $"Firmware: not connected. This app needs version {FanFirmware.RequiredVersion}.";
		lblFirmware.Foreground = (Brush)FindResource("MutedBrush");
	}

	private void btnFanHistory_Click(object sender, RoutedEventArgs e)
	{
		if (_historyWindow is not null)
		{
			_historyWindow.Activate();
			return;
		}

		_historyWindow = new FanHistoryWindow(RequestHistory) { Owner = this };
		_historyWindow.Closed += (_, _) =>
		{
			_historyDownload?.Cancel();
			_historyWindow = null;
		};
		_historyWindow.ShowStats(_fanStats);
		_service.SendFanCommand(FanStats.Request);
		_historyWindow.Show();
	}

	// Wi-Fi is much faster than the serial line, which stays as the fallback.
	private bool RequestHistory(int minutes)
	{
		_historyDownload?.Cancel();
		_serialHistoryExpected = false;

		if (!IPAddress.TryParse(_wifiAddress, out IPAddress? address))
			return RequestSerialHistory(minutes);

		_historyDownload = new CancellationTokenSource();
		DownloadHistory(address, minutes, _historyDownload.Token);
		return true;
	}

	private async void DownloadHistory(IPAddress address, int minutes, CancellationToken token)
	{
		try
		{
			IReadOnlyList<FanSample> samples = await FanHistoryDownload.GetAsync(address, minutes, token);
			if (!token.IsCancellationRequested)
				_historyWindow?.ShowSamples(samples, "Wi-Fi");
		}
		catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or OperationCanceledException)
		{
			if (token.IsCancellationRequested)
				return;

			AppLog.Warn($"Failed to download the fan history over Wi-Fi: {ex.Message}");
			if (!RequestSerialHistory(minutes))
				_historyWindow?.ShowUnavailable();
		}
	}

	private bool RequestSerialHistory(int minutes)
	{
		// Rows of an interrupted or replaced request must not mix with the new ones.
		Interlocked.Exchange(ref _historySamples, new List<FanSample>());
		_serialHistoryExpected = true;
		return _service.SendFanCommand(minutes == 0 ? "log all" : $"log {minutes}");
	}

	private void AppendFanLine(string line)
	{
		// The controller sends its state every second, which would bury everything else.
		if (line.StartsWith("STATE ", StringComparison.Ordinal) && btnFanState.IsChecked != true)
		{
			if (!_stateRequested)
				return;
			_stateRequested = false;
		}

		_fanLines.Enqueue(line);
		while (_fanLines.Count > MaxFanLines)
			_fanLines.Dequeue();

		// A hidden box is filled when it shows up again. Replacing the text would also drop a selection being copied.
		if (!txtFanLog.IsVisible || txtFanLog.SelectionLength > 0)
			return;

		// Appending leaves the view where it is, while rebuilding would move the lines under the reader.
		if (btnFanAutoScroll.IsChecked != true && ++_linesSinceRebuild < MaxPausedFanLines && txtFanLog.Text.Length > 0)
			txtFanLog.AppendText(Environment.NewLine + line);
		else
			ShowFanLines();
	}

	private void btnFanAutoScroll_Checked(object sender, RoutedEventArgs e)
	{
		// Also raised while the markup loads, before the box exists.
		if (txtFanLog is not null)
			ShowFanLines();
	}

	private void txtFanLog_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		if (txtFanLog.IsVisible)
			ShowFanLines();
	}

	private void ShowFanLines()
	{
		_linesSinceRebuild = 0;
		double offset = txtFanLog.VerticalOffset;
		txtFanLog.Text = string.Join(Environment.NewLine, _fanLines);
		if (btnFanAutoScroll.IsChecked == true)
			txtFanLog.ScrollToEnd();
		else
			txtFanLog.ScrollToVerticalOffset(offset);
	}

	private void btnFanClearHistory_Click(object sender, RoutedEventArgs e)
	{
		ConfirmFanCommand("log clear", "Erase the history recorded by the fan controller?");
	}

	private void btnFanFactoryReset_Click(object sender, RoutedEventArgs e)
	{
		ConfirmFanCommand("factory reset",
			"Erase the history and all settings of the fan controller, including Wi-Fi?\n\nThe fan curve and time servers saved in this app are sent to it again.");
	}

	private void ConfirmFanCommand(string command, string question)
	{
		if (MessageBox.Show(this, question, "Fan controller", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
			return;

		if (!_service.SendFanCommand(command))
			AppendFanLine(FanDisabledMessage);
	}

	private void txtFanCommand_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key != Key.Enter)
			return;

		e.Handled = true;
		SendFanCommand();
	}

	private void btnFanSend_Click(object sender, RoutedEventArgs e)
	{
		SendFanCommand();
	}

	private void SendFanCommand()
	{
		string command = txtFanCommand.Text.Trim();
		if (command.Length == 0)
			return;

		string[] words = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		string name = words[0].ToLowerInvariant();

		// The app needs the readings, so these two only show and hide them here.
		if (name is "watch" or "quiet")
		{
			btnFanState.IsChecked = name == "watch";
			AppendFanLine(name == "watch" ? "STATE lines are shown." : "STATE lines are hidden.");
			txtFanCommand.Clear();
			return;
		}

		if (!_service.SendFanCommand(command))
		{
			AppendFanLine(FanDisabledMessage);
			return;
		}

		_stateRequested = name == "status";
		_versionRequested = name == "version";
		if (name == "log")
			_serialHistoryExpected = false;
		if (name is "curve" or "ntp" && words.Length > 1)
			AppendFanLine($"The app sends its own {(name == "curve" ? "fan curve" : "time servers")} again within 30 s, change them in the {(name == "curve" ? "Cooling" : "Wi-Fi")} tab.");
		txtFanCommand.Clear();
	}
}
