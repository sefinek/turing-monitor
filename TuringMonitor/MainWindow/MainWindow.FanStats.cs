using System.Windows;
using System.Windows.Controls;
using TuringMonitor.Devices;

namespace TuringMonitor;

public partial class MainWindow
{
	private FanStat _fanStats = FanStat.All;

	private IEnumerable<(CheckBox Box, FanStat Stat)> FanStatBoxes =>
	[
		(chkStatCpu, FanStat.Cpu), (chkStatGpu, FanStat.Gpu), (chkStatPwm, FanStat.Pwm),
		(chkStatRpm, FanStat.Rpm), (chkStatChip, FanStat.Chip), (chkStatWifi, FanStat.Wifi)
	];

	private void ShowFanStats(FanStat stats)
	{
		_fanStats = stats;
		foreach ((CheckBox box, FanStat stat) in FanStatBoxes)
			box.IsChecked = stats.HasFlag(stat);

		pnlFanStats.IsEnabled = true;
		_historyWindow?.ShowStats(stats);
	}

	// The choice is stored on the controller, so nothing can be changed before it is read.
	private void ResetFanStats()
	{
		ShowFanStats(FanStat.All);
		pnlFanStats.IsEnabled = false;
	}

	private void pnlFanStats_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		if ((bool)e.NewValue)
			_service.SendFanCommand(FanStats.Request);
	}

	private void chkFanStat_Click(object sender, RoutedEventArgs e)
	{
		FanStat stats = FanStatBoxes.Where(entry => entry.Box.IsChecked == true)
			.Aggregate(FanStat.None, (all, entry) => all | entry.Stat);

		if (!_service.SendFanCommand(FanStats.BuildCommand(stats)))
		{
			ResetFanStats();
			AppendFanLine(FanDisabledMessage);
			return;
		}

		_fanStats = stats;
		_historyWindow?.ShowStats(stats);
	}
}
