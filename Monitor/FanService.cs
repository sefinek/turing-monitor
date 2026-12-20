using System.Collections.Concurrent;
using TuringMonitor.Devices;
using TuringMonitor.Logging;
using TuringMonitor.Sensors;

namespace TuringMonitor.Monitor;

// Feeds the fan controller for as long as the app runs: cooling must not depend on the display.
public sealed class FanService(SharedSensors sensors) : IDisposable
{
	private const int TickMs = 1000;
	private const int SensorMaxAgeMs = 3000;

	private readonly ConcurrentQueue<string> _commands = new();
	private readonly CancellationTokenSource _cts = new();
	private Task? _loop;
	private volatile Target? _target;
	private volatile FanStatus? _status;

	public FanStatus? Status => _status;

	public event Action<string>? LineReceived;

	public void Dispose()
	{
		_cts.Cancel();
		// A loop stuck on the port keeps using the token, so it is left to the process exit.
		if (_loop?.Wait(3000) != false)
			_cts.Dispose();
	}

	// An empty port turns the feature off. Returns false when nothing changed.
	public bool Configure(string port, string curve, string ntpServers)
	{
		Target? target = port.Length == 0 ? null : new Target(port, curve, ntpServers);
		if (target == _target)
			return false;

		_commands.Clear();
		_target = target;
		if (target is not null)
			_loop ??= Task.Run(() => Run(_cts.Token));
		return true;
	}

	// Sent with the next reading. Returns false when the feature is off.
	public bool SendCommand(string command)
	{
		if (_target is null)
			return false;

		_commands.Enqueue(command);
		return true;
	}

	private void Run(CancellationToken token)
	{
		FanController? controller = null;
		Target? active = null;
		bool failureLogged = false;

		while (!token.WaitHandle.WaitOne(TickMs))
		{
			try
			{
				Target? target = _target;
				if (target != active)
				{
					controller?.Dispose();
					controller = target is null
						? null
						: new FanController(target.Port, target.Curve, target.NtpServers, _commands, line => LineReceived?.Invoke(line));
					active = target;
				}

				_status = controller?.Exchange(sensors.ReadRecent(SensorMaxAgeMs));
				failureLogged = false;
			}
			catch (Exception ex)
			{
				if (!failureLogged)
					AppLog.Warn($"Failed to update the fan controller: {ex.Message}");
				failureLogged = true;
				_status = null;
			}
		}

		controller?.Dispose();
	}

	private sealed record Target(string Port, string Curve, string NtpServers);
}
