namespace TuringMonitor.Display;

public static class FrameDiff
{
	private const int BytesPerPixel = 2;

	public static bool TryFindChangedColumns(ReadOnlySpan<byte> frame, ReadOnlySpan<byte> previous, int width, int top, int rows,
		out int left, out int columns)
	{
		int rowBytes = width * BytesPerPixel;
		int first = width;
		int last = -1;
		for (int row = top; row < top + rows; row++)
		{
			ReadOnlySpan<byte> now = frame.Slice(row * rowBytes, rowBytes);
			ReadOnlySpan<byte> before = previous.Slice(row * rowBytes, rowBytes);
			int start = now.CommonPrefixLength(before);
			if (start == rowBytes)
				continue;

			int end = rowBytes - 1;
			while (now[end] == before[end])
				end--;

			first = Math.Min(first, start / BytesPerPixel);
			last = Math.Max(last, end / BytesPerPixel);
		}

		left = last < 0 ? 0 : first;
		columns = last < 0 ? 0 : last - first + 1;
		return last >= 0;
	}

	public static void CopyRegion(ReadOnlySpan<byte> frame, int width, int left, int top, int columns, int rows, Span<byte> region)
	{
		int regionRowBytes = columns * BytesPerPixel;
		for (int row = 0; row < rows; row++)
			frame.Slice(((top + row) * width + left) * BytesPerPixel, regionRowBytes).CopyTo(region[(row * regionRowBytes)..]);
	}
}
