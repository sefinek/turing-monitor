using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using NuGet.Versioning;
using TuringMonitor.Logging;

namespace TuringMonitor.Platform;

public sealed record UpdateInfo(string CurrentVersion, string LatestVersion, string ReleaseUrl);

public static class UpdateChecker
{
	private const string LatestReleaseApiUrl = "https://api.github.com/repos/sefinek/turing-monitor/releases/latest";

	private static readonly HttpClient Http = CreateClient();

	public static NuGetVersion CurrentVersion { get; } = NuGetVersion.Parse(typeof(UpdateChecker).Assembly
		                                                                        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
	                                                                        ?? typeof(UpdateChecker).Assembly.GetName().Version?.ToString() ?? "0.0.0");

	public static async Task<(bool Succeeded, UpdateInfo? Update)> CheckAsync()
	{
		UpdateInfo? update;
		try
		{
			update = await FetchLatestAsync();
		}
		catch (Exception ex)
		{
			AppLog.Warn($"Update check failed: {ex.Message}");
			return (false, null);
		}

		AppLog.Info(update is null
			? "Turing Monitor is up to date"
			: $"Update available: {update.CurrentVersion} -> {update.LatestVersion}");
		return (true, update);
	}

	private static async Task<UpdateInfo?> FetchLatestAsync()
	{
		using HttpResponseMessage response = await Http.GetAsync(LatestReleaseApiUrl);
		response.EnsureSuccessStatusCode();

		await using Stream stream = await response.Content.ReadAsStreamAsync();
		GitHubRelease? release = await JsonSerializer.DeserializeAsync<GitHubRelease>(stream);
		string tag = release?.TagName ?? throw new InvalidDataException("Release has no tag.");
		if (!NuGetVersion.TryParse(tag.TrimStart('v', 'V'), out NuGetVersion? latest))
			throw new InvalidDataException($"Release tag '{tag}' isn't a version number.");

		if (VersionComparer.VersionRelease.Compare(latest, CurrentVersion) <= 0)
			return null;

		string url = string.IsNullOrWhiteSpace(release.HtmlUrl)
			? "https://github.com/sefinek/turing-monitor/releases/latest"
			: release.HtmlUrl;

		return new UpdateInfo(CurrentVersion.ToNormalizedString(), latest.ToNormalizedString(), url);
	}

	private static HttpClient CreateClient()
	{
		var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
		client.DefaultRequestHeaders.UserAgent.ParseAdd("TuringMonitor");
		client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
		return client;
	}

	private sealed class GitHubRelease
	{
		[JsonPropertyName("tag_name")] public string? TagName { get; set; }

		[JsonPropertyName("html_url")] public string? HtmlUrl { get; set; }
	}
}
