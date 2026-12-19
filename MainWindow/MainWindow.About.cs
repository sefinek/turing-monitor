using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LibreHardwareMonitor.Hardware;
using NuGet.Versioning;
using TuringMonitor.Configuration;
using TuringMonitor.Logging;
using TuringMonitor.Platform;

namespace TuringMonitor;

public partial class MainWindow
{
	private const string RepoUrl = "https://github.com/sefinek/turing-monitor";

	private UpdateInfo? _updateInfo;
	private static string AppVersion => UpdateChecker.CurrentVersion.ToNormalizedString() + (Commit is null ? "" : $" ({Commit})");

	private static string? Commit => UpdateChecker.CurrentVersion.Metadata is { Length: >= 7 } hash ? hash[..7] : null;

	private sealed record EnvironmentEntry(string Label, string Value);

	private void InitializeVersion()
	{
		// An Image pointed at the .ico takes its first frame (16 px) and upscales it, so pick the largest one.
		BitmapFrame icon = BitmapDecoder.Create(new Uri("pack://application:,,,/app.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad)
			.Frames.MaxBy(f => f.PixelWidth)!;
		imgTitleIcon.Source = icon;
		imgAboutIcon.Source = icon;

		lblVersion.Text = $"v{AppVersion}";
		lblAboutName.Text = $"Turing Monitor {AppVersion}";
		lblUpdateStatus.Text = "System monitor for Turing Smart Screen displays.";
		lblCopyright.Text = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright;
	}

	// Built on first use: it touches several assemblies that are not needed to show the main window.
	private void EnsureEnvironment()
	{
		lstEnvironment.ItemsSource ??= CollectEnvironment();
	}

	private static EnvironmentEntry[] CollectEnvironment()
	{
		Version os = Environment.OSVersion.Version;
		return
		[
			new("Commit", Commit ?? "unknown"),
			new("Runtime", RuntimeInformation.FrameworkDescription),
			new("Operating system", $"Windows {(os.Build >= 22000 ? 11 : 10)} (build {os.Build})"),
			new("Architecture", $"{RuntimeInformation.ProcessArchitecture} app on {RuntimeInformation.OSArchitecture} system"),
			new("Running as administrator", Environment.IsPrivilegedProcess ? "Yes" : "No"),
			new("LibreHardwareMonitor", LibraryVersion(typeof(Computer))),
			new("NLog", LibraryVersion(typeof(NLog.Logger))),
			new("YamlDotNet", LibraryVersion(typeof(YamlDotNet.Serialization.Deserializer))),
			new("NuGet.Versioning", LibraryVersion(typeof(NuGetVersion))),
			new("Install folder", AppContext.BaseDirectory),
			new("Data folder", SettingsStore.DataDirectory)
		];
	}

	private static string LibraryVersion(Type type)
	{
		Assembly assembly = type.Assembly;
		return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
		       ?? assembly.GetName().Version?.ToString()
		       ?? "unknown";
	}

	private async void CheckForUpdatesIfEnabled()
	{
		if (_settings.CheckForUpdates && !SmokeTest.Enabled)
			await CheckForUpdatesAsync();
	}

	private async void btnCheckUpdates_Click(object sender, RoutedEventArgs e)
	{
		await CheckForUpdatesAsync();
	}

	private async Task CheckForUpdatesAsync()
	{
		btnCheckUpdates.IsEnabled = false;
		lblUpdateStatus.Text = "Checking for updates...";
		AppLog.Info("Checking for updates...");

		(bool succeeded, UpdateInfo? update) = await UpdateChecker.CheckAsync();
		btnCheckUpdates.IsEnabled = true;

		if (!succeeded)
		{
			lblUpdateStatus.Text = "Update check failed. See the log for details.";
			return;
		}

		_updateInfo = update;
		lnkUpdateRelease.Tag = update?.ReleaseUrl;
		lblUpdateRelease.Visibility = update is null ? Visibility.Collapsed : Visibility.Visible;
		if (update is null)
		{
			lblUpdateStatus.Text = "No updates available.";
			lblVersion.Text = $"v{AppVersion}";
			lblVersion.Foreground = (Brush)FindResource("MutedBrush");
			lblVersion.ToolTip = "About";
			return;
		}

		lblUpdateStatus.Text = $"Version {update.LatestVersion} is available.";
		lblVersion.Text = $"Update available: {update.CurrentVersion} → {update.LatestVersion}";
		lblVersion.Foreground = (Brush)FindResource("AccentBrush");
		lblVersion.ToolTip = "Open release page";
	}

	private void lblVersion_Click(object sender, MouseButtonEventArgs e)
	{
		if (_updateInfo is { ReleaseUrl: var url })
		{
			OpenExternal(url);
			return;
		}

		tabSettings.SelectedItem = tabAbout;
		btnSettings_Click(sender, e);
	}

	private void lblGitHub_Click(object sender, MouseButtonEventArgs e)
	{
		OpenExternal(RepoUrl);
	}

	private void lnkExternal_Click(object sender, RoutedEventArgs e)
	{
		OpenExternal((string)((Hyperlink)sender).Tag);
	}

	private void btnCopyInfo_Click(object sender, RoutedEventArgs e)
	{
		IEnumerable<string> lines = lstEnvironment.Items.OfType<EnvironmentEntry>().Select(x => $"{x.Label}: {x.Value}");
		try
		{
			Clipboard.SetText($"Turing Monitor {AppVersion}{Environment.NewLine}{string.Join(Environment.NewLine, lines)}");
			AppLog.Info("Environment info copied to the clipboard");
		}
		catch (ExternalException ex)
		{
			AppLog.Error(ex, "Failed to copy environment info");
		}
	}

	private static void OpenExternal(string target)
	{
		try
		{
			Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
		}
		catch (Exception ex)
		{
			AppLog.Error(ex, $"Failed to open {target}");
		}
	}
}
