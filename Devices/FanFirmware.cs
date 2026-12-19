using NuGet.Versioning;

namespace TuringMonitor.Devices;

public static class FanFirmware
{
	// FIRMWARE_VERSION in the controller sketch follows semantic versioning: a new major breaks the protocol.
	public static readonly SemanticVersion RequiredVersion = new(1, 0, 0);

	public const string Request = "version";
	// Reported by the app itself when the controller never answers the request.
	public static readonly SemanticVersion Unanswered = new(0, 0, 0);

	private const string Prefix = "VERSION ";

	public static SemanticVersion? TryParse(string line)
	{
		return line.StartsWith(Prefix, StringComparison.Ordinal)
		       && SemanticVersion.TryParse(line[Prefix.Length..], out SemanticVersion? version)
			? version
			: null;
	}

	public static string Format(SemanticVersion version)
	{
		return Prefix + version.ToNormalizedString();
	}

	public static bool IsCompatible(SemanticVersion version)
	{
		return version.Major == RequiredVersion.Major && version >= RequiredVersion;
	}

	public static string Describe(SemanticVersion version)
	{
		if (IsCompatible(version))
			return $"Firmware {version}, compatible with this app.";

		if (version > RequiredVersion)
			return $"Firmware {version} is newer than this app expects ({RequiredVersion}). Update the app.";

		string installed = version == Unanswered ? "The firmware is too old" : $"Firmware {version} is too old";
		return $"{installed}, this app needs {RequiredVersion}. Upload the current sketch to the ESP32.";
	}
}
