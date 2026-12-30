using System.IO;
using Microsoft.VisualBasic.FileIO;
using Soundboard.Core;
using Soundboard.Windows;

namespace Soundboard.App.Services;

internal enum NameProblem { None, Empty, InvalidCharacters, Reserved, Taken }

/// <summary>The user's sound folder. It never overwrites a file.</summary>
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

    /// <summary>Copies a sound into the library and returns the path of the copy.</summary>
    /// <remarks>A file that is already in the library is returned as is.</remarks>
    /// <exception cref="SoundFileException">The file cannot be read or is too long.</exception>
    public string Import(string source)
    {
        source = Path.GetFullPath(source);
        if (string.Equals(Path.GetDirectoryName(source), Path.TrimEndingDirectorySeparator(Folder), StringComparison.OrdinalIgnoreCase))
            return source;
        if (SoundFile.ReadDuration(source) > SoundFile.MaxDuration + TimeSpan.FromSeconds(1))
            throw new SoundFileException(SoundFileError.TooLong, source);

        string target = Path.Combine(Folder, FreeName(Path.GetFileNameWithoutExtension(source)) + Path.GetExtension(source));
        // Copied under another name so that the list never shows a half-copied file.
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

    /// <summary>Saves a trimmed clip as WAV and returns its path. The name must have passed <see cref="Check"/>.</summary>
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

    /// <summary>The name itself or, if taken, "name (2)", "name (3)"...</summary>
    public string FreeName(string name)
    {
        var taken = Names();
        string result = name;
        for (int i = 2; taken.Contains(result); i++) result = $"{name} ({i})";
        return result;
    }

    /// <summary>
    /// Network and removable drives have no Recycle Bin: deleting there is permanent
    /// and the user must be told first.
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

    /// <summary>Sends the file to the Recycle Bin, if the drive has one.</summary>
    public void Delete(string path)
    {
        if (!File.Exists(path)) return;
        FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs,
            HasRecycleBin ? RecycleOption.SendToRecycleBin : RecycleOption.DeletePermanently, UICancelOption.ThrowException);
    }

    private HashSet<string> Names() =>
        List().Select(p => Path.GetFileNameWithoutExtension(p)).ToHashSet(StringComparer.OrdinalIgnoreCase);
}
