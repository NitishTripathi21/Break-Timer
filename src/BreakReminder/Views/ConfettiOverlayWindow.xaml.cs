using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using BreakReminder.Interop;
using BreakReminder.Services;

namespace BreakReminder.Views;

public partial class ConfettiOverlayWindow : Window
{
    private readonly Random _random = new();
    private readonly List<Particle> _particles = [];
    private readonly Stopwatch _stopwatch = new();
    private readonly CaptureProtectionService _captureProtection;
    private bool _running;

    public ConfettiOverlayWindow(CaptureProtectionService captureProtection)
    {
        InitializeComponent();
        _captureProtection = captureProtection;
        _captureProtection.Register(this);
        SourceInitialized += (_, _) =>
        {
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            var style = User32.GetWindowLong(handle, User32.GWL_EXSTYLE);
            User32.SetWindowLong(handle, User32.GWL_EXSTYLE,
                style | User32.WS_EX_TRANSPARENT | User32.WS_EX_NOACTIVATE | User32.WS_EX_LAYERED);
        };
    }

    public void Play(System.Drawing.Rectangle bounds)
    {
        Left = bounds.Left;
        Top = bounds.Top;
        Width = bounds.Width;
        Height = bounds.Height;
        ParticleCanvas.Width = bounds.Width;
        ParticleCanvas.Height = bounds.Height;
        ParticleCanvas.Children.Clear();
        _particles.Clear();
        for (var i = 0; i < 120; i++)
        {
            var shape = CreateShape(i);
            var particle = new Particle(shape,
                _random.NextDouble() * Math.Max(1, bounds.Width),
                -_random.NextDouble() * 180 - 10,
                (_random.NextDouble() - 0.5) * 80,
                60 + _random.NextDouble() * 180,
                _random.NextDouble() * Math.PI * 2);
            _particles.Add(particle);
            ParticleCanvas.Children.Add(shape);
        }
        _running = true;
        _stopwatch.Restart();
        CompositionTarget.Rendering -= OnRendering;
        CompositionTarget.Rendering += OnRendering;
        Show();
    }

    private Shape CreateShape(int index)
    {
        Shape shape = (index % 3) switch
        {
            0 => new System.Windows.Shapes.Rectangle { Width = 12, Height = 5, RadiusX = 2, RadiusY = 2 },
            1 => new System.Windows.Shapes.Ellipse { Width = 9, Height = 9 },
            _ => new System.Windows.Shapes.Rectangle { Width = 5, Height = 18, RadiusX = 2, RadiusY = 2 }
        };
        var colors = new[] { "#09B8B1", "#FFAD1F", "#F4C5FF", "#4D8FD8", "#FF7C47" };
        shape.Fill = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(colors[index % colors.Length]));
        return shape;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (!_running) return;
        var seconds = _stopwatch.Elapsed.TotalSeconds;
        if (seconds >= 2.8)
        {
            Stop();
            return;
        }
        foreach (var particle in _particles)
        {
            particle.X += particle.VelocityX / 60;
            particle.Y += particle.VelocityY / 60;
            particle.VelocityY += 2.5;
            System.Windows.Controls.Canvas.SetLeft(particle.Shape, particle.X);
            System.Windows.Controls.Canvas.SetTop(particle.Shape, particle.Y);
            particle.Shape.RenderTransform = new RotateTransform((seconds * 180) % 360);
            particle.Shape.Opacity = Math.Clamp(1 - Math.Max(0, seconds - 2.1) / 0.7, 0, 1);
        }
    }

    public void Stop()
    {
        _running = false;
        CompositionTarget.Rendering -= OnRendering;
        _stopwatch.Stop();
        Hide();
        ParticleCanvas.Children.Clear();
        _particles.Clear();
    }

    private sealed class Particle(Shape shape, double x, double y, double velocityX, double velocityY, double rotation)
    {
        public Shape Shape { get; } = shape;
        public double X { get; set; } = x;
        public double Y { get; set; } = y;
        public double VelocityX { get; set; } = velocityX;
        public double VelocityY { get; set; } = velocityY;
        public double Rotation { get; } = rotation;
    }
}
