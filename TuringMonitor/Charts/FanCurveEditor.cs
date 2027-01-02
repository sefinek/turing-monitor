using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using TuringMonitor.Devices;

namespace TuringMonitor.Charts;

// The fan curve as a graph with draggable points.
public sealed class FanCurveEditor : FrameworkElement
{
	private const int MinTemperature = 30;
	private const int PercentStep = 5;
	private const double LeftMargin = 40;
	private const double RightMargin = 16;
	private const double TopMargin = 22;
	private const double BottomMargin = 22;
	private const double PointRadius = 6;
	private const double GrabRadius = 16;

	private static readonly Brush TextColor = Frozen(Color.FromRgb(150, 158, 175));
	private static readonly Brush PointColor = Frozen(Color.FromRgb(95, 140, 245));
	private static readonly Pen GridPen = FrozenPen(Color.FromRgb(44, 50, 64), 1);
	private static readonly Pen CurvePen = FrozenPen(Color.FromRgb(95, 140, 245), 2);

	private FanCurvePoint[] _points = FanCurve.Parse(FanCurve.Default);
	private int _dragged = -1;
	private int _selected;

	public FanCurveEditor()
	{
		Cursor = Cursors.Hand;
		Focusable = true;
		SetResourceReference(FocusVisualStyleProperty, "KeyboardFocus");
	}

	public event Action? PointsChanged;

	public IReadOnlyList<FanCurvePoint> Points
	{
		get => _points;
		set
		{
			_points = value.ToArray();
			InvalidateVisual();
			PointsChanged?.Invoke();
		}
	}

	private Rect Plot => new(LeftMargin, TopMargin,
		Math.Max(1, ActualWidth - LeftMargin - RightMargin), Math.Max(1, ActualHeight - TopMargin - BottomMargin));

