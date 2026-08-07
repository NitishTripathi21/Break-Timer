using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace BreakReminder.ViewModels;

public sealed class BooleanToPauseTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? "Resume" : "Pause";
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => System.Windows.Data.Binding.DoNothing;
}

public sealed class BooleanToStartStopTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? "Start Routine" : "Stop Routine";
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => System.Windows.Data.Binding.DoNothing;
}

/// <summary>
/// Turns 0..1 progress into a dash pattern that draws that fraction of a
/// circle. WPF measures StrokeDashArray in multiples of StrokeThickness, so the
/// circumference is divided by the thickness before being split into the drawn
/// segment and the gap. Radius and Thickness must match the Ellipse in the XAML.
/// </summary>
public sealed class ProgressToArcConverter : IValueConverter
{
    public double Radius { get; set; } = 78;
    public double Thickness { get; set; } = 7;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var progress = value is double d && !double.IsNaN(d) ? Math.Clamp(d, 0, 1) : 0;
        var circumference = 2 * Math.PI * Radius / Thickness;
        var drawn = circumference * progress;
        return new DoubleCollection { drawn, circumference - drawn };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => System.Windows.Data.Binding.DoNothing;
}

public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
}

public sealed class BooleanToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var visible = value is true;
        if (Invert) visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => System.Windows.Data.Binding.DoNothing;
}
