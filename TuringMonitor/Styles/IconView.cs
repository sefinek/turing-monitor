using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace TuringMonitor.Styles;

// Draws a geometry from Icons.xaml on the grid of its SVG, in the inherited text color. A single element, unlike
// a Path in a Viewbox, and every icon keeps its margins, where Path.Stretch would blow narrow ones up.
public sealed class IconView : FrameworkElement
{
	private const double DefaultSize = 16;

	public static readonly DependencyProperty GridSizeProperty = DependencyProperty.Register(nameof(GridSize), typeof(double), typeof(IconView),
		new FrameworkPropertyMetadata(24.0, FrameworkPropertyMetadataOptions.AffectsRender));

	public static readonly DependencyProperty DataProperty = DependencyProperty.Register(nameof(Data), typeof(Geometry), typeof(IconView),
		new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

	// Icons drawn with lines set it, the others are filled.
	public static readonly DependencyProperty StrokeThicknessProperty = DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(IconView),
		new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

	public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(IconView),
		new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

	public Geometry? Data
	{
		get => (Geometry?)GetValue(DataProperty);
		set => SetValue(DataProperty, value);
	}

	public double GridSize
	{
		get => (double)GetValue(GridSizeProperty);
		set => SetValue(GridSizeProperty, value);
	}

	public double StrokeThickness
	{
		get => (double)GetValue(StrokeThicknessProperty);
		set => SetValue(StrokeThicknessProperty, value);
	}

	protected override Size MeasureOverride(Size availableSize)
	{
		return new Size(DefaultSize, DefaultSize);
	}

	protected override void OnRender(DrawingContext dc)
	{
		if (Data is null)
			return;

		var brush = (Brush)GetValue(ForegroundProperty);
		Pen? pen = StrokeThickness > 0
			? new Pen(brush, StrokeThickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }
			: null;
		double scale = Math.Min(ActualWidth, ActualHeight) / GridSize;
		dc.PushTransform(new ScaleTransform(scale, scale));
		dc.DrawGeometry(pen is null ? brush : null, pen, Data);
		dc.Pop();
	}
}
