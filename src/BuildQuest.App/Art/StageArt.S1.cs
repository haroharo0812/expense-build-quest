using BuildQuest.App.Engine;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Art;

/// <summary>ステージ 1: ソースコードの誕生。</summary>
public static partial class StageArt
{
    private const string AiRemap = "6d52cb";

    private static void Town(PixelCanvas c, double t)
    {
        c.Fill(0, Top, PixelCanvas.W, 70, Sky);
        c.Dither(0, Top + 56, PixelCanvas.W, 14, White, 1);
        for (var i = 0; i < 3; i++)
        {
            var cx = (int)((t * 6 + i * 150) % 440) - 40;
            c.Sprite("cloud", cx, Top + 6 + i * 9, 2);
        }
        c.Fill(0, Top + 70, PixelCanvas.W, AreaH - 70, Forest);
        c.Dither(0, Top + 70, PixelCanvas.W, 6, Green, 2);
        c.Fill(0, 124, PixelCanvas.W, 6, Peach);
        c.Dither(0, 124, PixelCanvas.W, 6, Orange, 1);
        foreach (var x in new[] { 8, 40, 330, 356 }) c.Sprite("tree", x, 74, 2);
        c.Sprite("house", 76, 76, 2);
        c.Sprite("house", 280, 76, 2, true);
    }

    private static void S1Town(PixelCanvas c, double t, ArtContext x)
    {
        Town(c, t);
        // 町の真ん中に「基幹システム」の建物 (大きな PC)
        c.Sprite("pc", 168, 60, 3);
        c.LabelCenter("ワークフロー型基幹システム", 192, 46, Yellow, Black);
        var blink = (int)(t * 2) % 3;
        c.Fill(174 + blink * 12, 69, 6, 3, Green);

        var hx = L(-24, 130, Ease(P(t, 0, 2.5)));
        Hero(c, hx, 96, t, t < 2.5);
        Hakase(c, 228, 92, t, true);
        if (t > 2.6) Bubble(c, 248, 58, "ようこそ!", 238, 92);
    }

    private static void S1Generate(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        Hero(c, 18, 100, t);
        if (t > 0.2) Bubble(c, 6, 34, "経費の申請を\n金額に応じて\n承認させたい", 30, 98);

        // 要件 → AI
        var off = (int)(t * 12);
        c.Arrow(92, 70, 136, 80, Yellow, 3, -off);
        if (t > 0.6) Packet(c, 92, 70, 136, 80, Loop(t, 1.0), Yellow, 3);

        Robot(c, 140, 62, t, AiRemap, 3);
        c.LabelCenter("AI", 158, 50, Black, Lavender);
        Gear(c, 124, 112, t, 2, "56");
        Gear(c, 176, 116, t + 0.3, 1, "5d");

        // AI → ソースファイルが生まれる
        string[] files =
        [
            "ExpenseService.cs", "ApprovalRouteBuilder.cs", "PasswordHasher.cs", "TaxCalculator.cs",
            "ExpenseJournalService.cs", "ZenginWriter.cs", "LoginForm.cs", "MainForm.cs",
        ];
        c.Arrow(186, 84, 214, 84, White, 2, -off);
        for (var i = 0; i < files.Length; i++)
        {
            var p = Ease(P(t, 1.0 + i * 0.35, 0.35));
            if (p <= 0) continue;
            var fx = L(186, 222, p);
            var fy = L(84, 20 + i * 13, p);
            FileIcon(c, fx, fy, p >= 1 ? files[i] : "", White);
        }
        if (t > 4.0) c.Label($"…ほか {x.Facts.TotalFiles - files.Length:N0} ファイル", 236, 126, Yellow, Black);
    }

    private static void S1Editor(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Slate);
        var lines = x.Facts.SampleSource.Select(l => l.Length > 66 ? l[..66] : l).ToList();
        c.AppWindow(6, 17, 372, 128, "PasswordHasher.cs - ExpenseAccounting.Core (エディター)", Sky, Black);

