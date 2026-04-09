using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace JetDataTransfer.UI.Views.Controls;

public partial class StepIndicator : UserControl
{
    public static readonly DependencyProperty StepNumberProperty =
        DependencyProperty.Register(nameof(StepNumber), typeof(int), typeof(StepIndicator));
    public static readonly DependencyProperty StepLabelProperty =
        DependencyProperty.Register(nameof(StepLabel), typeof(string), typeof(StepIndicator));
    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(StepIndicator),
            new PropertyMetadata(false, OnStateChanged));
    public static readonly DependencyProperty IsCompletedProperty =
        DependencyProperty.Register(nameof(IsCompleted), typeof(bool), typeof(StepIndicator),
            new PropertyMetadata(false, OnStateChanged));

    public int StepNumber { get => (int)GetValue(StepNumberProperty); set => SetValue(StepNumberProperty, value); }
    public string StepLabel { get => (string)GetValue(StepLabelProperty); set => SetValue(StepLabelProperty, value); }
    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
    public bool IsCompleted { get => (bool)GetValue(IsCompletedProperty); set => SetValue(IsCompletedProperty, value); }

    public StepIndicator() => InitializeComponent();

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((StepIndicator)d).UpdateVisuals();

    private void UpdateVisuals()
    {
        if (IsCompleted)
        {
            CircleBg.Fill = new SolidColorBrush(Color.FromRgb(34, 197, 94)); // green
            CircleBg.Stroke = Brushes.Transparent;
            StepNumberText.Visibility = Visibility.Collapsed;
            CheckIcon.Visibility = Visibility.Visible;
        }
        else if (IsActive)
        {
            var accent = TryFindResource("SystemAccentColorPrimaryBrush") as SolidColorBrush
                         ?? new SolidColorBrush(Color.FromRgb(0, 103, 192));
            CircleBg.Fill = accent;
            CircleBg.Stroke = Brushes.Transparent;
            StepNumberText.Foreground = Brushes.White;
            StepNumberText.Visibility = Visibility.Visible;
            CheckIcon.Visibility = Visibility.Collapsed;
        }
        else
        {
            CircleBg.Fill = Brushes.Transparent;
            StepNumberText.Visibility = Visibility.Visible;
            CheckIcon.Visibility = Visibility.Collapsed;
        }
    }
}
