using System.Windows;
using TuringMonitor.Devices;

namespace TuringMonitor;

public partial class MainWindow
{
	private void LoadFanCurve(string curve)
	{
		fanCurveEditor.Points = FanCurve.Parse(curve);
	}

	private string ReadFanCurve()
	{
		return FanCurve.Format(fanCurveEditor.Points);
	}

	private void btnFanCurveReset_Click(object sender, RoutedEventArgs e)
	{
		LoadFanCurve(FanCurve.Default);
	}
}
