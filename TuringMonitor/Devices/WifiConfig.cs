using System.Text;

namespace TuringMonitor.Devices;

public enum WifiState
{
	Off,
	Connecting,
	Connected
}

// The controller keeps the credentials. They travel as hex, so any character survives the serial line.
public sealed record WifiConfig(string Ssid, string Password, WifiState State, string Address)
{
	public const string Prefix = "WIFICFG ";
	public const string Request = "wificfg";
	public const string Disable = "wifi off";

	private const int MaxSsidBytes = 32;
	private const int MinPasswordBytes = 8;
	private const int MaxPasswordBytes = 63;

	public static WifiConfig? TryParse(string line)
	{
		if (!line.StartsWith(Prefix, StringComparison.Ordinal))
			return null;

		string[] fields = line[Prefix.Length..].Split(' ');
		if (fields.Length != 4 || Decode(fields[0]) is not { } ssid || Decode(fields[1]) is not { } password
		    || !Enum.TryParse(fields[2], true, out WifiState state))
			return null;

		return new WifiConfig(ssid, password, state, fields[3] == "-" ? "" : fields[3]);
	}

	// Returns null and the reason when the values cannot be a Wi-Fi network.
	public static string? BuildCommand(string ssid, string password, out string error)
	{
		int ssidBytes = Encoding.UTF8.GetByteCount(ssid);
		int passwordBytes = Encoding.UTF8.GetByteCount(password);

		error = ssidBytes is 0 or > MaxSsidBytes
			? $"The network name must have 1 to {MaxSsidBytes} bytes."
			: passwordBytes is > 0 and < MinPasswordBytes or > MaxPasswordBytes
				? $"The password must have {MinPasswordBytes} to {MaxPasswordBytes} characters, or be empty for an open network."
				: "";

		return error.Length > 0 ? null : $"{Request} {Encode(ssid)} {Encode(password)}";
	}

	private static string Encode(string text)
	{
		return text.Length == 0 ? "-" : Convert.ToHexStringLower(Encoding.UTF8.GetBytes(text));
	}

	private static string? Decode(string hex)
	{
		if (hex == "-")
			return "";

		try
		{
			return Encoding.UTF8.GetString(Convert.FromHexString(hex));
		}
		catch (FormatException)
		{
			return null;
		}
	}
}
