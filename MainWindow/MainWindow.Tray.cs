using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using TuringMonitor.Platform;

namespace TuringMonitor;

public partial class MainWindow
{
	private TrayIcon? _tray;
	private ContextMenu? _trayMenu;
	private bool _trayReady;

	private void RestoreFromTray()
	{
		_previewActive = true;
		Show();
		ShowInTaskbar = true;
		WindowState = WindowState.Normal;
		Activate();
	}

	private void HideToTray()
	{
		_previewActive = false;
		ShowInTaskbar = false;
		Hide();

		// Hidden in the tray the UI is idle; return the pages used by startup and rendering to the system.
		Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, TrimWorkingSet);
	}

	private static void TrimWorkingSet()
	{
		GC.Collect(2, GCCollectionMode.Forced, true, true);
		_ = SetProcessWorkingSetSize(GetCurrentProcess(), -1, -1);
	}

	private void ShowTrayMenu()
	{
		_trayMenu ??= BuildTrayMenu();
		SetForegroundWindow(_hwnd);
		_trayMenu.IsOpen = true;
	}

	private ContextMenu BuildTrayMenu()
	{
		var menu = new ContextMenu
		{
			Placement = PlacementMode.MousePoint,
			Style = (Style)FindResource("TrayMenu")
		};

		var open = new MenuItem { Header = "Open" };
		open.Click += (_, _) => RestoreFromTray();

		var exit = new MenuItem { Header = "Exit" };
		exit.Click += (_, _) => ExitApp();

		menu.Items.Add(open);
		menu.Items.Add(exit);
		return menu;
	}

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("kernel32.dll")]
	private static extern IntPtr GetCurrentProcess();

	[DllImport("kernel32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetProcessWorkingSetSize(IntPtr process, nint minimum, nint maximum);
}
