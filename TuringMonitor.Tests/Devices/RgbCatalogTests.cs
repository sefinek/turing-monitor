using TuringMonitor.Configuration;
using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class RgbCatalogTests
{
	[TestMethod]
	public void EffectsAreToldApartByTheController()
	{
		string[] ids = RgbCatalog.Modes.Where(m => m.Effect is not null).Select(m => m.Effect!.Id).ToArray();

		CollectionAssert.AllItemsAreUnique(ids);
	}

	[TestMethod]
	public void PresetNamesAreUniqueAndTheirModesExist()
	{
		string[] names = RgbCatalog.Modes.Select(m => m.Name).Concat(RgbCatalog.Themes.Select(t => t.Name)).ToArray();

		CollectionAssert.AllItemsAreUnique(names.Select(n => n.ToUpperInvariant()).ToArray());
		foreach (LightingPreset theme in RgbCatalog.Themes)
			Assert.IsTrue(RgbCatalog.Modes.Any(m => m.Value == theme.Mode), theme.Name);
	}

	// The limits of parseStep() in the sketch.
	[TestMethod]
	public void StepsAreAcceptedByTheController()
	{
		foreach (RgbEffectStep step in RgbCatalog.Modes.SelectMany(m => m.Effect?.Timeline ?? []))
		{
			Assert.IsTrue(step.Milliseconds is >= 20 and <= 60000, step.ToString());
			Assert.IsTrue(step.Parts is >= 1 and <= 16 && step.Turns is >= -16 and <= 16 && step.Blinks is >= 0 and <= 32, step.ToString());
		}
	}

	[TestMethod]
	public void EveryEffectCanBeDrawn()
	{
		foreach (RgbModeOption mode in RgbCatalog.Modes.Where(m => m.Value != "off"))
		{
			var frame = new RgbFrame(mode.Effect, 0xff0000, 0x0000ff, 2, 24, 60);
			for (float cycle = 0; cycle < 2; cycle += 0.01f)
			{
				for (int led = 0; led < frame.Count; led++)
					Assert.IsTrue(frame.Led(led, cycle) is >= 0 and <= 0xffffff, mode.Name);
			}
		}
	}

	[TestMethod]
	public void SmallRingShowsOnlyAPartOfTheSpectrum()
	{
		var ring = new RgbFrame(null, 0, 0, 0, 8, 60);
		RgbFrame strip = ring with { Count = 40 };

		for (int led = 0; led < ring.Count; led++)
			Assert.AreEqual(strip.Led(led, 0.3f), ring.Led(led, 0.3f));
	}

	[TestMethod]
	public void SeparatesAddressableEffects()
	{
		Assert.IsFalse(RgbEffects.Breathing.Addressable);
		Assert.IsFalse(RgbEffects.ColorCycle.Addressable);
		Assert.IsTrue(RgbEffects.Comet.Addressable);
		Assert.IsTrue(RgbEffects.DoubleRainbow.Addressable);
	}
}
