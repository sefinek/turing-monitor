using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using TuringMonitor.Devices;
using TuringMonitor.Logging;

namespace TuringMonitor.Charts;

public partial class FanHistoryWindow : Window
{
	private static readonly Color[] FanColors = [Color.FromRgb(80, 200, 220), Color.FromRgb(235, 215, 90), Color.FromRgb(240, 120, 150)];

	private readonly Func<int, bool> _request;
	private IReadOnlyList<FanSample> _samples = [];
	private FanStat _stats = FanStat.All;

	// The request takes minutes, 0 for everything, and returns false when the controller is not reachable.
	public FanHistoryWindow(Func<int, bool> request)
	{
		_request = request;
		InitializeComponent();

		cmbRange.ItemsSource = new[]
		{
			new Range("Last hour", 60),
			new Range("Last 6 hours", 360),
			new Range("Last 24 hours", 1440),
			new Range("Everything", 0)
		};
		cmbRange.SelectedIndex = 0;
		cmbRange.SelectionChanged += (_, _) => Load();
		Loaded += (_, _) => Load();
	}

	protected override void OnSourceInitialized(EventArgs e)
	{
		base.OnSourceInitialized(e);

		// DWMWA_USE_IMMERSIVE_DARK_MODE, the native title bar is light otherwise.
		int enabled = 1;
		_ = MainWindow.DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref enabled, sizeof(int));
	}

	public void ShowSamples(IReadOnlyList<FanSample> samples, string source)
	{
		_samples = samples;
		btnExport.IsEnabled = samples.Count > 0;
		lblStatus.Text = samples.Count > 0
			? $"{samples.Count} samples via {source}"
			: "No history in this range. The controller records once it has received the time from this app.";

		DrawCharts();
	}

	public void ShowStats(FanStat stats)
	{
		_stats = stats;
		DrawCharts();
	}

	private void DrawCharts()
	{
		Draw(chartTemperature,
			(FanStat.Cpu, new ChartSeries("CPU", Color.FromRgb(80, 165, 255), s => s.CpuTemp)),
			(FanStat.Gpu, new ChartSeries("GPU", Color.FromRgb(95, 220, 130), s => s.GpuTemp)),
			(FanStat.Chip, new ChartSeries("ESP32", Color.FromRgb(180, 140, 255), s => s.ChipTemp)));
		Draw(chartPwm, (FanStat.Pwm, new ChartSeries("PWM", Color.FromRgb(245, 160, 70), s => s.PwmPercent)));
		Draw(chartRpm, Enumerable.Range(0, FanHistory.FanCount)
			.Select(i => (FanStat.Rpm, new ChartSeries($"#{i + 1}", FanColors[i], s => s.Rpm[i])))
			.ToArray());
		Draw(chartSignal, (FanStat.Wifi, new ChartSeries("Signal", Color.FromRgb(140, 210, 190), s => s.SignalDbm)));
	}

	private void Draw(HistoryChart chart, params (FanStat Stat, ChartSeries Series)[] entries)
	{
		ChartSeries[] visible = entries.Where(e => _stats.HasFlag(e.Stat)).Select(e => e.Series).ToArray();
		chart.Visibility = visible.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
		chart.Show(_samples, visible);
	}

	public void ShowUnavailable()
	{
		lblStatus.Text = "Not connected. Select the ESP32 port and save.";
	}

	private void Load()
	{
		if (cmbRange.SelectedItem is not Range range)
			return;

		if (_request(range.Minutes))
			lblStatus.Text = "Loading, a long history can take a few minutes over USB...";
		else
			ShowUnavailable();
	}

	private void btnRefresh_Click(object sender, RoutedEventArgs e)
	{
		Load();
	}

	private void btnExport_Click(object sender, RoutedEventArgs e)
	{
		var dialog = new SaveFileDialog
		{
			Title = "Export the fan history",
			Filter = "CSV file|*.csv",
			FileName = $"fan-history-{DateTime.Now:yyyy-MM-dd}.csv"
		};
		if (dialog.ShowDialog(this) != true)
			return;

		try
		{
			File.WriteAllLines(dialog.FileName, _samples.Select(s => FanHistory.ToCsv(s, TimeZoneInfo.Local)).Prepend(FanHistory.CsvHeader));
			lblStatus.Text = $"Saved {_samples.Count} samples to {dialog.FileName}";
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			AppLog.Warn($"Failed to save the fan history: {ex.Message}");
			lblStatus.Text = $"Failed to save: {ex.Message}";
		}
	}

	private sealed record Range(string Name, int Minutes)
	{
		public override string ToString()
		{
			return Name;
		}
	}
}
