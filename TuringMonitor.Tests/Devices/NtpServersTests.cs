using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class NtpServersTests
{
	[TestMethod]
	public void PolandGetsPolishServers()
	{
		StringAssert.Contains(NtpServers.For("PL", "en"), "gum.gov.pl");
		StringAssert.Contains(NtpServers.For("US", "pl"), "gum.gov.pl");
		Assert.IsFalse(NtpServers.For("US", "en").Contains(".pl"));
	}

	[TestMethod]
	public void AcceptsCommonSeparators()
	{
		Assert.IsTrue(NtpServers.TryNormalize(" a.example, b.example;c-1.example ", out string servers));
		Assert.AreEqual("a.example b.example c-1.example", servers);
	}

	[TestMethod]
	[DataRow("")]
	[DataRow("a b c d")]
	[DataRow("http://a.example")]
	[DataRow("a.example\nreboot")]
	public void RejectsInvalidLists(string text)
	{
		Assert.IsFalse(NtpServers.TryNormalize(text, out _));
	}
}
