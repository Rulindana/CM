using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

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
        AttachedToVisualTree += (_, _) => Render();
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
        if (values is null || values.Count == 0) return;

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
            StrokeThickness = 2,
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
                Stroke = new SolidColorBrush(Color.Parse("#243044")),
                StrokeThickness = 1,
            });
        }

        PART_Canvas.Children.Add(poly);

        // labels (first/last)
        var labels = Labels;
        if (labels is { Count: > 0 })
        {
            AddLabel(0, labels[0]?.ToString() ?? "");
            AddLabel(doubles.Count - 1, labels[Math.Min(labels.Count - 1, doubles.Count - 1)]?.ToString() ?? "", alignRight: true);
        }

        void AddLabel(int index, string text, bool alignRight = false)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            var x = padX + (doubles.Count == 1 ? 0 : (plotW * index / (doubles.Count - 1)));
            var tb = new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush(Color.Parse("#8B97A7")),
                FontSize = 10,
            };
            PART_Canvas.Children.Add(tb);
            Canvas.SetTop(tb, h - 18);
            Canvas.SetLeft(tb, alignRight ? Math.Max(0, x - 60) : x);
        }
    }
}
