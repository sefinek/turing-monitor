using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;
using TuringMonitor.Logging;
using TuringMonitor.Sensors;

namespace TuringMonitor.Devices;

// Talks to the ESP32 fan controller: sends temperatures, receives "STATE pwm=45 rpm=1080,1530,1560" lines.
public sealed class FanController(string port, ConcurrentQueue<string> commands, Action<string> onLine) : IDisposable
{
	private const int BaudRate = 115200;
	private const int MaxBufferLength = 4096;
	private const int RetryDelayMs = 5000;
	private const int StatusTimeoutMs = 10000;

	private readonly StringBuilder _buffer = new();
	private bool _failureLogged;
	private long _nextAttempt;
	private SerialPort? _serial;
	private FanStatus? _status;
	private long _statusTime;

	public void Dispose()
	{
		Close();
	}

	// Never throws for a missing or unplugged controller, so the display keeps working without it.
	public FanStatus? Exchange(SystemStats stats)
	{
		if (_serial is null && Environment.TickCount64 < _nextAttempt)
			return null;

		try
		{
			SerialPort serial = _serial ?? Open();
			serial.Write($"temps {Format(stats.CpuTempAvailable, stats.CpuTempC)} {Format(stats.GpuAvailable && stats.GpuTempC > 0, stats.GpuTempC)}\n");
			while (commands.TryDequeue(out string? command))
			{
				serial.Write(command + "\n");
				onLine("> " + command);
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

	private SerialPort Open()
	{
		// DTR and RTS stay off, otherwise the ESP32 auto-reset circuit can restart the board.
		var serial = new SerialPort(port, BaudRate) { DtrEnable = false, RtsEnable = false, WriteTimeout = 500 };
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
		return serial;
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

			if (FanStatus.TryParse(line) is not { } status)
				continue;

			if (_status is null || _failureLogged)
				AppLog.Info($"Fan controller connected on {port}");
			_failureLogged = false;
			_status = status;
			_statusTime = Environment.TickCount64;
		}
	}

	private static string Format(bool available, double celsius)
	{
		return available ? Math.Clamp(Math.Round(celsius), 0, 150).ToString(CultureInfo.InvariantCulture) : "-";
	}
}