	protected override void OnRender(DrawingContext dc)
	{
		Rect plot = Plot;

		// A transparent background, so the gaps between lines also receive the mouse.
		dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));

		for (int percent = 0; percent <= 100; percent += 25)
		{
			Point at = ToScreen(MinTemperature, percent);
			dc.DrawLine(GridPen, at, new Point(plot.Right, at.Y));
			FormattedText label = Text($"{percent}%", TextColor);
			dc.DrawText(label, new Point(plot.Left - label.Width - 6, at.Y - label.Height / 2));
		}

		for (int temperature = MinTemperature; temperature <= FanCurve.MaxTemperature; temperature += 10)
		{
			Point at = ToScreen(temperature, 0);
			dc.DrawLine(GridPen, at, new Point(at.X, plot.Top));
			FormattedText label = Text($"{temperature}°", TextColor);
			dc.DrawText(label, new Point(at.X - label.Width / 2, plot.Bottom + 5));
		}

		// Below the first and above the last point the speed stays constant.
		Point previous = ToScreen(MinTemperature, _points[0].Percent);
		foreach (FanCurvePoint point in _points)
		{
			Point next = ToScreen(point.Temperature, point.Percent);
			dc.DrawLine(CurvePen, previous, next);
			previous = next;
		}

		dc.DrawLine(CurvePen, previous, ToScreen(FanCurve.MaxTemperature, _points[^1].Percent));

		for (int i = 0; i < _points.Length; i++)
		{
			Point center = ToScreen(_points[i].Temperature, _points[i].Percent);
			if (IsKeyboardFocused && i == _selected)
				dc.DrawEllipse(null, CurvePen, center, PointRadius * 2, PointRadius * 2);
			dc.DrawEllipse(Brushes.White, null, center, PointRadius, PointRadius);
			dc.DrawEllipse(PointColor, null, center, PointRadius / 2, PointRadius / 2);

			// Labels alternate above and below, so close points stay readable.
			FormattedText label = Text($"{_points[i].Temperature}° {_points[i].Percent}%", i == _dragged ? Brushes.White : TextColor);
			double y = i % 2 == 0 ? center.Y - label.Height - 8 : center.Y + 8;
			dc.DrawText(label, new Point(
				Math.Clamp(center.X - label.Width / 2, 0, Math.Max(0, ActualWidth - label.Width)),
				Math.Clamp(y, 0, Math.Max(0, ActualHeight - label.Height))));
		}
	}

	protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
	{
		Point mouse = e.GetPosition(this);
		double best = GrabRadius;
		for (int i = 0; i < _points.Length; i++)
		{
			double distance = (ToScreen(_points[i].Temperature, _points[i].Percent) - mouse).Length;
			if (distance <= best)
			{
				best = distance;
				_dragged = i;
			}
		}

		if (_dragged >= 0)
		{
			_selected = _dragged;
			Focus();
			CaptureMouse();
			InvalidateVisual();
			e.Handled = true;
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		if (_dragged < 0)
			return;

		Rect plot = Plot;
		Point mouse = e.GetPosition(this);
		int temperature = (int)Math.Round(MinTemperature + (mouse.X - plot.Left) / plot.Width * (FanCurve.MaxTemperature - MinTemperature));
		int percent = (int)Math.Round((plot.Bottom - mouse.Y) / plot.Height * 100 / PercentStep) * PercentStep;
		MovePoint(_dragged, temperature, percent);
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);

		FanCurvePoint point = _points[_selected];
		switch (e.Key)
		{
			case Key.PageUp:
				_selected = Math.Min(_selected + 1, _points.Length - 1);
				InvalidateVisual();
				break;
			case Key.PageDown:
				_selected = Math.Max(_selected - 1, 0);
				InvalidateVisual();
				break;
			case Key.Left:
				MovePoint(_selected, point.Temperature - 1, point.Percent);
				break;
			case Key.Right:
				MovePoint(_selected, point.Temperature + 1, point.Percent);
				break;
			case Key.Up:
				MovePoint(_selected, point.Temperature, point.Percent + PercentStep);
				break;
			case Key.Down:
				MovePoint(_selected, point.Temperature, point.Percent - PercentStep);
				break;
			default:
				return;
		}

		e.Handled = true;
	}

	protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
	{
		base.OnGotKeyboardFocus(e);
		InvalidateVisual();
	}

	protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
	{
		base.OnLostKeyboardFocus(e);
		InvalidateVisual();
	}

	protected override AutomationPeer OnCreateAutomationPeer()
	{
		return new FrameworkElementAutomationPeer(this);
	}

	// A point cannot pass its neighbors, the controller needs increasing temperatures.
	private void MovePoint(int index, int temperature, int percent)
	{
		int lowest = index > 0 ? _points[index - 1].Temperature + 1 : MinTemperature;
		int highest = index < _points.Length - 1 ? _points[index + 1].Temperature - 1 : FanCurve.MaxTemperature;
		_points[index] = new FanCurvePoint(Math.Clamp(temperature, lowest, Math.Max(lowest, highest)), Math.Clamp(percent, 0, 100));
		InvalidateVisual();
		PointsChanged?.Invoke();
	}

	protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
	{
		if (_dragged >= 0)
			ReleaseMouseCapture();
	}

	protected override void OnLostMouseCapture(MouseEventArgs e)
	{
		_dragged = -1;
		InvalidateVisual();
	}

	private Point ToScreen(int temperature, int percent)
	{
		Rect plot = Plot;
		double x = (Math.Clamp(temperature, MinTemperature, FanCurve.MaxTemperature) - MinTemperature) / (double)(FanCurve.MaxTemperature - MinTemperature);
		return new Point(plot.Left + x * plot.Width, plot.Bottom - percent / 100.0 * plot.Height);
	}

	private FormattedText Text(string text, Brush brush)
	{
		return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 12,
			brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
	}

	private static SolidColorBrush Frozen(Color color)
	{
		var brush = new SolidColorBrush(color);
		brush.Freeze();
		return brush;
	}

	private static Pen FrozenPen(Color color, double thickness)
	{
		var pen = new Pen(Frozen(color), thickness);
		pen.Freeze();
		return pen;
	}
}
