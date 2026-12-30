namespace Soundboard.Windows;

public enum SoundFileError { NotFound, UnsupportedFormat, Unreadable, Empty, TooLong }

/// <summary>A sound file cannot be used. Whoever shows the error picks the text and the language.</summary>
public sealed class SoundFileException(SoundFileError error, string path, Exception? inner = null)
    : Exception($"{error}: {path}", inner)
{
    public SoundFileError Error { get; } = error;
}
