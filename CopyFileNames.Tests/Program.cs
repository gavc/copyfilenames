using CopyFileNames;

var cases = new (string Name, Action Run)[]
{
    ("Directory-first tree and single attribute reads", Tree),
    ("Selected and child reparse directories are not followed", ReparsePoints),
    ("Nonrecursive names and whitespace are preserved", Nonrecursive),
    ("Depth limit preserves subsequent roots", Depth),
    ("Discovery work is bounded before sorting", Work),
    ("Character limit includes the truncation marker", Characters),
    ("Unavailable roots do not suppress readable roots", UnavailableRoots),
    ("Attribute failure does not suppress siblings", UnavailableEntry),
    ("Enumeration failure retains entries and subsequent roots", EnumerationFailure),
    ("Real filesystem traversal", RealFiles)
};

int failures = 0;
foreach (var test in cases)
{
    try
    {
        test.Run();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {test.Name}: {ex}");
    }
}
return failures == 0 ? 0 : 1;

static void Tree()
{
    var fs = new Files();
    fs.Directory("root", "root\\z.txt", "root\\A");
    fs.Directory("root\\A", "root\\A\\child.txt");
    fs.File("root\\z.txt");
    fs.File("root\\A\\child.txt");
    var collector = fs.Collector();
    Equal(Lines("[root]", "├── [A]", "│   └── child.txt", "└── z.txt"), collector.Collect(["root"], true));
    Equal(4, collector.NameCount);
    Check(fs.Reads.Values.All(count => count == 1), "Entries must be classified only once.");
    Check(!collector.WasTruncated && collector.UnavailableCount == 0, "Complete tree reported partial.");
}

static void ReparsePoints()
{
    var fs = new Files();
    fs.Attributes["link"] = FileAttributes.Directory | FileAttributes.ReparsePoint;
    var root = fs.Collector();
    Equal("[link] (reparse point, not followed)", root.Collect(["link"], true));
    Equal(0, fs.Listings);
    fs.Directory("root", "link");
    var child = fs.Collector();
    Equal(Lines("[root]", "└── [link] (reparse point, not followed)"), child.Collect(["root"], true));
    Equal(1, fs.Listings);
    Equal(2, child.NameCount);
}

static void Nonrecursive()
{
    var fs = new Files();
    fs.Directory("folder with spaces", "unread child");
    fs.File("file with spaces.txt");
    var collector = fs.Collector();
    Equal(Lines("[folder with spaces]", "file with spaces.txt"),
        collector.Collect(["folder with spaces", "file with spaces.txt"], false));
    Equal(0, fs.Listings);
}

static void Depth()
{
    var fs = new Files();
    fs.Directory("root", "root\\child");
    fs.Directory("root\\child", "must not enumerate");
    fs.File("later.txt");
    var collector = fs.Collector(maxDepth: 1);
    string text = collector.Collect(["root", "later.txt"], true);
    Equal(Lines("[root]", "└── [child]", "    └── [Truncated: depth limit reached]", "later.txt"), text);
    Equal(1, fs.Listings);
    Check(collector.WasTruncated, "Missing depth warning.");
}

static void Work()
{
    int yielded = 0;
    IEnumerable<string> ManyEntries(string path)
    {
        while (true)
        {
            yielded++;
            yield return "child";
        }
    }
    var collector = new NameCollector(maxEntries: 4,
        readAttributes: path => FileAttributes.Directory, enumerateEntries: ManyEntries);
    string text = collector.Collect(["root", "must not visit"], true);
    Equal(3, yielded);
    Equal(4, collector.NameCount);
    Check(collector.WasTruncated && text.Contains("[Truncated:"), "Missing work warning.");
}

static void Characters()
{
    var fs = new Files();
    fs.File("short.txt");
    fs.File(new string('x', 100));
    var collector = fs.Collector(maxCharacters: 80);
    string text = collector.Collect(["short.txt", new string('x', 100), "must not visit"], false);
    Check(text.Length <= 80, "Output exceeds character budget.");
    Check(text.StartsWith("short.txt") && text.Contains("[Truncated:"), "Prior output or marker missing.");
    Equal(1, collector.NameCount);
    Check(collector.WasTruncated, "Missing output warning.");
}

