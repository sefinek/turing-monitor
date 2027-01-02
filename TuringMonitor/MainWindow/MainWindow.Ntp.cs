using System.Windows.Controls;
using TuringMonitor.Devices;

namespace TuringMonitor;

public partial class MainWindow
{
	private const string NtpHint = "Used by the controller on Wi-Fi. Up to 3 host names, separated by spaces. Empty restores the default.";

	private void LoadNtpServers()
	{
		txtNtpServers.Text = NtpServers.Resolve(_settings.NtpServers);
	}

	// The default is not stored, so it keeps following the region.
	// An invalid list keeps the previous one.
	private string ReadNtpServers()
	{
		if (string.IsNullOrWhiteSpace(txtNtpServers.Text))
			return "";

		if (!NtpServers.TryNormalize(txtNtpServers.Text, out string servers))
			return _settings.NtpServers;

		return servers == NtpServers.Default ? "" : servers;
	}

	private void txtNtpServers_TextChanged(object sender, TextChangedEventArgs e)
	{
		bool valid = string.IsNullOrWhiteSpace(txtNtpServers.Text) || NtpServers.TryNormalize(txtNtpServers.Text, out _);
		lblNtpHint.Text = valid ? NtpHint : "Invalid list. Enter up to 3 host names, such as pool.ntp.org.";
	}
}
