using System.Diagnostics;
using System.Drawing;
using System.IO;
using TuringMonitor.Display;
using TuringMonitor.Logging;
using TuringMonitor.Rendering;
using TuringMonitor.Sensors;
using TuringMonitor.Theme;

namespace TuringMonitor.Platform;

/// <summary>
///     `--smoke-test` (CI): the main window opens, then, off the UI thread, the things that only fail on a machine - the sensors, the drawing
///     libraries, the bundled themes and fonts, the serial port lookup - are tried, and the app exits with 0 or 1. The
///     update check, the autostart of monitoring, the away-mode exit and the single-instance lock are skipped, so nothing
///     waits for the network or a display and a running copy is left alone.
/// </summary>
internal static class SmokeTest
{
	public const string Flag = "--smoke-test";
	private const int TimeoutExitCode = 2;
	private const int ScreenWidth = 320;
	private const int ScreenHeight = 480;
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(180);

	public static bool Enabled { get; private set; }

	public static bool IsRequested(string[] args)
	{
		return args.Contains(Flag);
	}

	/// <summary>Arms the watchdog: a window that never opens would otherwise hang the job until its own timeout.</summary>
	public static void Start()
	{
		Enabled = true;
		var watchdog = new Thread(() =>
		{
			Thread.Sleep(Timeout);
			Console.Error.WriteLine($"Smoke test: the main window didn't open and the checks didn't finish within {Timeout.TotalSeconds:0} s");
			Environment.Exit(TimeoutExitCode);
		}) { IsBackground = true };
		watchdog.Start();
	}

	/// <summary>Runs the checks and returns the process exit code.</summary>
	public static int Complete()
	{
		List<string> failures = Run();
		foreach (string failure in failures)
		{
			Console.Error.WriteLine($"Smoke test failed: {failure}");
			AppLog.Warn($"Smoke test: {failure}");
		}

		if (failures.Count == 0)
			Console.WriteLine("Smoke test passed");

		return failures.Count == 0 ? 0 : 1;
	}

	private static List<string> Run()
	{
		List<string> failures = [];
		var stats = new SystemStats();

		var timer = Stopwatch.StartNew();
		try
		{
			using var sensors = new SensorHub(false);
			AppLog.Info($"Smoke test: sensors opened in {timer.ElapsedMilliseconds} ms");
			stats = sensors.Read();
			if (stats.RamTotalGb <= 0) failures.Add("sensors: the memory size wasn't read");
		}
		catch (Exception ex)
		{
			failures.Add($"sensors: {ex.Message}");
		}

		AppLog.Info($"Smoke test: sensors done after {timer.ElapsedMilliseconds} ms");

		foreach (int style in new[] { DashboardRenderer.ClassicStyle, DashboardRenderer.LargeStyle })
		{
			try
			{
				using var renderer = new DashboardRenderer { Style = style };
				using Bitmap frame = renderer.Render(stats, ScreenWidth, ScreenHeight);
				if (frame.Width != ScreenWidth || frame.Height != ScreenHeight)
					failures.Add($"dashboard style {style}: drew {frame.Width}x{frame.Height}, expected {ScreenWidth}x{ScreenHeight}");
			}
			catch (Exception ex)
			{
				failures.Add($"dashboard style {style}: {ex.Message}");
			}
		}

		timer.Restart();
		CheckThemes(stats, failures);
		AppLog.Info($"Smoke test: themes done in {timer.ElapsedMilliseconds} ms");

		try
		{
			if (!Directory.Exists(ResourceLocator.FontsDir)) failures.Add($"fonts: {ResourceLocator.FontsDir} is missing");
			if (!File.Exists(ResourceLocator.DefaultPhoto)) failures.Add($"photos: {ResourceLocator.DefaultPhoto} is missing");
		}
		catch (Exception ex)
		{
			failures.Add($"resources: {ex.Message}");
		}

		try
		{
			_ = SerialPortLocator.EnumerateSerialDevices().ToList();
		}
		catch (Exception ex)
		{
			failures.Add($"serial ports: {ex.Message}");
		}

		return failures;
	}

	/// <summary>Every bundled theme has to parse, and the first one that fits the screen is drawn once.</summary>
	private static void CheckThemes(SystemStats stats, List<string> failures)
	{
		string[] names = [.. ResourceLocator.ListThemes()];
		if (names.Length == 0)
		{
			failures.Add($"themes: none found in {ResourceLocator.ThemesDir}");
			return;
		}

		ThemeConfig? drawn = null;
		foreach (string name in names)
		{
			try
			{
				ThemeConfig config = ThemeConfig.Load(name);
				if (drawn is null && ThemeEngine.GetCanvasSize(config) == (ScreenWidth, ScreenHeight)) drawn = config;
			}
			catch (Exception ex)
			{
				failures.Add($"theme '{name}': {ex.Message}");
			}
		}

		if (drawn is null)
		{
			failures.Add($"themes: none of {names.Length} fits {ScreenWidth}x{ScreenHeight}");
			return;
		}

		try
		{
			using var painter = new ThemePainter(null, ScreenWidth, ScreenHeight);
			var engine = new ThemeEngine(drawn, painter);
			engine.RenderStatic();
			engine.Update(stats);
		}
		catch (Exception ex)
		{
			failures.Add($"theme '{drawn.Name}' drawing: {ex.Message}");
		}
	}
}