        var visible = (int)(t * 70);
        var total = CountChars(lines, lines.Count);
        // いまタイプしている行を求め、窓からはみ出たらスクロールする
        var cur = 0;
        var acc = 0;
        while (cur < lines.Count && acc + lines[cur].Length + 1 <= visible)
        {
            acc += lines[cur].Length + 1;
            cur++;
        }
        const int maxLines = 11;
        var first = Math.Max(0, Math.Min(cur, lines.Count - 1) - (maxLines - 1));
        var skip = CountChars(lines, first);
        var pos = Code(c, lines, 12, 32, maxLines, first, Math.Max(0, visible - skip), 22);
        if (visible < total ? Blink(t, 3) : Blink(t, 1)) c.Fill(pos.X, pos.Y, 5, 9, White);

        c.Label($"{Math.Min(cur + 1, lines.Count)} 行目", 330, 134, Black, Silver);
    }

    private static void S1Tree(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var src = x.Facts.Projects.Where(p => !p.IsTest).ToList();
        var tests = x.Facts.Projects.Where(p => p.IsTest).ToList();

        var rows = new List<(int Indent, string Text, int Color)>
        {
            (0, "ExpenseAccounting.slnx", Yellow),
            (1, "src", Orange),
        };
        rows.AddRange(src.Select(p => (2, p.ShortName, White)));
        if (tests.Count > 0)
        {
            rows.Add((1, "tests", Orange));
            rows.AddRange(tests.Select(p => (2, p.ShortName, Silver)));
        }

        for (var i = 0; i < rows.Count; i++)
        {
            if (t < i * 0.18) break;
            var (ind, text, col) = rows[i];
            var y = Top + 4 + i * 12;
            var xx = 8 + ind * 10;
            if (ind > 0) c.Fill(xx - 6, y + 4, 5, 1, Slate);
            if (col == Orange) c.Fill(xx, y + 1, 9, 7, Orange);
            else c.Sprite("file", xx, y - 1, 1);
            c.Text(text, xx + 12, y, col, FontSize.Small);
        }

        // 右側: プロジェクトごとのファイル数の棒グラフ
        var max = Math.Max(1, x.Facts.Projects.Max(p => p.Files));
        c.Text("ファイル数 (.cs)", 196, Top + 4, Silver, FontSize.Small);
        var all = src.Concat(tests).ToList();
        for (var i = 0; i < all.Count; i++)
        {
            var p = all[i];
            var y = Top + 18 + i * 15;
            var grow = Ease(P(t, 0.8 + i * 0.15, 0.8));
            var w = (int)(120 * p.Files / (double)max * grow);
            c.Text(p.ShortName, 150, y, White, FontSize.Small);
            c.Fill(198, y, Math.Max(1, w), 8, p.IsTest ? Lavender : Green);
            if (grow >= 1) c.Text($"{p.Files}", 200 + w + 3, y, Yellow, FontSize.Small);
        }
        if (t > 2.5)
            c.Label($"合計 {x.Facts.TotalFiles:N0} ファイル / {x.Facts.TotalLines:N0} 行", 200, 130, Black, Yellow);
    }

    private static void S1Layers(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 12);
        (string Name, string Role, string Sprite, int Y, int Color)[] layers =
        [
            ("ExpenseAccounting.App", "画面 (WinForms)", "pc", 20, Sky),
            ("ExpenseAccounting.Core", "業務ロジック (サービス)", "gear", 62, Green),
            ("SQL Server", "データ (テーブル)", "db", 104, Orange),
        ];
        const int bx = 24;
        foreach (var (name, role, sprite, y, col) in layers)
        {
            Block(c, bx, y, 170, 30, "", col);
            c.Text(name, bx + 30, y + 5, Black, FontSize.Small);
            c.Text(role, bx + 30, y + 16, Navy, FontSize.Small);
            c.Sprite(sprite, bx + 6, y + 6, 1, false, sprite == "gear" ? "53" : null);
        }
        c.Arrow(bx + 85, 50, bx + 85, 61, White);
        c.Arrow(bx + 85, 92, bx + 85, 103, White);

        // データの往復: 画面 → Core → DB → Core → 画面
        var k = Loop(t, 4.0);
        string label;
        int ly;
        if (k < 1) { Packet(c, bx + 91, 50, bx + 91, 62, k, Yellow); label = "ExpenseService.Submit(…)"; ly = 50; }
        else if (k < 2) { Packet(c, bx + 91, 92, bx + 91, 104, k - 1, Yellow); label = "INSERT … VALUES (@Amount …)"; ly = 92; }
        else if (k < 3) { Packet(c, bx + 79, 104, bx + 79, 92, k - 2, Green); label = "1 行 書きました"; ly = 92; }
        else { Packet(c, bx + 79, 62, bx + 79, 50, k - 3, Green); label = "提出しました"; ly = 50; }
        c.Arrow(bx + 172, ly + 6, bx + 196, ly + 6, k < 2 ? Yellow : Green);
        c.Label(label, bx + 200, ly + 1, Black, k < 2 ? Yellow : Green);
    }
    private static void S1Csproj(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var app = x.Facts.Find("App");
        var core = x.Facts.Find("Core");
        Card(c, 8, 20, "ExpenseAccounting.App.csproj", app, t, 0.2);
        Card(c, 200, 20, "ExpenseAccounting.Core.csproj", core, t, 1.4);
        if (t > 1.0)
        {
            var off = (int)(t * 10);
            c.Arrow(180, 64, 198, 64, Yellow, 2, -off);
            c.Label("参照", 176, 70, Black, Yellow);
        }

        static void Card(PixelCanvas c, int x0, int y0, string title, Core.Facts.ProjectInfo? p, double t, double start)
        {
            c.AppWindow(x0, y0, 176, 122, title, Orange, White);
            if (p is null) return;
            var rows = new List<(string K, string V)>
            {
                ("出力", p.OutputType + (p.OutputType == "Library" ? " (dll)" : " (exe)")),
                ("対象", p.TargetFramework),
                ("参照", p.References.Count == 0 ? "(なし)" : string.Join(", ", p.References.Select(r => r.Split('.').Last()))),
                ("部品", p.Packages.Count == 0 ? "(なし)" : ""),
            };
            for (var i = 0; i < rows.Count; i++)
            {
                if (t < start + i * 0.3) return;
                var y = y0 + 18 + i * 16;
                c.Fill(x0 + 4, y - 2, 30, 13, Navy);
                c.Text(rows[i].K, x0 + 7, y, White, FontSize.Small);
                c.Text(rows[i].V, x0 + 40, y, Black, FontSize.Small);
            }
            for (var j = 0; j < p.Packages.Count && j < 2; j++)
            {
                if (t < start + 1.3 + j * 0.3) return;
                var y = y0 + 80 + j * 20;
                var parts = p.Packages[j].Split(' ');
                c.Sprite("box", x0 + 6, y + 2, 1);
                c.Text(PixelCanvas.Ellipsis(parts[0], 150, FontSize.Small), x0 + 20, y, Brown, FontSize.Small);
                if (parts.Length > 1) c.Text("版 " + parts[1], x0 + 20, y + 9, Slate, FontSize.Small);
            }
        }
    }

    private static void S1Slnx(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(24, 18, 336, 126, Black, Yellow);
        c.TextCenter("ExpenseAccounting.slnx", 192, 24, Yellow);
        var src = x.Facts.Projects.Where(p => !p.IsTest).ToList();
        var tests = x.Facts.Projects.Where(p => p.IsTest).ToList();
        c.Text("/src/", 34, 44, Orange, FontSize.Small);
        c.Text("/tests/", 34, 96, Orange, FontSize.Small);

        var all = src.Select((p, i) => (p, X: 34 + i * 64, Y: 58)).Concat(tests.Select((p, i) => (p, X: 34 + i * 64, Y: 110))).ToList();
        for (var i = 0; i < all.Count; i++)
        {
            var (p, ex, ey) = all[i];
            var e = Ease(P(t, i * 0.25, 0.7));
            if (e <= 0) continue;
            var sx = i % 2 == 0 ? -60 : 420;
            var sy = 20 + i * 18;
            Block(c, L(sx, ex, e), L(sy, ey, e), 60, 24, p.ShortName, p.IsTest ? Lavender : Green, Black);
        }
        if (t > all.Count * 0.25 + 0.8) c.LabelCenter($"{all.Count} プロジェクトを 1 つに束ねる", 260, 112, Black, Yellow);
    }
}
