using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace BuildQuest.Core.Facts;

/// <summary>
/// expense-accounting-system のフォルダを読み、ゲーム中で見せる数字 (ファイル数・行数・
/// 参照関係・テーブル数) と、実際のソース・IL を集める。読むだけで書き込みはしない。
/// </summary>
public static partial class ProjectScanner
{
    public const string SolutionFile = "ExpenseAccounting.slnx";

    /// <summary>
    /// 題材フォルダを探す。環境変数 BUILDQUEST_SOURCE → 実行ファイルから上へたどって
    /// 隣にある expense-accounting-system → デスクトップ\Calude の順。
    /// </summary>
    public static string? Locate(string? startDir = null)
    {
        var env = Environment.GetEnvironmentVariable("BUILDQUEST_SOURCE");
        if (IsRoot(env)) return env;

        var dir = new DirectoryInfo(startDir ?? AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "expense-accounting-system");
            if (IsRoot(candidate)) return candidate;
            if (IsRoot(dir.FullName)) return dir.FullName;
            dir = dir.Parent;
        }

        var desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Calude", "expense-accounting-system");
        return IsRoot(desktop) ? desktop : null;
    }

    public static bool IsRoot(string? dir) =>
        !string.IsNullOrWhiteSpace(dir) && File.Exists(Path.Combine(dir, SolutionFile));

    /// <summary>読めなければ控え (<see cref="ProjectFacts.Snapshot"/>) を返す。</summary>
    public static ProjectFacts LoadOrSnapshot(string? root = null)
    {
        root ??= Locate();
        if (root is null) return ProjectFacts.Snapshot;
        try
        {
            return Scan(root);
        }
        catch
        {
            return ProjectFacts.Snapshot;
        }
    }

    public static ProjectFacts Scan(string root)
    {
        var sln = XDocument.Load(Path.Combine(root, SolutionFile));
        var projects = new List<ProjectInfo>();
        foreach (var path in sln.Descendants("Project").Select(e => (string?)e.Attribute("Path")).OfType<string>())
        {
            var csproj = Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(csproj)) projects.Add(ReadProject(csproj, path));
        }

        var dbDir = Path.Combine(root, "db");
        var sqlFiles = Directory.Exists(dbDir) ? Directory.GetFiles(dbDir, "*.sql") : [];
        var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var views = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in sqlFiles)
        {
            var sql = File.ReadAllText(f);
            foreach (Match m in CreateTable().Matches(sql)) tables.Add(m.Groups[1].Value);
            foreach (Match m in CreateView().Matches(sql)) views.Add(m.Groups[1].Value);
        }

        var hasher = Path.Combine(root, "src", "ExpenseAccounting.Core", "Services", "PasswordHasher.cs");
        var source = File.Exists(hasher) ? SampleOf(File.ReadAllLines(hasher)) : SnapshotData.Source;

        var assets = ReadAssets(Path.Combine(root, "src", "ExpenseAccounting.Core", "obj", "project.assets.json"));

        var dll = FindCoreDll(root);
        IReadOnlyList<string>? il = null;
        if (dll is not null)
        {
            try
            {
                il = IlReader.Disassemble(dll, "ExpenseAccounting.Core.Services.PasswordHasher", "Verify");
            }
            catch
            {
                il = null;
            }
        }

        return new ProjectFacts
        {
            SourceRoot = root,
            IsLive = true,
            Projects = projects,
            Tables = tables.Count,
            Views = views.Count,
            SqlFiles = sqlFiles.Length,
            SampleSource = source,
            SampleIl = il is { Count: > 0 } ? il : SnapshotData.Il,
            IlIsLive = il is { Count: > 0 },
            AssetsPreview = assets.Preview,
            PackageClosure = assets.Closure,
            AppOutputFiles = OutputFiles(root),
        };
    }

    public static ProjectInfo ReadProject(string csprojPath, string relPath)
    {
        var doc = XDocument.Load(csprojPath);
        string Prop(string name) => doc.Descendants(name).Select(e => e.Value.Trim()).FirstOrDefault() ?? "";

        var packages = doc.Descendants("PackageReference")
            .Select(e => $"{(string?)e.Attribute("Include")} {(string?)e.Attribute("Version")}".Trim())
            .ToList();
        var refs = doc.Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? "").Replace('\\', '/')))
            .Where(s => s.Length > 0)
            .ToList();

        var dir = Path.GetDirectoryName(csprojPath)!;
        var files = Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories)
            .Where(f => !IsBuildOutput(dir, f))
            .ToList();
        var lines = files.Sum(f => File.ReadLines(f).Count());

        // Sdk.Web は OutputType を書かなくても実行ファイルになる
        var output = Prop("OutputType");
        var sdk = (string?)doc.Root?.Attribute("Sdk") ?? "";
        if (output.Length == 0 && sdk.EndsWith(".Web", StringComparison.OrdinalIgnoreCase)) output = "Exe";
        return new ProjectInfo(
            Path.GetFileNameWithoutExtension(csprojPath),
            relPath.Split('/')[0],
            output.Length == 0 ? "Library" : output,
            Prop("TargetFramework"),
            files.Count,
            lines,
            packages,
            refs);
    }

    private static bool IsBuildOutput(string projectDir, string file)
    {
        var rel = Path.GetRelativePath(projectDir, file).Replace('\\', '/');
        return rel.StartsWith("bin/", StringComparison.OrdinalIgnoreCase)
            || rel.StartsWith("obj/", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>using から Iterations / Create メソッドまで、画面に収まる分を取り出す。</summary>
    public static IReadOnlyList<string> SampleOf(IReadOnlyList<string> all)
    {
        var end = all.ToList().FindIndex(l => l.Contains("return (Derive(password, salt), salt);"));
        var take = end >= 0 ? end + 2 : Math.Min(all.Count, 22);
        return all.Take(take).Select(l => l.TrimEnd()).ToList();
    }

    /// <summary>project.assets.json の先頭と、そろったパッケージ一覧。無ければ控え。</summary>
    public static (IReadOnlyList<string> Preview, IReadOnlyList<string> Closure) ReadAssets(string path)
    {
        if (!File.Exists(path)) return (SnapshotData.Assets, SnapshotData.Closure);

        var text = File.ReadAllText(path);
        var user = Environment.UserName;
        var preview = text.Split('\n')
            .Take(40)
            .Select(l => l.TrimEnd('\r'))
            .Select(l => user.Length > 0 ? l.Replace("\\\\" + user + "\\\\", "\\\\<you>\\\\").Replace("\\" + user + "\\", "\\<you>\\") : l)
            .ToList();

        var closure = new List<string>();
        using var doc = System.Text.Json.JsonDocument.Parse(text);
        if (doc.RootElement.TryGetProperty("libraries", out var libs))
        {
            foreach (var lib in libs.EnumerateObject())
            {
                if (lib.Value.TryGetProperty("type", out var type) && type.GetString() == "package")
                    closure.Add(lib.Name);
            }
        }
        return (preview, closure);
    }

    /// <summary>App の出力フォルダのファイル名 (Debug を優先)。</summary>
    public static IReadOnlyList<string> OutputFiles(string root)
    {
        foreach (var cfg in new[] { "Debug", "Release" })
        {
            var dir = Path.Combine(root, "src", "ExpenseAccounting.App", "bin", cfg, "net10.0-windows");
            if (Directory.Exists(dir))
                return Directory.GetFiles(dir).Select(Path.GetFileName).OfType<string>().Order(StringComparer.OrdinalIgnoreCase).ToList();
        }
        return SnapshotData.Output;
    }

    private static string? FindCoreDll(string root)
    {
        var bin = Path.Combine(root, "src", "ExpenseAccounting.Core", "bin");
        if (!Directory.Exists(bin)) return null;
        return Directory.EnumerateFiles(bin, "ExpenseAccounting.Core.dll", SearchOption.AllDirectories)
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Select(f => f.FullName)
            .FirstOrDefault();
    }

    [GeneratedRegex(@"^\s*CREATE\s+TABLE\s+(?:dbo\.)?\[?(\w+)\]?", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex CreateTable();

    [GeneratedRegex(@"^\s*CREATE\s+(?:OR\s+ALTER\s+)?VIEW\s+(?:dbo\.)?\[?(\w+)\]?", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex CreateView();
}
