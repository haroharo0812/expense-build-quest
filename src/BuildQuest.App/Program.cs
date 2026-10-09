using BuildQuest.App.Engine;
using BuildQuest.Core.Facts;
using BuildQuest.Core.Game;

namespace BuildQuest.App;

internal static class Program
{
    /// <summary>
    /// 起動。引数:
    ///   --shots &lt;フォルダ&gt;   全画面を PNG に書き出して終了 (窓は開かない)
    ///   --source &lt;フォルダ&gt;  題材 (expense-accounting-system) の場所を指定
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        var source = Arg(args, "--source");
        var facts = ProjectScanner.LoadOrSnapshot(source);

        var shots = Arg(args, "--shots");
        if (shots is not null)
        {
            var count = Shots.Run(Path.GetFullPath(shots), facts);
            Console.WriteLine($"{count} 枚を保存しました: {shots}");
            return 0;
        }

        var path = GameProgress.DefaultPath;
        using var game = new Game(facts, GameProgress.Load(path), path);
        Application.Run(new GameForm(game));
        return 0;
    }

    private static string? Arg(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}
