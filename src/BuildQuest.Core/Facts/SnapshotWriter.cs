using System.Text;

namespace BuildQuest.Core.Facts;

/// <summary>
/// 実フォルダから読んだ値を SnapshotData.cs として書き出す (控えの作り直し用)。
/// tests の「--dump-snapshot &lt;パス&gt;」から呼ぶ。
/// </summary>
public static class SnapshotWriter
{
    public static string ToCSharp(ProjectFacts f, DateOnly date)
    {
        var sb = new StringBuilder();
        sb.AppendLine("namespace BuildQuest.Core.Facts;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// 題材フォルダが無い PC 向けの控え。{date:yyyy-MM-dd} に expense-accounting-system から読み取った値。");
        sb.AppendLine("/// 手で直さず、tests の --dump-snapshot で作り直す。");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("internal static class SnapshotData");
        sb.AppendLine("{");
        sb.AppendLine("    public static readonly IReadOnlyList<ProjectInfo> Projects =");
        sb.AppendLine("    [");
        foreach (var p in f.Projects)
        {
            sb.AppendLine($"        new({Q(p.Name)}, {Q(p.Folder)}, {Q(p.OutputType)}, {Q(p.TargetFramework)}, {p.Files}, {p.Lines},");
            sb.AppendLine($"            [{string.Join(", ", p.Packages.Select(Q))}], [{string.Join(", ", p.References.Select(Q))}]),");
        }
        sb.AppendLine("    ];");
        sb.AppendLine();
        sb.AppendLine($"    public const int Tables = {f.Tables};");
        sb.AppendLine($"    public const int Views = {f.Views};");
        sb.AppendLine($"    public const int SqlFiles = {f.SqlFiles};");
        List("Source", f.SampleSource);
        List("Il", f.SampleIl);
        List("Assets", f.AssetsPreview);
        List("Closure", f.PackageClosure);
        List("Output", f.AppOutputFiles);
        sb.AppendLine("}");
        return sb.ToString();

        void List(string name, IReadOnlyList<string> items)
        {
            sb.AppendLine();
            sb.AppendLine($"    public static readonly IReadOnlyList<string> {name} =");
            sb.AppendLine("    [");
            foreach (var s in items) sb.AppendLine($"        {Q(s)},");
            sb.AppendLine("    ];");
        }
    }

    /// <summary>C# の逐語的でない文字列リテラルにする。</summary>
    public static string Q(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (var ch in s)
        {
            sb.Append(ch switch
            {
                '\\' => "\\\\",
                '"' => "\\\"",
                '\t' => "\\t",
                '\r' => "\\r",
                '\n' => "\\n",
                _ => ch.ToString(),
            });
        }
        return sb.Append('"').ToString();
    }
}
