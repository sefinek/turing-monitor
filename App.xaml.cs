using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using NLog;
using TuringMonitor.Configuration;
using TuringMonitor.Logging;
using TuringMonitor.Platform;

namespace TuringMonitor;

[SuppressMessage("Reliability", "CA1001",
	Justification = "_singleInstance is disposed in OnExit, per the WPF application lifecycle.")]
public partial class App : Application
{
	private const int MaxUiExceptions = 20;
	private const int UiExceptionWindowMs = 10_000;

	private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
	private int _uiExceptions;
	private long _uiExceptionWindowStart;

	private MainWindow? _mainWindow;
	private SingleInstance? _singleInstance;

	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		var timer = Stopwatch.StartNew();
		if (SmokeTest.IsRequested(e.Args)) SmokeTest.Start();
		Logger.Info("Application started");
		EventManager.RegisterClassHandler(typeof(ComboBox), UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnComboBoxMouseWheel));

		DispatcherUnhandledException += OnDispatcherUnhandledException;
		AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
		TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

		MonitorSettings settings = SettingsStore.Load();
		AppLog.Debug($"Startup: settings loaded in {timer.ElapsedMilliseconds} ms");
		if (!SmokeTest.Enabled && OutOfHomeGuard.ShouldExit(settings))
		{
			Logger.Info("Out-of-home conditions met - shutting down without showing the window");
			Shutdown();
			return;
		}

		if (!SmokeTest.Enabled)
		{
			_singleInstance = new SingleInstance();
			_singleInstance.Superseded += OnSuperseded;
		}

		AppLog.Debug($"Startup: single instance ready after {timer.ElapsedMilliseconds} ms");
		_mainWindow = new MainWindow(settings);
		AppLog.Debug($"Startup: main window created after {timer.ElapsedMilliseconds} ms");
		if (SmokeTest.Enabled) _mainWindow.ContentRendered += OnSmokeTestWindowRendered;
		_mainWindow.Show();
	}

	// A focused list would change its value while the page is being scrolled, so the wheel goes to the page.
	private static void OnComboBoxMouseWheel(object sender, MouseWheelEventArgs e)
	{
		if (sender is not ComboBox { IsDropDownOpen: false } comboBox)
			return;

		e.Handled = true;
		var forwarded = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent };
		(VisualTreeHelper.GetParent(comboBox) as UIElement)?.RaiseEvent(forwarded);
	}

	private void OnSmokeTestWindowRendered(object? sender, EventArgs e)
	{
		_mainWindow!.ContentRendered -= OnSmokeTestWindowRendered;
		_ = Task.Run(SmokeTest.Complete).ContinueWith(result => Dispatcher.BeginInvoke(() =>
		{
			_mainWindow.ExitApp();
			Shutdown(result.IsCompletedSuccessfully ? result.Result : 1);
		}), TaskScheduler.Default);
	}

	private void OnSuperseded()
	{
		Dispatcher.BeginInvoke(() =>
		{
			AppLog.Info("Another instance was launched. Closing this instance.");
			if (_mainWindow is not null)
				_mainWindow.ExitApp();
			else
				Shutdown();
		});
	}

	private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
	{
		long now = Environment.TickCount64;
		if (now - _uiExceptionWindowStart > UiExceptionWindowMs)
		{
			_uiExceptionWindowStart = now;
			_uiExceptions = 0;
		}

		// A broken renderer throws on every frame. Handling that forever once filled the disk with logs.
		e.Handled = ++_uiExceptions <= MaxUiExceptions;
		AppLog.Error(e.Exception, e.Handled ? "Unhandled exception on UI thread" : "Too many UI exceptions, closing");
	}

	private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
	{
		if (e.ExceptionObject is Exception ex)
			AppLog.Error(ex, $"Unhandled exception on a background thread (terminating: {e.IsTerminating})");
		else
			AppLog.Warn($"Unhandled non-CLS exception on a background thread: {e.ExceptionObject} (terminating: {e.IsTerminating})");
	}

	private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
	{
		AppLog.Error(e.Exception, "Unobserved task exception");
		e.SetObserved();
	}

	protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
	{
		_mainWindow?.ExitApp();
		base.OnSessionEnding(e);
	}

	protected override void OnExit(ExitEventArgs e)
	{
		_singleInstance?.Dispose();
		Logger.Info("Application exiting");
		LogManager.Shutdown();
		base.OnExit(e);
	}
}
