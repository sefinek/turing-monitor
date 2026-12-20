using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using TuringMonitor.Devices;

namespace TuringMonitor.Charts;

// Hue from left to right, saturation from white at the bottom to full at the top.
public sealed class ColorPicker : FrameworkElement
{
	private const double MarkerRadius = 7;
	private const double CornerRadius = 8;

	private static readonly Brush Hues = Gradient(new Point(1, 0), Colors.Red, Colors.Yellow, Colors.Lime, Colors.Cyan, Colors.Blue, Colors.Magenta, Colors.Red);
	private static readonly Brush Whitening = Gradient(new Point(0, 1), Color.FromArgb(0, 255, 255, 255), Colors.White);
	private static readonly Pen MarkerOuter = FrozenPen(Colors.Black, 3);
	private static readonly Pen MarkerInner = FrozenPen(Colors.White, 1.5);

	private double _hue;
	private double _saturation;
	private bool _dragging;

	public ColorPicker()
	{
		Cursor = Cursors.Cross;
		Show(RgbColor.Default);
	}

	public event Action<string>? ColorChanged;

	// Raised once when the mouse is released, so the controller is not written while dragging.
	public event Action? ColorPicked;

	public void Show(string color)
	{
		// The rounded value being dragged would move the marker under the mouse.
		if (_dragging || !RgbColor.TryGetHueSaturation(color, out double hue, out double saturation))
			return;

		_hue = hue;
		_saturation = saturation;
		InvalidateVisual();
	}

	protected override void OnRender(DrawingContext dc)
	{
		var area = new Rect(0, 0, ActualWidth, ActualHeight);
		dc.DrawRoundedRectangle(Hues, null, area, CornerRadius, CornerRadius);
		dc.DrawRoundedRectangle(Whitening, null, area, CornerRadius, CornerRadius);

		var marker = new Point(_hue / 360 * ActualWidth, (1 - _saturation) * ActualHeight);
		dc.DrawEllipse(null, MarkerOuter, marker, MarkerRadius, MarkerRadius);
		dc.DrawEllipse(null, MarkerInner, marker, MarkerRadius, MarkerRadius);
	}

	protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
	{
		_dragging = CaptureMouse();
		Pick(e.GetPosition(this));
		e.Handled = true;
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		if (_dragging)
			Pick(e.GetPosition(this));
	}

	protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
	{
		if (!_dragging)
			return;

		ReleaseMouseCapture();
		ColorPicked?.Invoke();
	}

	protected override void OnLostMouseCapture(MouseEventArgs e)
	{
		_dragging = false;
	}

	private void Pick(Point mouse)
	{
		if (ActualWidth <= 0 || ActualHeight <= 0)
			return;

		// 360 would be shown at the left edge again.
		_hue = Math.Clamp(mouse.X / ActualWidth * 360, 0, 359.9);
		_saturation = Math.Clamp(1 - mouse.Y / ActualHeight, 0, 1);
		InvalidateVisual();
		ColorChanged?.Invoke(RgbColor.FromHueSaturation(_hue, _saturation));
	}

	private static LinearGradientBrush Gradient(Point end, params Color[] colors)
	{
		var stops = new GradientStopCollection(colors.Select((color, i) => new GradientStop(color, i / (double)(colors.Length - 1))));
		var brush = new LinearGradientBrush(stops, new Point(0, 0), end);
		brush.Freeze();
		return brush;
	}

	private static Pen FrozenPen(Color color, double thickness)
	{
		var pen = new Pen(new SolidColorBrush(color), thickness);
		pen.Freeze();
		return pen;
	}
}
