using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;
using NuGet.Versioning;
using TuringMonitor.Logging;
using TuringMonitor.Sensors;

namespace TuringMonitor.Devices;

// Talks to the ESP32 fan controller: sends temperatures, receives "STATE pwm=45 rpm=1080,1530,1560" lines.
public sealed class FanController(string port, string curve, string ntpServers, ConcurrentQueue<string> commands, Action<string> onLine) : IDisposable
{
	private const int BaudRate = 115200;
	private const int MaxBufferLength = 4096;
	private const int RetryDelayMs = 5000;
	private const int StatusTimeoutMs = 10000;
	private const int CurveResendMs = 30000;
	private const int VersionTimeoutMs = 10000;
	// A history export arrives faster than it is read, up to 5 seconds apart.
	private const int ReadBufferSize = 128 * 1024;

	private readonly StringBuilder _buffer = new();
	private bool _failureLogged;
	private bool _greet;
	private SemanticVersion? _firmware;
	private long _openedAt;
	private long _nextCurve;
	private long _nextAttempt;
	private SerialPort? _serial;
	private FanStatus? _status;
	private long _statusTime;

	public void Dispose()
	{
		try
		{
			// The controller would keep printing readings, which pile up unread on the serial adapter.
			_serial?.Write("quiet\n");
		}
		catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or TimeoutException)
		{
			AppLog.Debug("Stopping the fan controller readings failed", ex);
		}

		Close();
	}

	// Never throws for a missing or unplugged controller, so the display keeps working without it.
	public FanStatus? Exchange(SystemStats stats)
	{
		if (_serial is null && Environment.TickCount64 < _nextAttempt)
			return null;

		try
		{
			// Talking starts a tick later, so the leftovers of an earlier session can arrive and be discarded.
			if (_serial is not { } serial)
			{
				Open();
				return null;
			}

			if (_greet)
			{
				serial.DiscardInBuffer();
				serial.Write("hello\n");
				_greet = false;
			}

			// Asked after connecting or a restart for the address, later changes are reported by the controller itself.
			if (_nextCurve == 0)
				serial.Write($"{WifiConfig.Request}\n");
			serial.Write($"temps {Format(stats.CpuTempAvailable, stats.CpuTempC)} {Format(stats.GpuAvailable && stats.GpuTempC > 0, stats.GpuTempC)}\n");
			// Repeated, because the controller keeps the curve in RAM and may restart at any time.
			if (Environment.TickCount64 >= _nextCurve)
			{
				serial.Write($"curve {curve}\n");
				serial.Write($"ntp {ntpServers}\n");
				// Off by default in the controller, the readings come from these lines.
				serial.Write("watch\n");
				// The controller has no clock, it needs this to timestamp its history.
				serial.Write($"time {DateTimeOffset.UtcNow.ToUnixTimeSeconds()}\n");
				serial.Write($"{FanFirmware.Request}\n");
				_nextCurve = Environment.TickCount64 + CurveResendMs;
			}

			while (commands.TryDequeue(out string? command))
			{
				serial.Write(command + "\n");
				// A Wi-Fi password must not stay on screen.
				onLine(command.StartsWith("wifi", StringComparison.OrdinalIgnoreCase) && command.Contains(' ') ? "> wifi ***" : "> " + command);
			}

			Receive(serial.ReadExisting());
		}
		catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or TimeoutException or ArgumentException)
		{
			if (!_failureLogged)
				AppLog.Warn($"Fan controller on {port} is unavailable: {ex.Message}");
			_failureLogged = true;
			commands.Clear();
			_nextAttempt = Environment.TickCount64 + RetryDelayMs;
			Close();
		}

		return Environment.TickCount64 - _statusTime < StatusTimeoutMs ? _status : null;
	}

	private void Open()
	{
		// DTR and RTS stay off, otherwise the ESP32 auto-reset circuit can restart the board.
		var serial = new SerialPort(port, BaudRate) { DtrEnable = false, RtsEnable = false, WriteTimeout = 500, ReadBufferSize = ReadBufferSize };
		try
		{
			serial.Open();
		}
		catch
		{
			serial.Dispose();
			throw;
		}

		_serial = serial;
		_nextCurve = 0;
		_greet = true;
		_firmware = null;
		_openedAt = Environment.TickCount64;
	}

	private void Close()
	{
		try
		{
			_serial?.Dispose();
		}
		catch (Exception ex)
		{
			AppLog.Debug("Closing the fan controller port failed", ex);
		}

		_serial = null;
		_buffer.Clear();
	}

	private void Receive(string data)
	{
		_buffer.Append(data);
		string text = _buffer.ToString();
		int end = text.LastIndexOf('\n');
		if (end < 0)
		{
			if (_buffer.Length > MaxBufferLength)
				_buffer.Clear();
			return;
		}

		_buffer.Remove(0, end + 1);

		foreach (string line in text[..end].Split('\n', StringSplitOptions.TrimEntries))
		{
			// The firmware never sends '?', it stands for bytes corrupted on the serial line.
			if (line.Length == 0 || line.Contains('?'))
				continue;

			onLine(line);

			// A restarted controller has forgotten the curve and the readings.
			if (line == "BOOT")
				_nextCurve = 0;

			if (FanFirmware.TryParse(line) is { } version)
				ReportFirmware(version);

			if (FanStatus.TryParse(line) is not { } status)
				continue;

			if (_status is null || _failureLogged)
				AppLog.Info($"Fan controller connected on {port}");
			_failureLogged = false;
			_status = status;
			_statusTime = Environment.TickCount64;

			// Old firmware sends readings but does not know the version request.
			if (_firmware is null && _statusTime - _openedAt > VersionTimeoutMs)
			{
				onLine(FanFirmware.Format(FanFirmware.Unanswered));
				ReportFirmware(FanFirmware.Unanswered);
			}
		}
	}

	private void ReportFirmware(SemanticVersion version)
	{
		if (_firmware == version)
			return;

		_firmware = version;
		if (!FanFirmware.IsCompatible(version))
			AppLog.Warn(FanFirmware.Describe(version));
	}

	private static string Format(bool available, double celsius)
	{
		return available ? Math.Clamp(Math.Round(celsius), 0, 150).ToString(CultureInfo.InvariantCulture) : "-";
	}
}
