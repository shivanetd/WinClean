using System.Windows;
using System.Windows.Controls;

namespace WinClean.App.Controls;

/// <summary>
/// Lays children out left to right, each taking a share of the width equal to its
/// <see cref="WeightProperty"/>. Used for the Mac-style stacked storage bar.
/// </summary>
public sealed class ProportionalPanel : Panel
{
    public static readonly DependencyProperty WeightProperty = DependencyProperty.RegisterAttached(
        "Weight", typeof(double), typeof(ProportionalPanel),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    public static double GetWeight(DependencyObject d) => (double)d.GetValue(WeightProperty);
    public static void SetWeight(DependencyObject d, double value) => d.SetValue(WeightProperty, value);

    protected override Size MeasureOverride(Size availableSize)
    {
        double height = 0;
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            height = Math.Max(height, child.DesiredSize.Height);
        }
        double width = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width;
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double total = 0;
        foreach (UIElement child in InternalChildren)
            total += Math.Max(0, GetWeight(child));

        double x = 0;
        foreach (UIElement child in InternalChildren)
        {
            double w = total <= 0 ? 0 : finalSize.Width * Math.Max(0, GetWeight(child)) / total;
            child.Arrange(new Rect(x, 0, w, finalSize.Height));
            x += w;
        }
        return finalSize;
    }
}
