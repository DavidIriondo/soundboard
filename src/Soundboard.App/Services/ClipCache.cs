using System.IO;
using Soundboard.Core;
using Soundboard.Windows;

namespace Soundboard.App.Services;

/// <summary>Remembers the last sounds used so that they play again instantly.</summary>
internal sealed class ClipCache(long maxBytes = 300_000_000)
{
    private sealed record Entry(string Path, DateTime Modified, AudioClip Clip)
    {
        public long Bytes => (long)Clip.Frames * 2 * sizeof(float);
    }

    private readonly Lock _lock = new();
    private readonly LinkedList<Entry> _entries = new();

    /// <summary>Reads the sound or returns the one already in memory. It can be called from any thread.</summary>
    public AudioClip Load(string path)
    {
        var modified = File.GetLastWriteTimeUtc(path);
        lock (_lock)
        {
            var node = Find(path);
            if (node != null)
            {
                _entries.Remove(node);
                if (node.Value.Modified == modified)
                {
                    _entries.AddFirst(node);
                    return node.Value.Clip;
                }
            }
        }

        var clip = SoundFile.Load(path);
        lock (_lock)
        {
            if (Find(path) is { } duplicate) _entries.Remove(duplicate);
            _entries.AddFirst(new Entry(path, modified, clip));
            while (_entries.Count > 1 && _entries.Sum(e => e.Bytes) > maxBytes) _entries.RemoveLast();
        }
        return clip;
    }

    private LinkedListNode<Entry>? Find(string path)
    {
        for (var node = _entries.First; node != null; node = node.Next)
            if (string.Equals(node.Value.Path, path, StringComparison.OrdinalIgnoreCase)) return node;
        return null;
    }
}
