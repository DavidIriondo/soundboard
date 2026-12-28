using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Soundboard.App.Controls;

/// <summary>Deslizador con dos tiradores para marcar un tramo, en segundos.</summary>
internal partial class RangeSlider : UserControl
{
    public static readonly DependencyProperty MaximumProperty = Register(nameof(Maximum), 1);
    public static readonly DependencyProperty StartProperty = Register(nameof(Start), 0, twoWay: true);
    public static readonly DependencyProperty EndProperty = Register(nameof(End), 1, twoWay: true);

    /// <summary>Por dónde va la escucha, o un valor negativo si no se está escuchando.</summary>
    public static readonly DependencyProperty PositionProperty = Register(nameof(Position), -1);

    private const double ThumbWidth = 20, SmallStep = 0.1, LargeStep = 1;

    public RangeSlider() => InitializeComponent();

    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double Start { get => (double)GetValue(StartProperty); set => SetValue(StartProperty, value); }
    public double End { get => (double)GetValue(EndProperty); set => SetValue(EndProperty, value); }
    public double Position { get => (double)GetValue(PositionProperty); set => SetValue(PositionProperty, value); }

    private double Travel => Math.Max(1, Area.ActualWidth - ThumbWidth);

    private static DependencyProperty Register(string name, double initial, bool twoWay = false) =>
        DependencyProperty.Register(name, typeof(double), typeof(RangeSlider), new FrameworkPropertyMetadata(initial,
            twoWay ? FrameworkPropertyMetadataOptions.BindsTwoWayByDefault : FrameworkPropertyMetadataOptions.None,
            (d, _) => ((RangeSlider)d).Place()));

    private void OnResized(object sender, SizeChangedEventArgs e) => Place();

    private void Place()
    {
        double start = X(Start), end = X(End);
        Track.Width = Travel;
        Canvas.SetLeft(StartThumb, start);
        Canvas.SetLeft(EndThumb, end);
        Canvas.SetLeft(Selection, start + ThumbWidth / 2);
        Selection.Width = Math.Max(0, end - start);
        Playhead.Visibility = Position >= 0 ? Visibility.Visible : Visibility.Collapsed;
        Canvas.SetLeft(Playhead, X(Position) + ThumbWidth / 2 - 1);
    }

    private double X(double seconds) => Maximum > 0 ? Math.Clamp(seconds / Maximum, 0, 1) * Travel : 0;

    private void OnDragStarted(object sender, DragStartedEventArgs e) => ((Thumb)sender).Focus();

    private void OnDrag(object sender, DragDeltaEventArgs e)
    {
        Move(sender, (sender == StartThumb ? Start : End) + e.HorizontalChange / Travel * Maximum);
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        double value = sender == StartThumb ? Start : End;
        double step = Keyboard.Modifiers == ModifierKeys.Control ? LargeStep : SmallStep;
        double? target = e.Key switch
        {
            Key.Left or Key.Down => value - step,
            Key.Right or Key.Up => value + step,
            Key.PageDown => value - LargeStep,
            Key.PageUp => value + LargeStep,
            Key.Home => 0,
            Key.End => Maximum,
            _ => null
        };
        if (target is not { } t) return;
        Move(sender, t);
        e.Handled = true;
    }

    private void Move(object thumb, double seconds)
    {
        if (thumb == StartThumb) SetCurrentValue(StartProperty, seconds);
        else SetCurrentValue(EndProperty, seconds);
    }
}
