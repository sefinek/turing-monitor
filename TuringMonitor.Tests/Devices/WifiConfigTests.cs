using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class WifiConfigTests
{
	[TestMethod]
	public void SentCredentialsAreReadBackUnchanged()
	{
		const string ssid = "Dom ł 5\"?", password = "p@ss word ?ą";
		string? command = WifiConfig.BuildCommand(ssid, password, out string error);

		Assert.IsNotNull(command);
		Assert.AreEqual("", error);
		WifiConfig? config = WifiConfig.TryParse($"WIFICFG {command["wificfg ".Length..]} connected 192.168.1.20");

		Assert.IsNotNull(config);
		Assert.AreEqual(new WifiConfig(ssid, password, WifiState.Connected, "192.168.1.20"), config);
	}

	[TestMethod]
	public void ReadsDisabledWifi()
	{
		Assert.AreEqual(new WifiConfig("", "", WifiState.Off, ""), WifiConfig.TryParse("WIFICFG - - off -"));
	}

	[TestMethod]
	[DataRow("WIFICFG zz - off -")]
	[DataRow("WIFICFG - - broken -")]
	[DataRow("WIFICFG - - off")]
	[DataRow("WIFI connected http://192.168.1.20/")]
	public void RejectsOtherAndDamagedLines(string line)
	{
		Assert.IsNull(WifiConfig.TryParse(line));
	}

	[TestMethod]
	[DataRow("", "password123")]
	[DataRow("123456789012345678901234567890123", "password123")]
	[DataRow("home", "short")]
	public void RejectsImpossibleCredentials(string ssid, string password)
	{
		Assert.IsNull(WifiConfig.BuildCommand(ssid, password, out string error));
		Assert.AreNotEqual("", error);
	}
}
