using System.Windows;
using System.Windows.Input;

namespace TuringMonitor;

public partial class MainWindow
{
	private const int MaxFanLines = 200;

	private readonly Queue<string> _fanLines = new();

	private void OnFanLine(string line)
	{
		Dispatcher.BeginInvoke(() => AppendFanLine(line));
	}

	private void AppendFanLine(string line)
	{
		_fanLines.Enqueue(line);
		while (_fanLines.Count > MaxFanLines)
			_fanLines.Dequeue();

		// Replacing the text would drop the selection, so it waits while the user is copying something.
		if (txtFanLog.SelectionLength > 0)
			return;

		txtFanLog.Text = string.Join(Environment.NewLine, _fanLines);
		txtFanLog.ScrollToEnd();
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

		if (_service.SendFanCommand(command))
			txtFanCommand.Clear();
		else
			AppendFanLine("Not connected. Save a port, then press Start or Update.");
	}
}
