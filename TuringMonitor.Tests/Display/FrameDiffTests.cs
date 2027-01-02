using TuringMonitor.Display;

namespace TuringMonitor.Tests.Display;

[TestClass]
public sealed class FrameDiffTests
{
	private const int Width = 20;
	private const int Height = 10;
	private const int BandHeight = 4;

	[TestMethod]
	public void FindsNothingInIdenticalFrames()
	{
		byte[] frame = new byte[Width * Height * 2];

		Assert.IsFalse(FrameDiff.TryFindChangedColumns(frame, (byte[])frame.Clone(), Width, 0, Height, out _, out int columns));
		Assert.AreEqual(0, columns);
	}

	[TestMethod]
	[DataRow(0, 0)]
	[DataRow(0, 1)]
	[DataRow(7, 0)]
	[DataRow(7, 1)]
	[DataRow(Width - 1, 0)]
	[DataRow(Width - 1, 1)]
	public void FindsPixelWhenOnlyOneOfItsBytesChanges(int column, int byteIndex)
	{
		byte[] previous = new byte[Width * Height * 2];
		byte[] frame = (byte[])previous.Clone();
		frame[(2 * Width + column) * 2 + byteIndex] = 1;

		Assert.IsTrue(FrameDiff.TryFindChangedColumns(frame, previous, Width, 0, BandHeight, out int left, out int columns));
		Assert.AreEqual(column, left);
		Assert.AreEqual(1, columns);
	}

	[TestMethod]
	public void IgnoresChangesOutsideTheGivenRows()
	{
		byte[] previous = new byte[Width * Height * 2];
		byte[] frame = (byte[])previous.Clone();
		frame[BandHeight * Width * 2] = 1;

		Assert.IsFalse(FrameDiff.TryFindChangedColumns(frame, previous, Width, 0, BandHeight, out _, out _));
	}

	[TestMethod]
	public void SendingOnlyChangedRegionsRebuildsTheWholeFrame()
	{
		var random = new Random(1);
		byte[] screen = new byte[Width * Height * 2];
		byte[] previous = (byte[])screen.Clone();
		byte[] region = new byte[Width * BandHeight * 2];

		for (int step = 0; step < 200; step++)
		{
			byte[] frame = (byte[])previous.Clone();
			for (int change = random.Next(6); change > 0; change--)
				frame[random.Next(frame.Length)] = (byte)random.Next(256);

			for (int top = 0; top < Height; top += BandHeight)
			{
				int rows = Math.Min(BandHeight, Height - top);
				if (!FrameDiff.TryFindChangedColumns(frame, previous, Width, top, rows, out int left, out int columns))
					continue;

				FrameDiff.CopyRegion(frame, Width, left, top, columns, rows, region);
				for (int row = 0; row < rows; row++)
					Array.Copy(region, row * columns * 2, screen, ((top + row) * Width + left) * 2, columns * 2);
			}

			CollectionAssert.AreEqual(frame, screen);
			previous = frame;
		}
	}
}
