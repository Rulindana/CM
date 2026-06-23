using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Threading;

namespace SalesDashboard.Avalonia;

public partial class LineChart : UserControl
{
    public static readonly StyledProperty<IList?> ValuesProperty =
        AvaloniaProperty.Register<LineChart, IList?>(nameof(Values));

    public static readonly StyledProperty<IList?> LabelsProperty =
        AvaloniaProperty.Register<LineChart, IList?>(nameof(Labels));

    static LineChart()
    {
        ValuesProperty.Changed.AddClassHandler<LineChart>((c, _) => c.Render());
        LabelsProperty.Changed.AddClassHandler<LineChart>((c, _) => c.Render());
    }

    public LineChart()
    {
        InitializeComponent();
        AttachedToVisualTree += (_, _) =>
        {
            Render();
            // Render again after layout has a real size (prevents "blank chart" on first load).
            Dispatcher.UIThread.Post(Render, DispatcherPriority.Background);
        };
        SizeChanged += (_, _) => Render();
        if (PART_Canvas is not null)
        {
            PART_Canvas.SizeChanged += (_, _) => Render();
        }
    }

    public IList? Values
    {
        get => GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public IList? Labels
    {
        get => GetValue(LabelsProperty);
        set => SetValue(LabelsProperty, value);
    }

    private void Render()
    {
        if (PART_Canvas is null) return;
        PART_Canvas.Children.Clear();

        var values = Values;
        if (values is null || values.Count == 0)
        {
            PART_Canvas.Children.Add(new TextBlock
            {
                Text = "No data",
                Foreground = new SolidColorBrush(Color.Parse("#8B97A7")),
                FontSize = 12,
            });
            Canvas.SetLeft(PART_Canvas.Children[^1], 10);
            Canvas.SetTop(PART_Canvas.Children[^1], 10);
            return;
        }

        var doubles = new List<double>();
        foreach (var v in values)
        {
            if (v is null) continue;
            if (v is double d) doubles.Add(d);
            else if (v is float f) doubles.Add(f);
            else if (v is decimal m) doubles.Add((double)m);
            else if (double.TryParse(v.ToString(), out var parsed)) doubles.Add(parsed);
        }
        if (doubles.Count == 0) return;

        var w = Math.Max(1, PART_Canvas.Bounds.Width);
        var h = Math.Max(1, PART_Canvas.Bounds.Height);
        // If the control hasn't been measured yet, defer.
        if (w <= 1 || h <= 1)
        {
            Dispatcher.UIThread.Post(Render, DispatcherPriority.Background);
            return;
        }
        var padX = 10.0;
        var padY = 10.0;
        var plotW = Math.Max(1, w - padX * 2);
        var plotH = Math.Max(1, h - padY * 2);

        var min = doubles.Min();
        var max = doubles.Max();
        if (Math.Abs(max - min) < 0.00001) { max = min + 1; }

        var poly = new Polyline
        {
            Stroke = new SolidColorBrush(Color.Parse("#F2D84A")),
            StrokeThickness = 2.5,
        };

        for (var i = 0; i < doubles.Count; i++)
        {
            var x = padX + (doubles.Count == 1 ? 0 : (plotW * i / (doubles.Count - 1)));
            var normalized = (doubles[i] - min) / (max - min);
            var y = padY + (plotH * (1 - normalized));
            poly.Points.Add(new global::Avalonia.Point(x, y));
        }

        // faint baseline grid
        for (var i = 0; i < 4; i++)
        {
            var y = padY + plotH * i / 3.0;
            PART_Canvas.Children.Add(new Line
            {
                StartPoint = new global::Avalonia.Point(padX, y),
                EndPoint = new global::Avalonia.Point(padX + plotW, y),
                Stroke = new SolidColorBrush(Color.Parse("#2E3C56")),
                StrokeThickness = 1,
            });
        }

        PART_Canvas.Children.Add(poly);

        // Points
        for (var i = 0; i < poly.Points.Count; i++)
        {
            var pt = poly.Points[i];
            PART_Canvas.Children.Add(new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = new SolidColorBrush(Color.Parse("#F2D84A")),
                Stroke = new SolidColorBrush(Color.Parse("#0B1220")),
                StrokeThickness = 1,
            });
            Canvas.SetLeft(PART_Canvas.Children[^1], pt.X - 3);
            Canvas.SetTop(PART_Canvas.Children[^1], pt.Y - 3);
        }

        // labels (first/last)
        var labels = Labels;
        if (labels is { Count: > 0 })
        {
            var n = Math.Min(labels.Count, doubles.Count);
            for (var i = 0; i < n; i++)
            {
                var text = labels[i]?.ToString() ?? "";
                AddLabel(i, text, i, n);
            }
        }

        void AddLabel(int index, string text, int order, int total)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            var x = padX + (doubles.Count == 1 ? 0 : (plotW * index / (doubles.Count - 1)));
            var dense = total > 12;
            var fontSize = dense ? 9 : 10;
            var tb = new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush(Color.Parse("#8B97A7")),
                FontSize = fontSize,
            };

            // When there are many labels (e.g. 31 days), rotate to avoid overlap.
            if (dense)
            {
                tb.RenderTransformOrigin = new RelativePoint(0, 0, RelativeUnit.Relative);
                tb.RenderTransform = new RotateTransform(-45);
            }

            PART_Canvas.Children.Add(tb);

            // Stagger rows a bit to reduce collisions.
            var baseY = h - (dense ? 6 : 18);
            var rowOffset = dense ? ((order % 2 == 0) ? 0 : 10) : 0;
            Canvas.SetTop(tb, baseY - rowOffset);

            // Clamp within the canvas so last labels stay visible.
            var left = x;
            if (!dense && order == total - 1) left = x - 60;
            Canvas.SetLeft(tb, Math.Clamp(left, 0, Math.Max(0, w - 70)));
        }
    }
}
