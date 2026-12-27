using System.IO;
using Microsoft.VisualBasic.FileIO;
using Soundboard.Core;
using Soundboard.Windows;

namespace Soundboard.App.Services;

internal enum NameProblem { None, Empty, InvalidCharacters, Reserved, Taken }

/// <summary>La carpeta de sonidos del usuario. Nunca sobrescribe un archivo.</summary>
internal sealed class SoundLibrary(string folder)
{
    private static readonly HashSet<string> ReservedNames = new(
        ["CON", "PRN", "AUX", "NUL", .. Enumerable.Range(1, 9).SelectMany(n => new[] { $"COM{n}", $"LPT{n}" })],
        StringComparer.OrdinalIgnoreCase);

    public string Folder { get; } = Path.GetFullPath(folder);

    public bool Exists => Directory.Exists(Folder);

    public IReadOnlyList<string> List() => Exists
        ? Directory.EnumerateFiles(Folder).Where(SoundFile.IsSupported).ToList()
        : [];

    /// <summary>Copia un sonido a la biblioteca y devuelve la ruta de la copia.</summary>
    /// <remarks>Un archivo que ya está en la biblioteca se devuelve tal cual.</remarks>
    /// <exception cref="SoundFileException">El archivo no se puede leer o es demasiado largo.</exception>
    public string Import(string source)
    {
        source = Path.GetFullPath(source);
        if (string.Equals(Path.GetDirectoryName(source), Path.TrimEndingDirectorySeparator(Folder), StringComparison.OrdinalIgnoreCase))
            return source;
        if (SoundFile.ReadDuration(source) > SoundFile.MaxDuration + TimeSpan.FromSeconds(1))
            throw new SoundFileException(SoundFileError.TooLong, source);

        string target = Path.Combine(Folder, FreeName(Path.GetFileNameWithoutExtension(source)) + Path.GetExtension(source));
        // Se copia con otro nombre para que la lista no muestre un archivo a medias.
        string temporary = target + ".tmp";
        try
        {
            File.Copy(source, temporary, overwrite: true);
            File.SetAttributes(temporary, FileAttributes.Normal);
            File.Move(temporary, target, overwrite: false);
        }
        finally
        {
            File.Delete(temporary);
        }
        return target;
    }

    /// <summary>Guarda un recorte como WAV y devuelve su ruta. El nombre debe haber pasado <see cref="Check"/>.</summary>
    public string SaveClip(AudioClip clip, string name)
    {
        string path = Path.Combine(Folder, name.Trim() + ".wav");
        SoundFile.SaveWav(clip, path);
        return path;
    }

    public NameProblem Check(string name)
    {
        name = name.Trim();
        if (name.Length == 0) return NameProblem.Empty;
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.EndsWith('.')) return NameProblem.InvalidCharacters;
        if (ReservedNames.Contains(name.Split('.')[0].TrimEnd())) return NameProblem.Reserved;
        return Names().Contains(name) ? NameProblem.Taken : NameProblem.None;
    }

    /// <summary>El propio nombre o, si está ocupado, «nombre (2)», «nombre (3)»...</summary>
    public string FreeName(string name)
    {
        var taken = Names();
        string result = name;
        for (int i = 2; taken.Contains(result); i++) result = $"{name} ({i})";
        return result;
    }

    /// <summary>
    /// Las unidades de red y las extraíbles no tienen Papelera: ahí eliminar es definitivo
    /// y hay que decirlo antes.
    /// </summary>
    public bool HasRecycleBin
    {
        get
        {
            try
            {
                return Path.GetPathRoot(Folder) is { Length: > 0 } root && !root.StartsWith(@"\\")
                    && new DriveInfo(root).DriveType == DriveType.Fixed;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }

    /// <summary>Envía el archivo a la Papelera de reciclaje, si la unidad tiene.</summary>
    public void Delete(string path)
    {
        if (!File.Exists(path)) return;
        FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs,
            HasRecycleBin ? RecycleOption.SendToRecycleBin : RecycleOption.DeletePermanently, UICancelOption.ThrowException);
    }

    private HashSet<string> Names() =>
        List().Select(p => Path.GetFileNameWithoutExtension(p)).ToHashSet(StringComparer.OrdinalIgnoreCase);
}
