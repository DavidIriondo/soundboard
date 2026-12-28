using System.Windows;
using System.Windows.Controls;

namespace Soundboard.App.Controls;

/// <summary>Cuadrícula de casillas iguales con tantas columnas como quepan.</summary>
internal sealed class TilePanel : Panel
{
    public double MinTileWidth { get; set; } = 180;
    public double TileHeight { get; set; } = 88;
    public double Gap { get; set; } = 8;

    protected override Size MeasureOverride(Size available)
    {
        double width = double.IsInfinity(available.Width) ? MinTileWidth : available.Width;
        var (columns, tile) = Layout(width);
        foreach (UIElement child in InternalChildren) child.Measure(new Size(tile, TileHeight));
        int rows = (InternalChildren.Count + columns - 1) / columns;
        return new Size(width, Math.Max(0, rows * (TileHeight + Gap) - Gap));
    }

    protected override Size ArrangeOverride(Size final)
    {
        var (columns, tile) = Layout(final.Width);
        for (int i = 0; i < InternalChildren.Count; i++)
            InternalChildren[i].Arrange(new Rect(i % columns * (tile + Gap), i / columns * (TileHeight + Gap), tile, TileHeight));
        return final;
    }

    private (int Columns, double Width) Layout(double width)
    {
        int columns = Math.Max(1, (int)((width + Gap) / (MinTileWidth + Gap)));
        return (columns, Math.Max(0, (width - (columns - 1) * Gap) / columns));
    }
}
