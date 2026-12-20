using TuringMonitor.Devices;

namespace TuringMonitor.Tests.Devices;

[TestClass]
public sealed class RgbEffectTests
{
	// COMMAND_SIZE in the sketch, with the terminating zero.
	private const int ControllerCommandSize = 1024;

	[TestMethod]
	public void WritesSteps()
	{
		var effect = new RgbEffect(new RgbEffectStep(500, "split", "1", "2", Turns: -2, Blinks: 3));

		Assert.AreEqual("500:split:steady:1:2:1:-2:3", effect.Steps);
		Assert.AreEqual(8, effect.Id.Length);
	}

	[TestMethod]
	public void LongestCommandFitsInTheController()
	{
		var step = new RgbEffectStep(60000, "sparkle", "ffffff", "ffffff", "steady", 16, -16, 32);
		var effect = new RgbEffect(Enumerable.Repeat(step, RgbEffect.MaxSteps).ToArray());
		string? command = RgbConfig.BuildCommand(RgbConfig.EffectMode, "ffffff", "ffffff", 100, 2, 100, "100", effect, "grb");

		Assert.IsNotNull(command);
		Assert.IsLessThan(ControllerCommandSize, command.Length);
	}

	[TestMethod]
	public void RejectsTooManySteps()
	{
		RgbEffectStep[] steps = Enumerable.Repeat(new RgbEffectStep(100, "solid", "1"), RgbEffect.MaxSteps + 1).ToArray();

		Assert.ThrowsExactly<ArgumentException>(() => new RgbEffect(steps));
	}
}
