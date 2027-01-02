using System.IO;
using System.Net;
using System.Net.Http;

namespace TuringMonitor.Devices;

public static class FanHistoryDownload
{
	private static readonly HttpClient Client = new(new SocketsHttpHandler { UseProxy = false, ConnectTimeout = TimeSpan.FromSeconds(3) })
	{
		Timeout = TimeSpan.FromMinutes(3)
	};

	// 0 minutes means the whole history.
	public static async Task<IReadOnlyList<FanSample>> GetAsync(IPAddress address, int minutes, CancellationToken token)
	{
		string csv = await Client.GetStringAsync($"http://{address}/api/v1/history.csv?minutes={minutes}", token).ConfigureAwait(false);
		if (!csv.StartsWith("time_utc,", StringComparison.Ordinal))
			throw new InvalidDataException("The response is not a fan history.");

		return csv.Split('\n').Select(FanHistory.TryParseCsv).OfType<FanSample>().ToList();
	}
}
