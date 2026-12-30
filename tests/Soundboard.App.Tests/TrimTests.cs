using System.Windows.Controls.Primitives;
using Soundboard.App.Controls;
using Soundboard.App.Services;
using Soundboard.App.ViewModels;
using Soundboard.Core;
using Soundboard.Windows;

namespace Soundboard.App.Tests;

public sealed class TrimTests : TempFolder
{
    private readonly SoundboardEngine _engine = new(TimeSpan.FromMilliseconds(40));

    public override void Dispose()
    {
        _engine.Dispose();
        base.Dispose();
    }

    [Fact]
    public void The_start_and_end_never_cross_or_go_out_of_range()
    {
        using var trim = Create(10.04);
        Assert.Equal(10, trim.End);
        trim.End = 4;
        trim.Start = 9;
        Assert.Equal(3.9, trim.Start);
        trim.EndText = "0:01";
        Assert.Equal(4, trim.End);
        trim.EndText = "99";
        Assert.Equal(10, trim.End);
        trim.Start = -5;
        Assert.Equal(0, trim.Start);
    }

    [Fact]
    public void A_time_that_cannot_be_understood_keeps_the_previous_one()
    {
        using var trim = Create(10);
        trim.StartText = "2.5";
        trim.StartText = "hello";
        Assert.Equal(2.5, trim.Start);
    }

    [Fact]
    public async Task Saves_the_range_and_does_not_overwrite()
    {
        using var trim = Create(10);
        trim.Start = 2.5;
        trim.End = 8;
        trim.Name = "My clip";
        string? path = await trim.SaveAsync();
        Assert.Equal(5.5, SoundFile.ReadDuration(path!).TotalSeconds, 2);

        Assert.Null(await trim.SaveAsync());
        Assert.NotNull(trim.Error);
        trim.Name = "Other";
        Assert.Null(trim.Error);
    }

    [Fact]
    public void The_handles_move_the_start_and_end()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var slider = new RangeSlider { Maximum = 100, Start = 0, End = 100 };
                slider.Measure(new(1020, 32));
                slider.Arrange(new(0, 0, 1020, 32));
                slider.UpdateLayout();
                var start = (Thumb)slider.FindName("StartThumb");
                var end = (Thumb)slider.FindName("EndThumb");
                start.RaiseEvent(new DragDeltaEventArgs(250, 0));
                end.RaiseEvent(new DragDeltaEventArgs(-100, 0));
                Assert.Equal(25, slider.Start, 3);
                Assert.Equal(90, slider.End, 3);
            }
            catch (Exception e)
            {
                error = e;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(error);
    }

    private TrimViewModel Create(double seconds)
    {
        var samples = new float[(int)(seconds * 8000)];
        return new TrimViewModel(_engine, new SoundLibrary(Folder), new AudioClip("Test", 8000, samples, samples), "Test", canListen: true);
    }
}
