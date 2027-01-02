using System.Drawing;

namespace TuringMonitor.Theme;

public static class TextLayout
{
	public static (Rectangle Box, PointF Text) Place(int x, int y, int width, int height, int contentWidth, int contentHeight, float fontSize,
		string align, string anchor)
	{
		char horizontal = anchor.Length > 0 ? anchor[0] : 'l';
		char vertical = anchor.Length > 1 ? anchor[1] : 't';
		bool boxed = width > 0;

		int boxWidth = boxed ? width : contentWidth + 1;
		int boxHeight = height > 0 ? height : boxed ? Math.Max((int)Math.Ceiling(fontSize), contentHeight + 1) : contentHeight + 1;

		float dx = align switch
		{
			"center" => (boxWidth - contentWidth) / 2f,
			"right" => boxWidth - contentWidth,
			_ => 0f
		};

		if (!boxed)
		{
			int left = x - (horizontal == 'm' ? boxWidth / 2 : horizontal == 'r' ? boxWidth : 0);
			int top = y - (vertical == 'm' ? boxHeight / 2 : vertical is 'b' or 's' or 'd' ? boxHeight : 0);
			return (new Rectangle(left, top, boxWidth, boxHeight), new PointF(left + dx, top));
		}

		dx = horizontal switch
		{
			'm' => (boxWidth - contentWidth) / 2f,
			'r' => boxWidth - contentWidth,
			_ => dx
		};
		float dy = vertical switch
		{
			'm' => (boxHeight - contentHeight) / 2f,
			'b' or 's' or 'd' => boxHeight - contentHeight,
			_ => 0f
		};
		return (new Rectangle(x, y, boxWidth, boxHeight), new PointF(x + dx, y + dy));
	}
}
