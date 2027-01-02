using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using TuringMonitor.Devices;

namespace TuringMonitor.Charts;

public sealed record FanPreviewState(RgbFrame Frame, int Speed, int Brightness);

public sealed class FanPreview : FrameworkElement
{
	private const int FanCount = FanHistory.FanCount;

	// Scaled down, at the real rate the blades would seem to stand still or turn backwards.
	private const double RpmPerShownTurn = 1000;
	private const int BladeCount = 7;

	private static readonly Brush FrameBrush = Frozen(Color.FromRgb(0x0B, 0x0D, 0x12));
	private static readonly Brush HubBrush = Frozen(Color.FromRgb(0x1E, 0x23, 0x2E));
	private static readonly Brush BladeBrush = Frozen(Color.FromRgb(0x23, 0x29, 0x36));
	private static readonly Brush DarkLedBrush = Frozen(Color.FromRgb(0x2A, 0x31, 0x40));
	private static readonly Brush CaptionBrush = Frozen(Color.FromRgb(0x8A, 0x93, 0xA6));
	private static readonly Pen RimPen = FrozenPen(Color.FromRgb(0x2A, 0x31, 0x40));
	private static readonly Typeface CaptionTypeface = new("Segoe UI");

	private static readonly Geometry BladeShape = CreateBlade();

	private readonly Stopwatch _clock = new();
	private readonly double[] _angles = new double[FanCount];
	private FanPreviewState? _state;
	private FanStatus? _fans;
	private float _cycle;

	public FanPreview()
	{
		IsVisibleChanged += (_, e) =>
		{
			// Every frame, a slower timer would make fast blades stutter.
			CompositionTarget.Rendering -= Advance;
			if ((bool)e.NewValue)
			{
				_clock.Restart();
				CompositionTarget.Rendering += Advance;
			}
		};
	}

	// Without it there are no LEDs at all, while a null result means the lights are off.
	public Func<FanPreviewState?>? State
	{
		get;
		set
		{
			field = value;
			InvalidateVisual();
		}
	}

	public Func<FanStatus?>? Fans { get; set; }

	private void Advance(object? sender, EventArgs e)
	{
		float elapsed = MathF.Min((float)_clock.Elapsed.TotalMilliseconds, 500);
		_clock.Restart();
		FanPreviewState? state = State?.Invoke();
		FanStatus? fans = Fans?.Invoke();
		bool changed = state != _state || !ReferenceEquals(fans, _fans);
		_state = state;
		_fans = fans;
		if (_state is not null)
			_cycle = (_cycle + elapsed * RgbFrame.Rate(_state.Speed) / _state.Frame.Period) % RgbFrame.CycleWrap;

		bool spinning = false;
		for (int fan = 0; fan < FanCount; fan++)
		{
			int rpm = Rpm(fan) ?? 0;
			spinning |= rpm > 0;
			_angles[fan] = (_angles[fan] + elapsed / 1000 * rpm / RpmPerShownTurn * 360) % 360;
		}

		if (changed || spinning || _state is not null)
			InvalidateVisual();
	}

	private int? Rpm(int fan)
	{
		return _fans is not null && fan < _fans.Rpm.Count ? _fans.Rpm[fan] : null;
	}

	protected override void OnRender(DrawingContext dc)
	{
		double slot = ActualWidth / FanCount;
		double radius = Math.Min(slot, ActualHeight) / 2 - 8;
		if (radius <= 10)
			return;

		int count = State is null ? 0 : _state?.Frame.Count ?? 16;
		double ring = radius * 0.78;
		double led = Math.Clamp(Math.PI * ring / Math.Max(count, 1) * 0.75, 1.5, 5);
		var colors = new (Brush Core, Brush? Glow)[count];
		for (int i = 0; i < count; i++)
			colors[i] = LedBrushes(i);

		for (int fan = 0; fan < FanCount; fan++)
		{
			var center = new Point(slot * (fan + 0.5), ActualHeight / 2);
			dc.DrawEllipse(FrameBrush, RimPen, center, radius, radius);
			dc.PushTransform(new TranslateTransform(center.X, center.Y));
			dc.PushTransform(new ScaleTransform(radius, radius));
			for (int blade = 0; blade < BladeCount; blade++)
			{
				dc.PushTransform(new RotateTransform(_angles[fan] + blade * 360.0 / BladeCount));
				dc.DrawGeometry(BladeBrush, null, BladeShape);
				dc.Pop();
			}

			dc.Pop();
			dc.Pop();
			dc.DrawEllipse(HubBrush, RimPen, center, radius * 0.22, radius * 0.22);

			for (int i = 0; i < count; i++)
			{
				double angle = i * Math.Tau / count;
				var point = new Point(center.X + Math.Sin(angle) * ring, center.Y - Math.Cos(angle) * ring);
				if (colors[i].Glow is { } glow)
					dc.DrawEllipse(glow, null, point, led * 2.1, led * 2.1);
				dc.DrawEllipse(colors[i].Core, null, point, led, led);
			}

			DrawRpm(dc, fan, new Point(center.X + radius * 0.75, center.Y - radius));
		}
	}

	private void DrawRpm(DrawingContext dc, int fan, Point corner)
	{
		int? rpm = Rpm(fan);
		bool stopped = rpm == 0 && _fans?.PwmPercent > 0;
		string caption = stopped ? "STOP" : $"{rpm?.ToString(CultureInfo.InvariantCulture) ?? "-"} RPM";
		var text = new FormattedText(caption, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, CaptionTypeface,
			(double)FindResource("SecondaryFontSize"), stopped ? Brushes.Orange : CaptionBrush, null, TextFormattingMode.Display,
			VisualTreeHelper.GetDpi(this).PixelsPerDip);
		dc.DrawText(text, corner);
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
		return (Frozen(core), Frozen(glow));
	}

	// A swept blade of a fan with radius 1, in degrees clockwise from the top and distance from the center.
	private static Geometry CreateBlade()
	{
		static Point At(double degrees, double distance)
		{
			double angle = degrees * Math.PI / 180;
			return new Point(Math.Sin(angle) * distance, -Math.Cos(angle) * distance);
		}

		var geometry = new StreamGeometry();
		using (StreamGeometryContext context = geometry.Open())
		{
			context.BeginFigure(At(0, 0.2), true, true);
			context.BezierTo(At(4, 0.4), At(20, 0.58), At(46, 0.63), true, true);
			context.BezierTo(At(58, 0.66), At(70, 0.65), At(80, 0.59), true, true);
			context.BezierTo(At(62, 0.5), At(46, 0.36), At(40, 0.2), true, true);
		}

		geometry.Freeze();
		return geometry;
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
