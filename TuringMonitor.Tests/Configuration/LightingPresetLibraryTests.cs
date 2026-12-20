using TuringMonitor.Configuration;
using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Configuration;

[TestClass]
public sealed class LightingPresetLibraryTests
{
	private readonly MonitorSettings _settings = new();
	private int _saves;

	private LightingPresetLibrary Library => new(_settings, _ => _saves++);

	private static RgbModeOption Mode(string value)
	{
		return RgbCatalog.Modes.Single(m => m.Value == value);
	}

	[TestMethod]
	public void KeepsChangesOfABuiltInPresetUntilRestored()
	{
		LightingPreset comet = Mode("comet").ToPreset();
		Library.Select(comet.Name);

		Library.Remember(Mode("comet"), comet with { Color = "ff0000" });

		Assert.AreEqual("ff0000", Library.Current(comet).Color);
		Assert.IsTrue(Library.IsChanged(comet));

		Library.Restore(comet);

		Assert.AreEqual(comet, Library.Current(comet));
		Assert.IsEmpty(_settings.LightingPresetChanges);
	}

	[TestMethod]
	public void ForgetsChangesWhichWereUndone()
	{
		LightingPreset comet = Mode("comet").ToPreset();
		Library.Select(comet.Name);

		Library.Remember(Mode("comet"), comet with { Speed = 90 });
		Library.Remember(Mode("comet"), comet);

		Assert.IsEmpty(_settings.LightingPresetChanges);
	}

	[TestMethod]
	public void IgnoresSettingsTheModeDoesNotUse()
	{
		LightingPreset breathing = Mode("breathe").ToPreset();
		Library.Select(breathing.Name);

		Assert.IsNull(Library.Remember(Mode("breathe"), breathing with { Color2 = "ff0000", Direction = 2 }));
	}

	[TestMethod]
	public void SavesAndReplacesOwnPresets()
	{
		var mine = new LightingPreset("Mine", "comet", "ff0000", "000000", 50, 0);

		Assert.IsTrue(Library.Add(mine));
		Assert.IsTrue(Library.Add(mine with { Name = "mine", Speed = 80 }));

		Assert.AreEqual(1, Library.Own.Count);
		Assert.AreEqual(80, Library.Active?.Speed);
	}

	[TestMethod]
	public void RejectsNamesOfBuiltInPresets()
	{
		Assert.IsFalse(Library.Add(new LightingPreset("COMET", "comet", "ff0000", "000000", 50, 0)));
		Assert.AreEqual(0, _saves);
	}

	[TestMethod]
	public void ChangesOwnPresetInPlace()
	{
		Library.Add(new LightingPreset("Mine", "comet", "ff0000", "000000", 50, 0));

		Library.Remember(Mode("comet"), new LightingPreset("", "comet", "00ff00", "000000", 50, 0));

		Assert.AreEqual("00ff00", Library.Own[0].Color);
		Assert.IsEmpty(_settings.LightingPresetChanges);
	}

	[TestMethod]
	public void FollowsTheControllerAfterTheActivePresetIsDeleted()
	{
		Library.Add(new LightingPreset("Mine", "comet", "ff0000", "000000", 50, 0));

		Library.Delete("Mine");
		Library.Follow(Mode("comet"));

		Assert.AreEqual("Comet", Library.Active?.Name);
	}

	[TestMethod]
	public void KeepsAThemeWhoseModeThePlayedOneIs()
	{
		Library.Select("Ocean");

		Library.Follow(Mode("wave"));

		Assert.AreEqual("Ocean", Library.Active?.Name);
	}
}
