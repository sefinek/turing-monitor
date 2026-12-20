using System.Globalization;
using System.Text.RegularExpressions;

namespace TuringMonitor.Devices;

// Time servers of the fan controller, stored and sent as "host1 host2 host3".
public static partial class NtpServers
{
	private const int MaxCount = 3;

	private const string Poland = "tempus1.gum.gov.pl tempus2.gum.gov.pl ntp.task.gda.pl";
	private const string Worldwide = "pool.ntp.org time.google.com time.cloudflare.com";

	public static string Default => For(RegionInfo.CurrentRegion.TwoLetterISORegionName, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

	public static string For(string region, string language)
	{
		return region == "PL" || language == "pl" ? Poland : Worldwide;
	}

	public static string Resolve(string saved)
	{
		return TryNormalize(saved, out string servers) ? servers : Default;
	}

	public static bool TryNormalize(string text, out string servers)
	{
		string[] hosts = text.Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries);
		bool valid = hosts.Length is > 0 and <= MaxCount && hosts.All(h => HostName().IsMatch(h));
		servers = valid ? string.Join(' ', hosts) : "";
		return valid;
	}

	[GeneratedRegex(@"^[A-Za-z0-9.\-]{1,63}\z")]
	private static partial Regex HostName();
}
