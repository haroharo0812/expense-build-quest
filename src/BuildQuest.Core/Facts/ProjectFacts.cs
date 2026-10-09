namespace BuildQuest.Core.Facts;

/// <summary>ソリューションを構成する 1 プロジェクト。</summary>
public sealed record ProjectInfo(
    string Name,
    string Folder,
    string OutputType,
    string TargetFramework,
    int Files,
    int Lines,
    IReadOnlyList<string> Packages,
    IReadOnlyList<string> References)
{
    /// <summary>"ExpenseAccounting.Core" → "Core"。</summary>
    public string ShortName => Name.Contains('.') ? Name[(Name.IndexOf('.') + 1)..] : Name;

    public bool IsTest => Folder.StartsWith("tests", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// 解説の題材にする「ワークフロー型基幹システム」の実データ。
/// 実フォルダを読めたときは <see cref="ProjectScanner"/> が作り、読めないときは
/// <see cref="Snapshot"/> (2026-10-09 時点で読み取った値) を使う。
/// </summary>
public sealed class ProjectFacts
{
    public required string SourceRoot { get; init; }

    /// <summary>実フォルダから読み取ったか (false なら同梱の控え)。</summary>
    public required bool IsLive { get; init; }

    public required IReadOnlyList<ProjectInfo> Projects { get; init; }

    /// <summary>db\*.sql の CREATE TABLE 数 / CREATE VIEW 数。</summary>
    public required int Tables { get; init; }
    public required int Views { get; init; }
    public required int SqlFiles { get; init; }

    /// <summary>画面で「書いている途中」を見せるソース (PasswordHasher.cs の先頭部分)。</summary>
    public required IReadOnlyList<string> SampleSource { get; init; }

    /// <summary>PasswordHasher.Verify の IL (ビルド済み DLL から逆アセンブル)。</summary>
    public required IReadOnlyList<string> SampleIl { get; init; }

    /// <summary>IL を実 DLL から読んだか。</summary>
    public required bool IlIsLive { get; init; }

    /// <summary>Core の obj\project.assets.json の先頭 (利用者名は伏せる)。</summary>
    public required IReadOnlyList<string> AssetsPreview { get; init; }

    /// <summary>restore で実際にそろった NuGet パッケージ (直接 + 芋づる式)。"名前/版"。</summary>
    public required IReadOnlyList<string> PackageClosure { get; init; }

    /// <summary>App の bin\Debug\net10.0-windows に並ぶファイル名。</summary>
    public required IReadOnlyList<string> AppOutputFiles { get; init; }

    /// <summary>直接指定したパッケージ (Core の PackageReference)。</summary>
    public IReadOnlyList<string> DirectPackages =>
        Projects.SelectMany(p => p.Packages).Distinct().ToList();

    public ProjectInfo? Find(string shortName) =>
        Projects.FirstOrDefault(p => p.ShortName.Equals(shortName, StringComparison.OrdinalIgnoreCase));

    public int TotalFiles => Projects.Sum(p => p.Files);
    public int TotalLines => Projects.Sum(p => p.Lines);

    /// <summary>ビルド順 (参照される側が先)。循環があれば残りを名前順で後ろに付ける。</summary>
    public IReadOnlyList<ProjectInfo> BuildOrder()
    {
        var done = new List<ProjectInfo>();
        var rest = Projects.OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
        while (rest.Count > 0)
        {
            var next = rest.FirstOrDefault(p => p.References.All(r => done.Any(d => d.Name == r) || rest.All(x => x.Name != r)));
            if (next is null)
            {
                done.AddRange(rest);
                break;
            }
            done.Add(next);
            rest.Remove(next);
        }
        return done;
    }

    /// <summary>台詞の {key} を置き換える値。</summary>
    public IReadOnlyDictionary<string, string> Placeholders()
    {
        var d = new Dictionary<string, string>
        {
            ["projects"] = Projects.Count.ToString(),
            ["files"] = TotalFiles.ToString("N0"),
            ["lines"] = TotalLines.ToString("N0"),
            ["tables"] = Tables.ToString(),
            ["views"] = Views.ToString(),
            ["sqlfiles"] = SqlFiles.ToString(),
            ["source"] = IsLive ? "実フォルダ" : "同梱の控え",
            ["il"] = IlIsLive ? "ビルド済み DLL から直接読んだ本物" : "控えに取っておいた本物",
            ["packages"] = string.Join(" / ", DirectPackages.Take(3)),
            ["direct"] = DirectPackages.Count.ToString(),
            ["closure"] = PackageClosure.Count.ToString(),
            ["outfiles"] = AppOutputFiles.Count.ToString(),
            ["outdlls"] = AppOutputFiles.Count(f => f.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).ToString(),
        };
        foreach (var p in Projects)
        {
            var k = p.ShortName.ToLowerInvariant();
            d[k + ".files"] = p.Files.ToString("N0");
            d[k + ".lines"] = p.Lines.ToString("N0");
        }
        return d;
    }

    /// <summary>{key} を置き換える。extra は実行時に測った値 (PBKDF2 の所要時間など)。</summary>
    public string Fill(string text, IReadOnlyDictionary<string, string>? extra = null)
    {
        if (!text.Contains('{')) return text;
        foreach (var (k, v) in Placeholders())
            text = text.Replace("{" + k + "}", v);
        if (extra is not null)
            foreach (var (k, v) in extra)
                text = text.Replace("{" + k + "}", v);
        return text;
    }

    /// <summary>実フォルダが無い PC 向けの控え。2026-10-09 に expense-accounting-system から読み取った値。</summary>
    public static ProjectFacts Snapshot { get; } = new()
    {
        SourceRoot = @"Desktop\Calude\expense-accounting-system",
        IsLive = false,
        Projects = SnapshotData.Projects,
        Tables = SnapshotData.Tables,
        Views = SnapshotData.Views,
        SqlFiles = SnapshotData.SqlFiles,
        SampleSource = SnapshotData.Source,
        SampleIl = SnapshotData.Il,
        IlIsLive = false,
        AssetsPreview = SnapshotData.Assets,
        PackageClosure = SnapshotData.Closure,
        AppOutputFiles = SnapshotData.Output,
    };
}
