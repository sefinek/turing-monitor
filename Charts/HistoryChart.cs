using System.Globalization;
using System.Windows;
using System.Windows.Media;
using TuringMonitor.Devices;

namespace TuringMonitor.Charts;

public sealed record ChartSeries(string Name, Color Color, Func<FanSample, int?> Value);

public sealed class HistoryChart : FrameworkElement
{
	private const double LeftMargin = 46;
	private const double RightMargin = 10;
	private const double TopMargin = 24;
	private const double BottomMargin = 20;
	private const int HorizontalLines = 4;
	private const int TimeLabels = 5;
	// Samples come every 10 seconds, a longer break means the controller recorded nothing.
	private const double GapSeconds = 60;

	private static readonly Brush TextColor = Frozen(Color.FromRgb(150, 158, 175));
	private static readonly Pen GridPen = FrozenPen(Color.FromRgb(44, 50, 64), 1);

	private IReadOnlyList<FanSample> _samples = [];
	private IReadOnlyList<ChartSeries> _series = [];
	private int _step = 25;

	public string Title { get; set; } = "";

	public int Minimum { get; set; }

	// The top of the value axis grows in these steps until everything fits.
	public int Step
	{
		get => _step;
		set => _step = Math.Max(1, value);
	}

	public void Show(IReadOnlyList<FanSample> samples, params ChartSeries[] series)
	{
		_samples = samples;
		_series = series;
		InvalidateVisual();
	}

	protected override void OnRender(DrawingContext dc)
	{
		var plot = new Rect(LeftMargin, TopMargin,
			Math.Max(0, ActualWidth - LeftMargin - RightMargin), Math.Max(0, ActualHeight - TopMargin - BottomMargin));
		DrawLegend(dc);
		if (plot.Width < 1 || plot.Height < 1)
			return;

		int highest = _samples.SelectMany(s => _series.Select(series => series.Value(s))).Max() ?? Minimum;
		double range = Math.Max(1, (int)Math.Ceiling((highest - Minimum) / (double)Step)) * Step;

		for (int i = 0; i <= HorizontalLines; i++)
		{
			double y = Math.Round(plot.Bottom - plot.Height * i / HorizontalLines) + 0.5;
			dc.DrawLine(GridPen, new Point(plot.Left, y), new Point(plot.Right, y));
			FormattedText label = Text($"{Minimum + range * i / HorizontalLines:0}", TextColor);
			dc.DrawText(label, new Point(plot.Left - label.Width - 6, y - label.Height / 2));
		}

		if (_samples.Count == 0)
			return;

		DateTimeOffset first = _samples[0].Time;
		double span = Math.Max(1, (_samples[^1].Time - first).TotalSeconds);
		DrawTimeAxis(dc, plot, first, span);

		foreach (ChartSeries series in _series)
			dc.DrawGeometry(null, FrozenPen(series.Color, 1.5), BuildLine(series, plot, first, span, range));
	}

	// One averaged point per pixel column, so days of samples stay readable and cheap to draw.
	private StreamGeometry BuildLine(ChartSeries series, Rect plot, DateTimeOffset first, double span, double range)
	{
		var geometry = new StreamGeometry();
		double gap = Math.Max(GapSeconds, span / plot.Width * 2);

		using StreamGeometryContext context = geometry.Open();
		int column = -1;
		double sum = 0, previousSeconds = double.MinValue, columnSeconds = 0;
		int count = 0;
		bool drawing = false;

		void Flush()
		{
			if (count == 0)
				return;

			var point = new Point(plot.Left + columnSeconds / span * plot.Width, plot.Bottom - Math.Max(0, sum / count - Minimum) / range * plot.Height);
			if (drawing && columnSeconds - previousSeconds <= gap)
			{
				context.LineTo(point, true, false);
			}
			else
			{
				context.BeginFigure(point, false, false);
				// A short segment keeps an isolated point visible.
				context.LineTo(new Point(point.X + 1, point.Y), true, false);
			}

			drawing = true;
			previousSeconds = columnSeconds;
			sum = 0;
			count = 0;
		}

		foreach (FanSample sample in _samples)
		{
			if (series.Value(sample) is not { } value)
				continue;

			double seconds = (sample.Time - first).TotalSeconds;
			int next = (int)(seconds / span * plot.Width);
			if (next != column)
			{
				Flush();
				column = next;
				columnSeconds = seconds;
			}

			sum += value;
			count++;
		}

		Flush();
		return geometry;
	}

	private void DrawTimeAxis(DrawingContext dc, Rect plot, DateTimeOffset first, double span)
	{
		string format = span > 86400 ? "HH:mm, dd.MM" : "HH:mm";
		for (int i = 0; i < TimeLabels; i++)
		{
			double fraction = i / (double)(TimeLabels - 1);
			FormattedText label = Text(first.AddSeconds(span * fraction).ToLocalTime().ToString(format, CultureInfo.CurrentCulture), TextColor);
			double x = Math.Clamp(plot.Left + plot.Width * fraction - label.Width / 2, 0, Math.Max(0, ActualWidth - label.Width));
			dc.DrawText(label, new Point(x, plot.Bottom + 4));
		}
	}

	private void DrawLegend(DrawingContext dc)
	{
		FormattedText title = Text(Title, Brushes.White);
		dc.DrawText(title, new Point(LeftMargin, 2));

		double x = LeftMargin + title.Width + 18;
		foreach (ChartSeries series in _series)
		{
			FormattedText name = Text(series.Name, Frozen(series.Color));
			dc.DrawText(name, new Point(x, 2));
			x += name.Width + 14;
		}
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
