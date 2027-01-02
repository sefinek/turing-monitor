namespace TuringMonitor.Platform;

public sealed class SingleInstance : IDisposable
{
	private const string EventName = @"Local\TuringMonitor.SingleInstance";

	// The same name as AppMutexName in Installer/TuringMonitor.iss, so the installer sees a running app.
	private const string InstallerMutexName = "TuringMonitor-C39F3E35-7E1E-4A1E-958E-1A9D2ED032A7";

	private readonly EventWaitHandle _handle;
	private readonly Mutex _installerMutex = new(false, InstallerMutexName);
	private readonly RegisteredWaitHandle _registration;

	public SingleInstance()
	{
		_handle = new EventWaitHandle(false, EventResetMode.AutoReset, EventName, out bool createdNew);

		if (!createdNew)
			_handle.Set();

		_registration = ThreadPool.RegisterWaitForSingleObject(_handle, (_, _) => Superseded?.Invoke(), null,
			Timeout.Infinite, true);
	}

	public void Dispose()
	{
		_registration.Unregister(null);
		_handle.Dispose();
		_installerMutex.Dispose();
	}

	public event Action? Superseded;
}
