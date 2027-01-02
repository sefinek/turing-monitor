using System.Drawing;
using TuringMonitor.Theme;

namespace TuringMonitor.Tests.Theme;

[TestClass]
public sealed class TextLayoutTests
{
	[TestMethod]
	[DataRow("lt", 100f, 200f)]
	[DataRow("lm", 100f, 210f)]
	[DataRow("mm", 130f, 210f)]
	[DataRow("rm", 160f, 210f)]
	[DataRow("rb", 160f, 220f)]
	public void AnchorAlignsTextInsideAnUnmovedBox(string anchor, float textX, float textY)
	{
		(Rectangle box, PointF text) = TextLayout.Place(100, 200, 100, 40, 40, 20, 20, "left", anchor);

		Assert.AreEqual(new Rectangle(100, 200, 100, 40), box);
		Assert.AreEqual(new PointF(textX, textY), text);
	}

	[TestMethod]
	[DataRow("lt", 100, 200)]
	[DataRow("mm", 80, 190)]
	[DataRow("rb", 59, 179)]
	public void AnchorIsThePointOfTextWithoutWidth(string anchor, int left, int top)
	{
		(Rectangle box, PointF text) = TextLayout.Place(100, 200, 0, 0, 40, 20, 20, "left", anchor);

		Assert.AreEqual(new Rectangle(left, top, 41, 21), box);
		Assert.AreEqual(new PointF(left, top), text);
	}

	[TestMethod]
	[DataRow("left", 100f)]
	[DataRow("center", 130f)]
	[DataRow("right", 160f)]
	public void AlignAppliesWhenTheAnchorIsOnTheLeft(string align, float textX)
	{
		(_, PointF text) = TextLayout.Place(100, 200, 100, 40, 40, 20, 20, align, "lt");

		Assert.AreEqual(textX, text.X);
	}

	[TestMethod]
	public void BoxWithoutHeightIsAsTallAsTheFont()
	{
		(Rectangle box, _) = TextLayout.Place(0, 0, 100, 0, 40, 15, 30, "left", "lt");

		Assert.AreEqual(30, box.Height);
	}
}
