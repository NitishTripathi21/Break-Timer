using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BreakReminder.Views;

/// <summary>
/// The appear animation shared by the panels that open on demand: a short fade
/// with the panel settling up from slightly small, which reads as the window
/// arriving rather than being switched on.
/// </summary>
internal static class WindowEntrance
{

    public static void Play(Window window, ScaleTransform scale, bool reduceMotion)
    {
        // Reduce motion promises a plain fade, so the scale is dropped whole
        // rather than shortened.
        if (reduceMotion)
        {
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleX = 1;
            scale.ScaleY = 1;
        }
        else
        {
            var grow = new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new QuarticEase { EasingMode = EasingMode.EaseOut }
            };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
        }

        // Deliberately no opacity fade. Driving a window's Opacity to zero and
        // relying on an animation to bring it back leaves the window invisible
        // if that animation never runs, which is a far worse failure than a
        // missing fade. The scale carries the entrance on its own.
        window.BeginAnimation(UIElement.OpacityProperty, null);
        window.Opacity = 1;
    }
}
