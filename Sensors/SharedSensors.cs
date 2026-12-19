namespace TuringMonitor.Sensors;

// One hardware session for every consumer: closing one LibreHardwareMonitor instance can break another.
public sealed class SharedSensors : IDisposable
{
	private readonly object _gate = new();
	private bool _disposed;
	private SensorHub? _hub;
	private SystemStats? _last;
	private long _lastReadAt;

	public void Dispose()
	{
		lock (_gate)
		{
			_disposed = true;
			_hub?.Dispose();
			_hub = null;
		}
	}

	public SystemStats Read(string netInterfaceId, string diskRoot)
	{
		lock (_gate)
		{
			SensorHub hub = Open();
			hub.NetInterfaceId = netInterfaceId;
			hub.DiskRoot = diskRoot;
			return ReadFrom(hub);
		}
	}

	// Reuses a recent reading, so a second consumer does not shorten the intervals of the load and network rates.
	public SystemStats ReadRecent(int maxAgeMs)
	{
		lock (_gate)
		{
			return _last is not null && Environment.TickCount64 - _lastReadAt < maxAgeMs ? _last : ReadFrom(Open());
		}
	}

	private SensorHub Open()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		return _hub ??= new SensorHub();
	}

	private SystemStats ReadFrom(SensorHub hub)
	{
		_last = hub.Read();
		_lastReadAt = Environment.TickCount64;
		return _last;
	}
}
