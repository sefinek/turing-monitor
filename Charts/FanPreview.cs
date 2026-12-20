using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using TuringMonitor.Devices;

namespace TuringMonitor.Charts;

public sealed record FanPreviewState(RgbFrame Frame, int Speed, int Brightness);

public sealed class FanPreview : FrameworkElement
{
	private const int FanCount = 3;

	private static readonly Brush FrameBrush = Frozen(Color.FromRgb(0x0B, 0x0D, 0x12));
	private static readonly Brush HubBrush = Frozen(Color.FromRgb(0x1E, 0x23, 0x2E));
	private static readonly Brush BladeBrush = Frozen(Color.FromRgb(0x17, 0x1B, 0x24));
	private static readonly Brush DarkLedBrush = Frozen(Color.FromRgb(0x2A, 0x31, 0x40));
	private static readonly Pen RimPen = FrozenPen(Color.FromRgb(0x2A, 0x31, 0x40));

	private readonly DispatcherTimer _timer;
	private readonly Stopwatch _clock = new();
	private float _cycle;

	public FanPreview()
	{
		_timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(30) };
		_timer.Tick += (_, _) => Advance();
		IsVisibleChanged += (_, e) =>
		{
			if ((bool)e.NewValue)
			{
				_clock.Restart();
				_timer.Start();
			}
			else
			{
				_timer.Stop();
			}
		};
	}

	// Returns null while the lights are off.
	public Func<FanPreviewState?>? State { get; set; }

	private FanPreviewState? _state;

	private void Advance()
	{
		float elapsed = (float)_clock.Elapsed.TotalMilliseconds;
		_clock.Restart();
		_state = State?.Invoke();
		if (_state is not null)
			_cycle = (_cycle + MathF.Min(elapsed, 500) * RgbFrame.Rate(_state.Speed) / _state.Frame.Period) % RgbFrame.CycleWrap;

		InvalidateVisual();
	}

	protected override void OnRender(DrawingContext dc)
	{
		double slot = ActualWidth / FanCount;
		double radius = Math.Min(slot, ActualHeight) / 2 - 8;
		if (radius <= 10)
			return;

		int count = _state?.Frame.Count ?? 16;
		double ring = radius * 0.78;
		double led = Math.Clamp(Math.PI * ring / count * 0.75, 1.5, 5);
		var colors = new (Brush Core, Brush? Glow)[count];
		for (int i = 0; i < count; i++)
			colors[i] = LedBrushes(i);

		for (int fan = 0; fan < FanCount; fan++)
		{
			var center = new Point(slot * (fan + 0.5), ActualHeight / 2);
			dc.DrawEllipse(FrameBrush, RimPen, center, radius, radius);
			for (int blade = 0; blade < 7; blade++)
			{
				double angle = blade * Math.Tau / 7;
				var middle = new Point(center.X + Math.Sin(angle) * radius * 0.34, center.Y - Math.Cos(angle) * radius * 0.34);
				dc.PushTransform(new RotateTransform(angle * 180 / Math.PI + 28, middle.X, middle.Y));
				dc.DrawEllipse(BladeBrush, null, middle, radius * 0.14, radius * 0.27);
				dc.Pop();
			}

			dc.DrawEllipse(HubBrush, RimPen, center, radius * 0.22, radius * 0.22);

			for (int i = 0; i < count; i++)
			{
				double angle = i * Math.Tau / count;
				var point = new Point(center.X + Math.Sin(angle) * ring, center.Y - Math.Cos(angle) * ring);
				if (colors[i].Glow is { } glow)
					dc.DrawEllipse(glow, null, point, led * 2.1, led * 2.1);
				dc.DrawEllipse(colors[i].Core, null, point, led, led);
			}
		}
	}

	private (Brush Core, Brush? Glow) LedBrushes(int index)
	{
		if (_state is null || _state.Brightness == 0)
			return (DarkLedBrush, null);

		int value = _state.Frame.Led(index, _cycle);
		var color = Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
		int strongest = Math.Max(color.R, Math.Max(color.G, color.B));
		if (strongest < 8)
			return (DarkLedBrush, null);

		// A screen is far dimmer than a LED, so the lowest levels are lifted.
		double level = 0.4 + 0.6 * _state.Brightness / 100.0;
		var core = Color.FromArgb((byte)(255 * level), color.R, color.G, color.B);
		var glow = Color.FromArgb((byte)(strongest * level * 0.22), color.R, color.G, color.B);
		return (new SolidColorBrush(core), new SolidColorBrush(glow));
	}

	private static Brush Frozen(Color color)
	{
		var brush = new SolidColorBrush(color);
		brush.Freeze();
		return brush;
	}

	private static Pen FrozenPen(Color color)
	{
		var pen = new Pen(Frozen(color), 1);
		pen.Freeze();
		return pen;
	}
}
