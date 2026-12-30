using System.Windows;
using System.Windows.Controls;

namespace Soundboard.App.Controls;

/// <summary>A numbered step of the guide.</summary>
internal sealed class Step : DockPanel
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(Step),
        new PropertyMetadata("", (d, e) => ((Step)d)._text.Text = (string)e.NewValue));

    private readonly TextBlock _number = new() { Width = 24, LineHeight = 20 };
    private readonly TextBlock _text = new() { TextWrapping = TextWrapping.Wrap, LineHeight = 20 };

    public Step()
    {
        Margin = new Thickness(0, 0, 0, 6);
        Children.Add(_number);
        Children.Add(_text);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public int Number
    {
        set => _number.Text = $"{value}.";
    }
}
