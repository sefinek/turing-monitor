using System.Diagnostics;
using System.Windows;
using TuringMonitor.Devices;
using TuringMonitor.Logging;

namespace TuringMonitor;

public partial class MainWindow
{
	private string _wifiAddress = "";

	private void ShowWifiConfig(WifiConfig config)
	{
		// Values being typed are not overwritten.
		if (!txtWifiSsid.IsKeyboardFocused)
			txtWifiSsid.Text = config.Ssid;
		if (!txtWifiPassword.IsKeyboardFocused)
			txtWifiPassword.Password = config.Password;

		_wifiAddress = config.State == WifiState.Connected ? config.Address : "";
		btnWifiOpen.IsEnabled = _wifiAddress.Length > 0;
		btnWifiOff.IsEnabled = config.State != WifiState.Off;
		lblWifiStatus.Text = config.State switch
		{
			WifiState.Connected => $"Connected: http://{config.Address}/",
			WifiState.Connecting => "Connecting... Press Refresh in a few seconds. If it stays like this, check the password.",
			_ => "Wi-Fi is off."
		};
	}

	private void cardWifi_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		if ((bool)e.NewValue)
			SendWifiCommand(WifiConfig.Request);
	}

	private void btnWifiRefresh_Click(object sender, RoutedEventArgs e)
	{
		SendWifiCommand(WifiConfig.Request);
	}

	private void btnWifiOff_Click(object sender, RoutedEventArgs e)
	{
		SendWifiCommand(WifiConfig.Disable);
	}

	private void btnWifiConnect_Click(object sender, RoutedEventArgs e)
	{
		if (WifiConfig.BuildCommand(txtWifiSsid.Text, txtWifiPassword.Password, out string error) is { } command)
			SendWifiCommand(command);
		else
			lblWifiStatus.Text = error;
	}

	private void btnWifiOpen_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			// Going through Explorer keeps the browser unelevated when the app itself runs as administrator.
			Process.Start("explorer.exe", $"http://{_wifiAddress}/");
		}
		catch (Exception ex)
		{
			AppLog.Error(ex, "Failed to open the controller page");
		}
	}

	private void SendWifiCommand(string command)
	{
		if (!_service.SendFanCommand(command))
			lblWifiStatus.Text = FanDisabledMessage;
	}
}
