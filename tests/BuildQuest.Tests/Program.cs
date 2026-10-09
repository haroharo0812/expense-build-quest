using BuildQuest.Core.Facts;

namespace BuildQuest.Tests;

internal static class Program
{
    /// <summary>
    /// dotnet run                     … 全テストを実行
    /// dotnet run -- --filter Quiz    … 名前に Quiz を含むものだけ
    /// dotnet run -- --dump-snapshot &lt;SnapshotData.cs のパス&gt;
    ///                                … 題材フォルダを読み直して控えを作り直す
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        var dump = Array.IndexOf(args, "--dump-snapshot");
        if (dump >= 0 && dump + 1 < args.Length)
        {
            var root = ProjectScanner.Locate() ?? throw new InvalidOperationException("expense-accounting-system が見つかりません。");
            var facts = ProjectScanner.Scan(root);
            File.WriteAllText(args[dump + 1], SnapshotWriter.ToCSharp(facts, DateOnly.FromDateTime(DateTime.Today)), new System.Text.UTF8Encoding(true));
            Console.WriteLine($"控えを書き出しました: {args[dump + 1]}");
            return 0;
        }

        var icon = Array.IndexOf(args, "--make-icon");
        if (icon >= 0 && icon + 1 < args.Length)
        {
            IconMaker.Write(args[icon + 1]);
            Console.WriteLine($"アイコンを書き出しました: {args[icon + 1]}");
            return 0;
        }

        var fi = Array.IndexOf(args, "--filter");
        return TestRunner.Run(fi >= 0 && fi + 1 < args.Length ? args[fi + 1] : null);
    }
}
