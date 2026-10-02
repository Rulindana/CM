using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using System;
using System.Threading.Tasks;

namespace SalesDashboard.Avalonia;

public partial class SplashWindow : Window
{
    private Control? _logo;
    private Control? _titleGroup;
    private Border? _line;
    private Control? _subtitleGroup;
    private Control? _dots;

    public Action? OnFinished { get; set; }

    public SplashWindow()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        _logo          = this.FindControl<Control>("LogoImage");
        _titleGroup    = this.FindControl<Control>("TitleGroup");
        _line          = this.FindControl<Border>("SeparatorLine");
        _subtitleGroup = this.FindControl<Control>("SubtitleGroup");
        _dots          = this.FindControl<Control>("DotsPanel");

        // Apply 3D shadow offsets
        SetOffset(this.FindControl<Control>("Sh1"), 6, 6);
        SetOffset(this.FindControl<Control>("Sh2"), 5, 5);
        SetOffset(this.FindControl<Control>("Sh3"), 4, 4);
        SetOffset(this.FindControl<Control>("Sh4"), 3, 3);
        SetOffset(this.FindControl<Control>("Sh5"), 2, 2);
        SetOffset(this.FindControl<Control>("Sh6"), 1, 1);
        SetOffset(this.FindControl<Control>("Ssh1"), 3, 3);
        SetOffset(this.FindControl<Control>("Ssh2"), 2, 2);
        SetOffset(this.FindControl<Control>("Ssh3"), 1, 1);

        Dispatcher.UIThread.Post(async () =>
        {
            await Task.Delay(100);

            // Logo zoom in
            await AnimateAsync(700, t =>
            {
                SetOpacity(_logo, t);
                SetScale(_logo, 0.2 + 0.8 * t);
            });

            // Title slides up
            await AnimateAsync(600, t =>
            {
                SetOpacity(_titleGroup, t);
                SetTranslateY(_titleGroup, 20 * (1 - t));
            });

            // Line + subtitle + dots together
            _ = AnimateAsync(400, t =>
            {
                SetOpacity(_line, t);
                if (_line != null) _line.Width = 220 * t;
            });
            _ = AnimateAsync(400, t =>
            {
                SetOpacity(_subtitleGroup, t);
                SetScale(_subtitleGroup, 0.7 + 0.3 * t);
            });
            await AnimateAsync(300, t => SetOpacity(_dots, t));

            await Task.Delay(800);
            OnFinished?.Invoke();
        });
    }

    private Task AnimateAsync(int ms, Action<double> apply)
    {
        var tcs   = new TaskCompletionSource();
        var start = DateTime.UtcNow;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000.0 / 30) };
        timer.Tick += (_, _) =>
        {
            var raw = (DateTime.UtcNow - start).TotalMilliseconds / ms;
            var p   = Math.Clamp(raw, 0, 1);
            // Ease-out cubic
            apply(1 - Math.Pow(1 - p, 3));
            if (p >= 1.0) { timer.Stop(); tcs.TrySetResult(); }
        };
        timer.Start();
        return tcs.Task;
    }

    private static void SetOpacity(Control? c, double v)
    {
        if (c != null) c.Opacity = v;
    }

    private static void SetScale(Control? c, double v)
    {
        if (c != null) c.RenderTransform = new ScaleTransform(v, v);
    }

    private static void SetTranslateY(Control? c, double v)
    {
        if (c != null) c.RenderTransform = new TranslateTransform(0, v);
    }

    private static void SetOffset(Control? c, double x, double y)
    {
        if (c != null) c.RenderTransform = new TranslateTransform(x, y);
    }
}
