using BuildQuest.App.Engine;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Art;

/// <summary>ステージ 5: プログラムの目覚め (起動・CLR・JIT・メッセージループ)。</summary>
public static partial class StageArt
{
    private const string ClrRemap = "6c51c7";
    private const string JitRemap = "6952";

    /// <summary>Program.Main (expense-accounting-system の App\Program.cs を短くしたもの)。</summary>
    public static readonly string[] MainSource =
    [
        "private static void Main()",
        "{",
        "    ApplicationConfiguration.Initialize();",
        "    Application.ThreadException += (_, e) => …;  // 例外の受け皿",
        "    settings = AppSettings.Load();               // appsettings.json",
        "    var session = new Session(settings);",
        "    var error = session.Db.TestConnection();     // SELECT 1",
        "    while (error is not null) { /* 接続設定画面 */ }",
        "    Application.Run(new ShellContext(session));",
        "}",
    ];

    private static void S5Click(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Sky);
        c.Dither(0, Top, 200, AreaH, Navy, 1);
        c.Sprite("app", 40, 40, 3);
        c.TextCenter("基幹システム", 58, 80, White, FontSize.Small);
        var k = Loop(t, 4.0);
        Cursor(c, 62, 60);
        if (k > 0.5 && k < 0.65 || k > 0.8 && k < 0.95) c.Circle(62, 60, 7, Yellow);

        // メモリ (右側) にプロセスが置かれる
        c.Fill(210, Top, 174, AreaH, Black);
        c.Text("メモリ", 216, 18, Silver, FontSize.Small);
        for (var i = 0; i < 9; i++)
        {
            var y = 32 + i * 12;
            c.Rect(216, y, 160, 10, Slate);
        }
        var fill = P(k, 1.0, 1.2);
        if (fill > 0)
        {
            var rows = (int)Math.Ceiling(fill * 4);
            for (var i = 0; i < rows; i++) c.Fill(217, 33 + (2 + i) * 12, 158, 8, i == 0 ? Sky : Navy);
            c.Text("App.exe", 222, 33 + 2 * 12, Black, FontSize.Small);
        }
        if (k > 2.4)
        {
            c.Window(226, 92, 140, 40, Navy, Yellow);
            c.Text("プロセス", 234, 98, Yellow, FontSize.Small);
            c.Text("ExpenseAccounting.App", 234, 110, White, FontSize.Small);
        }
        Arrow(c, 120, 70, 206, 70, t);

