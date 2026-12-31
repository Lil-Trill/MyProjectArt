using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WorldForge.Controls;

public static class Motion
{
    public static bool Enabled => Application.Current?.TryFindResource("Animate") is true
        && SystemParameters.ClientAreaAnimation;

    public static readonly DependencyProperty HoverProperty = DependencyProperty.RegisterAttached(
        "Hover", typeof(bool), typeof(Motion), new PropertyMetadata(false, OnHoverChanged));

    public static bool GetHover(DependencyObject target) => (bool)target.GetValue(HoverProperty);
    public static void SetHover(DependencyObject target, bool value) => target.SetValue(HoverProperty, value);

    private static void OnHoverChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not FrameworkElement element) return;
        if ((bool)args.NewValue)
        {
            element.RenderTransformOrigin = new Point(.5, .5);
            element.RenderTransform = new ScaleTransform();
            element.MouseEnter += OnMouseEnter;
            element.MouseLeave += OnMouseLeave;
        }
        else
        {
            element.MouseEnter -= OnMouseEnter;
            element.MouseLeave -= OnMouseLeave;
            element.RenderTransform = Transform.Identity;
        }
    }

    private static void OnMouseEnter(object sender, System.Windows.Input.MouseEventArgs e) =>
        Scale((FrameworkElement)sender, 1.015);

    private static void OnMouseLeave(object sender, System.Windows.Input.MouseEventArgs e) =>
        Scale((FrameworkElement)sender, 1);

    private static void Scale(FrameworkElement element, double target)
    {
        if (element.RenderTransform is not ScaleTransform scale) return;
        if (!Enabled || !element.IsEnabled)
        {
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            return;
        }
        var animation = new DoubleAnimation(target, TimeSpan.FromMilliseconds(140))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    public static void Reveal(FrameworkElement element)
    {
        if (!Enabled) return;
        var duration = TimeSpan.FromMilliseconds(230);
        var translation = element.RenderTransform as TranslateTransform ?? new TranslateTransform();
        element.RenderTransform = translation;
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        translation.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(7, 0, duration) { EasingFunction = easing, FillBehavior = FillBehavior.Stop });
        element.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(.7, 1, duration) { EasingFunction = easing, FillBehavior = FillBehavior.Stop });
    }
}
