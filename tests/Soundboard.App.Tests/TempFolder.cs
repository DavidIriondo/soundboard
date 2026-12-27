using System.IO;
using Soundboard.Core;

namespace Soundboard.App.Tests;

public abstract class TempFolder : IDisposable
{
    protected string Folder { get; } = Directory.CreateTempSubdirectory("soundboard-").FullName;

    public virtual void Dispose()
    {
        Directory.Delete(Folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    protected string At(params string[] parts) => Path.Combine([Folder, .. parts]);

    protected static AudioClip Silence(double seconds = 1)
    {
        var data = new float[(int)(seconds * 8000)];
        return new AudioClip("silencio", 8000, data, data);
    }
}
