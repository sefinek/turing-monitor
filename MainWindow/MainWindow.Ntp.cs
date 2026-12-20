using System.Windows.Controls;
using TuringMonitor.Devices;
using TuringMonitor.Logging;

namespace TuringMonitor;

public partial class MainWindow
{
	private const string NtpHint = "Used by the controller on Wi-Fi. Up to 3 host names, separated by spaces. Empty restores the default.";

	private void LoadNtpServers()
	{
		txtNtpServers.Text = NtpServers.Resolve(_settings.NtpServers);
	}

	// The default is not stored, so it keeps following the region.
	private void ReadNtpServers()
	{
		if (string.IsNullOrWhiteSpace(txtNtpServers.Text))
			_settings.NtpServers = "";
		else if (NtpServers.TryNormalize(txtNtpServers.Text, out string servers))
			_settings.NtpServers = servers == NtpServers.Default ? "" : servers;
		else
			AppLog.Warn("Invalid time server list, the previous one is kept");

		LoadNtpServers();
	}

	private void txtNtpServers_TextChanged(object sender, TextChangedEventArgs e)
	{
		bool valid = string.IsNullOrWhiteSpace(txtNtpServers.Text) || NtpServers.TryNormalize(txtNtpServers.Text, out _);
		lblNtpHint.Text = valid ? NtpHint : "Invalid list. Enter up to 3 host names, such as pool.ntp.org.";
	}
}