static void UnavailableRoots()
{
    var fs = new Files();
    fs.File("later.txt");
    fs.Failures["denied"] = new UnauthorizedAccessException("secret path");
    fs.Failures["invalid"] = new ArgumentException("secret path");
    var collector = fs.Collector();
    Equal(Lines("[Unavailable item]", "[Unavailable item]", "[Unavailable item]", "later.txt"),
        collector.Collect(["missing", "denied", "invalid", "later.txt"], false));
    Equal(3, collector.UnavailableCount);
    Equal(1, collector.NameCount);
}

static void UnavailableEntry()
{
    var fs = new Files();
    fs.Directory("root", "root\\broken", "root\\readable.txt");
    fs.File("root\\readable.txt");
    fs.Failures["root\\broken"] = new IOException("secret path");
    var collector = fs.Collector();
    string text = collector.Collect(["root"], true);
    Check(text.Contains("[Unavailable item]") && text.Contains("readable.txt"), "Sibling lost.");
    Check(!text.Contains("secret path"), "Exception details leaked.");
    Equal(1, collector.UnavailableCount);
    Equal(2, collector.NameCount);
}

static void EnumerationFailure()
{
    IEnumerable<string> Partial(string path)
    {
        yield return "first.txt";
        throw new IOException("secret path");
    }
    var collector = new NameCollector(
        readAttributes: path => path == "root" ? FileAttributes.Directory : FileAttributes.Normal,
        enumerateEntries: Partial);
    Equal(Lines("[root]", "├── first.txt", "└── [Directory contents unavailable]", "later.txt"),
        collector.Collect(["root", "later.txt"], true));
    Equal(1, collector.UnavailableCount);
    Equal(3, collector.NameCount);
}

static void RealFiles()
{
    string root = Path.Combine(Path.GetTempPath(), $"CopyFileNames-tests-{Guid.NewGuid():N}");
    Directory.CreateDirectory(root);
    try
    {
        Directory.CreateDirectory(Path.Combine(root, "sub folder"));
        File.WriteAllText(Path.Combine(root, "a file.txt"), "");
        var collector = new NameCollector();
        string text = collector.Collect([root], true);
        Check(text.Contains("├── [sub folder]") && text.Contains("└── a file.txt"), "Real tree incorrect.");
        Equal(3, collector.NameCount);
        Check(!collector.WasTruncated && collector.UnavailableCount == 0, "Real tree reported partial.");
    }
    finally
    {
        Directory.Delete(root, true);
    }
}

static string Lines(params string[] lines) => string.Join(Environment.NewLine, lines);

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static void Equal<T>(T expected, T actual) where T : notnull =>
    Check(EqualityComparer<T>.Default.Equals(expected, actual), $"Expected '{expected}', got '{actual}'.");

sealed class Files
{
    internal readonly Dictionary<string, FileAttributes> Attributes = new();
    internal readonly Dictionary<string, string[]> Children = new();
    internal readonly Dictionary<string, Exception> Failures = new();
    internal readonly Dictionary<string, int> Reads = new();
    internal int Listings;

    internal void Directory(string path, params string[] children)
    {
        Attributes[path] = FileAttributes.Directory;
        Children[path] = children;
    }

    internal void File(string path) => Attributes[path] = FileAttributes.Normal;

    internal NameCollector Collector(int maxDepth = NameCollector.MaximumDepth, int maxCharacters = NameCollector.MaximumCharacters) =>
        new(maxDepth: maxDepth, maxCharacters: maxCharacters, readAttributes: Read, enumerateEntries: Enumerate);

    private FileAttributes Read(string path)
    {
        Reads[path] = Reads.GetValueOrDefault(path) + 1;
        if (Failures.TryGetValue(path, out var failure))
            throw failure;
        return Attributes.TryGetValue(path, out var value) ? value : throw new FileNotFoundException("secret path");
    }

    private IEnumerable<string> Enumerate(string path)
    {
        Listings++;
        return Children[path];
    }
}
