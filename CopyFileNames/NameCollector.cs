using System.Text;

namespace CopyFileNames;

internal sealed class NameCollector
{
    internal const int MaximumDepth = 32;
    internal const int MaximumEntries = 10_000;
    internal const int MaximumCharacters = 1_000_000;
    private const string TruncationMarker = "[Truncated: traversal or output limit reached]";

    private readonly int maxDepth;
    private readonly int maxEntries;
    private readonly int maxCharacters;
    private readonly Func<string, FileAttributes> readAttributes;
    private readonly Func<string, IEnumerable<string>> enumerateEntries;
    private readonly StringBuilder output = new();
    private int visitedEntries;
    private bool stopped;
    private bool outputFull;

    internal int NameCount { get; private set; }
    internal int UnavailableCount { get; private set; }
    internal bool WasTruncated { get; private set; }

    internal NameCollector(
        int maxDepth = MaximumDepth,
        int maxEntries = MaximumEntries,
        int maxCharacters = MaximumCharacters,
        Func<string, FileAttributes>? readAttributes = null,
        Func<string, IEnumerable<string>>? enumerateEntries = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxDepth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEntries);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxCharacters, TruncationMarker.Length + Environment.NewLine.Length);
        this.maxDepth = maxDepth;
        this.maxEntries = maxEntries;
        this.maxCharacters = maxCharacters;
        this.readAttributes = readAttributes ?? File.GetAttributes;
        this.enumerateEntries = enumerateEntries ?? (path => Directory.EnumerateFileSystemEntries(path));
    }

    internal string Collect(IEnumerable<string> paths, bool recursive)
    {
        foreach (string path in paths)
        {
            if (!TryVisit())
                break;

            var entry = ReadEntry(path);
            WriteEntry(entry, "", "", 0, recursive);
            if (stopped)
                break;
        }

        if (stopped)
            output.Append(TruncationMarker).Append(Environment.NewLine);

        return output.ToString().TrimEnd('\r', '\n');
    }

    private bool TryVisit()
    {
        if (visitedEntries >= maxEntries)
        {
            Stop();
            return false;
        }

        visitedEntries++;
        return true;
    }

    private Entry ReadEntry(string path)
    {
        try
        {
            return new Entry(path, readAttributes(path));
        }
        catch (Exception ex) when (IsPathFailure(ex))
        {
            UnavailableCount++;
            return new Entry(path, null);
        }
    }

    private void WriteEntry(Entry entry, string prefix, string connector, int depth, bool recursive)
    {
        if (entry.Attributes is not FileAttributes attributes)
        {
            AppendLine($"{prefix}{connector}[Unavailable item]");
            return;
        }

        bool directory = (attributes & FileAttributes.Directory) != 0;
        bool noFollow = directory && recursive && (attributes & FileAttributes.ReparsePoint) != 0;
        string name = directory ? $"[{DisplayName(entry.Path)}]" : Path.GetFileName(entry.Path);
        if (!AppendLine($"{prefix}{connector}{name}{(noFollow ? " (reparse point, not followed)" : "")}"))
            return;

        NameCount++;
        if (!directory || !recursive || noFollow || stopped)
            return;

        string childPrefix = prefix + (connector.Length == 0 ? "" : connector == "└── " ? "    " : "│   ");
        if (depth >= maxDepth)
        {
            WasTruncated = true;
            AppendLine($"{childPrefix}└── [Truncated: depth limit reached]");
            return;
        }

        WriteChildren(entry.Path, childPrefix, depth);
    }

    private void WriteChildren(string path, string prefix, int depth)
    {
        var entries = new List<Entry>();
        bool enumerationFailed = false;
        try
        {
            // Bound materialization before sorting, including entries whose attributes cannot be read.
            using var enumerator = enumerateEntries(path).GetEnumerator();
            while (!stopped)
            {
                if (visitedEntries >= maxEntries)
                {
                    Stop();
                    break;
                }

                if (!enumerator.MoveNext())
                    break;

                visitedEntries++;
                entries.Add(ReadEntry(enumerator.Current));
            }
        }
        catch (Exception ex) when (IsPathFailure(ex))
        {
            enumerationFailed = true;
            UnavailableCount++;
        }

        entries.Sort((left, right) =>
        {
            int kind = right.IsDirectory.CompareTo(left.IsDirectory);
            return kind != 0 ? kind : StringComparer.CurrentCultureIgnoreCase.Compare(
                Path.GetFileName(left.Path), Path.GetFileName(right.Path));
        });

        // A work limit stops further discovery, but retain the entries already collected.
        for (int i = 0; i < entries.Count; i++)
        {
            if (outputFull)
                break;

            bool last = i == entries.Count - 1 && !enumerationFailed;
            WriteEntry(entries[i], prefix, last ? "└── " : "├── ", depth + 1, true);
        }

        if (enumerationFailed && !outputFull)
            AppendLine($"{prefix}└── [Directory contents unavailable]");
    }

    private bool AppendLine(string line)
    {
        // Reserve space for a single global marker, even when the next name is very long.
        int remaining = maxCharacters - output.Length - TruncationMarker.Length - Environment.NewLine.Length;
        if (line.Length + Environment.NewLine.Length > remaining)
        {
            outputFull = true;
            Stop();
            return false;
        }

        output.Append(line).Append(Environment.NewLine);
        return true;
    }

    private void Stop()
    {
        stopped = true;
        WasTruncated = true;
    }

    private static bool IsPathFailure(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or System.Security.SecurityException
            or ArgumentException or NotSupportedException;

    private static string DisplayName(string path)
    {
        string name = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        return string.IsNullOrEmpty(name) ? path : name;
    }

    private sealed record Entry(string Path, FileAttributes? Attributes)
    {
        internal bool IsDirectory => Attributes.HasValue && (Attributes.Value & FileAttributes.Directory) != 0;
    }
}
