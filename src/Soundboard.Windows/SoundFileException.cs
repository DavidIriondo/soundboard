namespace Soundboard.Windows;

public enum SoundFileError { NotFound, UnsupportedFormat, Unreadable, Empty, TooLong }

/// <summary>No se puede usar un archivo de sonido. Quien muestra el error decide el texto y el idioma.</summary>
public sealed class SoundFileException(SoundFileError error, string path, Exception? inner = null)
    : Exception($"{error}: {path}", inner)
{
    public SoundFileError Error { get; } = error;
}
