using System.Windows;

namespace BreakReminder.Views;

public enum RatingPromptChoice { Later, Rate, Never }

public partial class RatingPromptWindow : Window
{
    public RatingPromptWindow() => InitializeComponent();

    public RatingPromptChoice Choice { get; private set; } = RatingPromptChoice.Later;

    private void Rate_Click(object sender, RoutedEventArgs e)
    {
        Choice = RatingPromptChoice.Rate;
        Close();
    }

    private void Later_Click(object sender, RoutedEventArgs e) => Close();

    private void Never_Click(object sender, RoutedEventArgs e)
    {
        Choice = RatingPromptChoice.Never;
        Close();
    }
}
