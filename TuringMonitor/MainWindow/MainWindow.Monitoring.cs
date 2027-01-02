using System.Windows;
using System.Windows.Media;
using TuringMonitor.Configuration;
using TuringMonitor.Logging;

namespace TuringMonitor;

public partial class MainWindow
{
	private void btnStart_Click(object sender, RoutedEventArgs e)
	{
		MonitorSettings settings = BuildSettings();
		_previewFrozen = false;
		_pendingUpdate = false;
		ApplyFanSettings(settings);

		if (_service.IsRunning)
		{
			AppLog.Info("Applying changes...");
			Task.Run(() =>
			{
				if (_service.Stop(false))
					_service.Start(settings);
				else
					AppLog.Warn("The previous session is still stopping - the changes were not applied. Try again.");
			});
		}
		else
		{
			_logLines.Clear();
			txtLog.Clear();
			_service.Start(settings);
		}

		UpdateControlState();
	}

	private void btnStop_Click(object sender, RoutedEventArgs e)
	{
		AppLog.Info("Disconnecting...");
		Task.Run(() => _service.Stop());
	}

	private void OnRunningChanged(bool running)
	{
		Dispatcher.BeginInvoke(() =>
		{
			statusDot.Fill = running ? Brushes.LimeGreen : (Brush)FindResource("MutedBrush");
			lblConn.Text = running ? "Connected" : "Disconnected";

			if (!running)
			{
				_pendingUpdate = false;
				_previewFrozen = false;
				ShowThemePreview();
			}

			UpdateControlState();
		});
	}
}