        static void Arrow(PixelCanvas c, int a, int b, int d, int e, double t) => c.Arrow(a, b, d, e, White, 3, -(int)(t * 10));
    }

    private static void S5Host(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        (string Name, string Note, int Color)[] chain =
        [
            ("App.exe", "アプリホスト", Sky),
            ("runtimeconfig", "使う .NET の版", Silver),
            ("hostfxr.dll", "ランタイムを探す", Lavender),
            ("hostpolicy.dll", "読む DLL を決める", Lavender),
            ("coreclr.dll", "CLR 本体", Green),
        ];
        for (var i = 0; i < chain.Length; i++)
        {
            var bx = 8 + i * 75;
            var y = 40 + (i % 2) * 34;
            var lit = t > 0.3 + i * 0.6;
            Block(c, bx, y, 70, 20, chain[i].Name, lit ? chain[i].Color : Slate, lit ? Black : Silver);
            if (lit) c.TextCenter(chain[i].Note, bx + 35, y + 24, White, FontSize.Small);
            if (i < chain.Length - 1)
            {
                var nx = 8 + (i + 1) * 75;
                var ny = 40 + ((i + 1) % 2) * 34;
                c.Arrow(bx + 70, y + 10, nx, ny + 10, lit ? Yellow : Slate);
                if (lit && t < 0.9 + i * 0.6) Packet(c, bx + 70, y + 10, nx, ny + 10, P(t, 0.3 + i * 0.6, 0.6), Yellow, 3);
            }
        }
        c.Text("※ runtimeconfig = ExpenseAccounting.App.runtimeconfig.json", 8, 118, Silver, FontSize.Small);
        if (t > 3.4) c.Label("ここから先は .NET の世界", 230, 22, Black, Yellow);
    }

    private static void S5Clr(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        Robot(c, 14, 62, t, ClrRemap, 3);
        c.LabelCenter("CLR", 32, 50, Black, Sky);

        c.Text("読み込んだアセンブリ", 140, 20, White, FontSize.Small);
        (string Name, double At)[] asm = [("ExpenseAccounting.App.dll", 0.4), ("System.Windows.Forms.dll", 1.0), ("ExpenseAccounting.Core.dll", 3.0)];
        for (var i = 0; i < asm.Length; i++)
        {
            var y = 34 + i * 18;
            var loaded = t > asm[i].At;
            Block(c, 140, y, 160, 14, asm[i].Name, loaded ? (i == 2 ? Green : Sky) : Slate, loaded ? Black : Silver);
            if (!loaded) c.Text("まだ読まない", 306, y + 2, Slate, FontSize.Small);
            else if (i == 2) c.Text("初めて使う時に", 306, y + 2, Yellow, FontSize.Small);
        }
        if (t > 1.6)
        {
            c.Window(140, 92, 236, 40, Black, Yellow);
            c.Text("入口を発見:", 148, 98, Yellow, FontSize.Small);
            c.Text("ExpenseAccounting.App.Program.Main()", 148, 112, White, FontSize.Small);
        }
        Packet(c, 80, 80, 136, 41, Loop(t, 1.5) / 1.5, Sky, 3);
    }

    private static void S5Jit(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var il = x.Facts.SampleIl;
        c.AppWindow(6, 18, 150, 84, "IL (Verify)", Lavender, Black);
        for (var i = 0; i < 6 && i < il.Count; i++)
        {
            var ln = il[i];
            var colon = ln.IndexOf(':');
            c.Text(PixelCanvas.Ellipsis(colon > 0 ? ln[(colon + 1)..].Trim() : ln, 140, FontSize.Small), 11, 34 + i * 10, Sky, FontSize.Small);
        }

        Robot(c, 170, 44, t, JitRemap, 2);
        c.LabelCenter("JIT", 182, 32, Black, Orange);
        Gear(c, 168, 82, t * 2, 2, "59");
        var off = (int)(t * 12);
        c.Arrow(158, 60, 166, 60, Yellow, 2, -off);
        c.Arrow(198, 60, 222, 60, Yellow, 2, -off);

        // 機械語 (イメージ)
        c.AppWindow(226, 18, 152, 84, "x64 機械語 (イメージ)", Orange, Black);
        string[] asm = ["55", "48 8B EC", "48 85 F6", "74 1E", "48 85 D2", "74 19", "E8 xx xx xx xx", "…"];
        var shown = (int)(Loop(t, 6) / 0.3);
        for (var i = 0; i < asm.Length && i < shown; i++)
            c.Text(asm[i], 232 + (i / 6) * 70, 34 + (i % 6) * 10, Green, FontSize.Small);

        // 呼び出し回数: 1 回目は翻訳、2 回目以降は翻訳済みを使う
        var calls = 1 + (int)(Loop(t, 6) / 1.5);
        c.Text($"Verify の呼び出し: {calls} 回目", 10, 112, White, FontSize.Small);
        if (calls == 1) c.Label("JIT で翻訳中…", 10, 126, Black, Orange);
        else c.Label("翻訳済みの機械語をそのまま実行", 10, 126, Black, Green);
    }

    private static void S5Main(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        int[] steps = [2, 3, 4, 6, 8];
        var cur = steps[Math.Min(steps.Length - 1, (int)(t / 0.9))];
        CodePanel(c, 6, 17, 372, MainSource.Select(l => l.Length > 72 ? l[..72] : l).ToList(), cur, "Program.cs (要約)");
        var y = 32 + cur * 10;
        c.Fill(2, y, 4, 7, Yellow);
        c.Pixel(6, y + 3, Yellow);
    }

    private static void S5Ping(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Sprite("pc", 20, 50, 3);
        c.LabelCenter("App", 44, 38, Black, Sky);
        c.Sprite("db", 300, 46, 3);
        c.LabelCenter("SQL Server", 321, 34, Black, Orange);
        c.Line(72, 70, 296, 70, Slate);
        c.Line(72, 90, 296, 90, Slate);

        var k = Loop(t, 4.0);
        if (k < 1.5)
        {
            var p = P(k, 0, 1.5);
            var px = L(74, 280, p);
            c.Label("SELECT 1", px, 64, Black, Yellow);
        }
        else if (k < 3.0)
        {
            var p = P(k, 1.5, 1.5);
            var px = L(280, 74, p);
            c.Label("1", px, 84, Black, Green);
        }
        if (k > 3.0)
        {
            Check(c, 160, 110);
            c.Text("接続 OK → 次へ", 172, 110, Green);
        }
        c.Text("Database.TestConnection()", 120, 128, Silver, FontSize.Small);
    }

    private static void S5Loop(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Window(6, 22, 92, 112, Black, Sky);
        c.TextCenter("Windows", 52, 28, Sky, FontSize.Small);
        string[] msgs = ["WM_LBUTTONDOWN", "WM_KEYDOWN", "WM_PAINT", "WM_MOUSEMOVE", "WM_CLOSE"];
        for (var i = 0; i < msgs.Length; i++)
        {
            var y = 42 + i * 17;
            var p = Loop(t + i * 0.7, 3.5) / 3.5;
            Block(c, 12, y, 80, 13, msgs[i], i == (int)(t / 0.7) % msgs.Length ? Yellow : Silver, Black);
            if (p > 0.85) c.Fill(94, y + 5, (int)((p - 0.85) * 300), 2, Yellow);
        }

        // 輪: GetMessage → DispatchMessage → イベント処理
        var cx = 214;
        var cy = 76;
        c.Circle(cx, cy, 44, Silver);
        string[] stops = ["GetMessage (待つ)", "DispatchMessage (配る)", "イベント処理"];
        for (var i = 0; i < 3; i++)
        {
            var a = -Math.PI / 2 + i * 2 * Math.PI / 3;
            var sx = cx + (int)(Math.Cos(a) * 44);
            var sy = cy + (int)(Math.Sin(a) * 44);
            c.Circle(sx, sy, 4, i == 2 ? Green : Sky, true);
            var tx = i == 0 ? sx - 40 : i == 1 ? sx + 6 : sx - 66;
            c.Label(stops[i], tx, sy + (i == 0 ? -14 : 4), Black, i == 2 ? Green : Sky);
        }
        var ang = -Math.PI / 2 + t * 1.6;
        c.Circle(cx + (int)(Math.Cos(ang) * 44), cy + (int)(Math.Sin(ang) * 44), 3, Yellow, true);
        c.TextCenter("Application.Run", cx, cy - 6, Yellow, FontSize.Small);
        c.TextCenter("ループ", cx, cy + 6, Yellow, FontSize.Small);
        c.Text("例: クリック → login.Click += (_, _) => TryLogin();", 110, 132, Silver, FontSize.Small);
    }

    private static void S5Shell(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        (string Name, int X, int Y, int Color)[] st =
        [
            ("ログイン画面", 30, 40, Sky),
            ("メイン画面", 250, 40, Green),
            ("アプリ終了", 140, 112, Red),
        ];
        foreach (var s in st) Block(c, s.X, s.Y, 100, 22, s.Name, s.Color, Black, Black, FontSize.Normal);

        c.Arrow(130, 46, 248, 46, Yellow);
        c.Label("ログイン成功", 150, 34, Black, Yellow);
        c.Arrow(248, 58, 130, 58, White);
        c.Label("ログアウト", 160, 62, Black, White);
        c.Arrow(80, 62, 150, 110, Silver);
        c.Arrow(300, 62, 230, 110, Silver);
        c.Text("閉じる", 72, 86, Silver, FontSize.Small);
        c.Text("閉じる", 284, 86, Silver, FontSize.Small);

        // 状態を巡るコマ
        var k = Loop(t, 6);
        (int X, int Y) pos = k < 1.5 ? (80, 51) : k < 2.5 ? (L(80, 300, P(k, 1.5, 1)), 46) : k < 4 ? (300, 51) : k < 5 ? (L(300, 80, P(k, 4, 1)), 58) : (80, 51);
        c.Sprite("hero", pos.X - 5, pos.Y - 30, 1);
        c.Text("ShellContext : ApplicationContext", 210, 132, Silver, FontSize.Small);
    }
}
