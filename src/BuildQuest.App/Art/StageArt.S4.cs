using BuildQuest.App.Engine;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Art;

/// <summary>ステージ 4: 出荷とインストール。</summary>
public static partial class StageArt
{
    private static void S4Publish(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Label("> dotnet publish -c Release -r win-x64 --self-contained", 10, 20, Green, Black);

        // 左: 自作のファイル、上: .NET ランタイム。合わせて dist へ
        Block(c, 10, 46, 96, 20, "App.exe / *.dll", Green, Black);
        Block(c, 10, 74, 96, 20, "NuGet の DLL", Orange, Black);
        Block(c, 10, 102, 96, 30, "", Lavender, Black);
        c.TextCenter(".NET ランタイム", 58, 106, Black, FontSize.Small);
        c.TextCenter("coreclr.dll ほか", 58, 118, Navy, FontSize.Small);

        Robot(c, 140, 66, t, null, 2);
        Gear(c, 128, 102, t, 1);
        var off = (int)(t * 10);
        foreach (var y in new[] { 56, 84, 116 }) c.Arrow(108, y, 136, 88, White, 2, -off);
        c.Arrow(170, 88, 220, 88, Yellow, 2, -off);

        // dist の箱がふくらむ
        var grow = Ease(P(t, 0.8, 2.0));
        var bw = L(40, 140, grow);
        var bh = L(30, 80, grow);
        c.Fill(230, 128 - bh, bw, bh, Brown);
        c.Rect(230, 128 - bh, bw, bh, Black);
        c.TextCenter("dist", 230 + bw / 2, 128 - bh + 4, Yellow);
        for (var i = 0; i < (int)(grow * 12); i++)
            c.Sprite("file", 236 + (i % 6) * 11, 128 - bh + 20 + (i / 6) * 13, 1);
        if (grow >= 1) c.Label(".NET の無い PC でも動く", 228, 132, Black, Yellow);
    }

    private static void S4Dist(PixelCanvas c, double t, ArtContext x)
    {
        Town(c, t);
        string[] items = ["install.cmd", "installer\\", "dist\\", "db\\", "docs\\", "README.md"];
        var truckX = L(30, 420, P(t, 2.6, 2.4));
        for (var i = 0; i < items.Length; i++)
        {
            var p = Ease(P(t, 0.2 + i * 0.3, 0.4));
            if (p <= 0) continue;
            var ix = 20 + (i % 3) * 54;
            var iy = L(14, 38 + i / 3 * 26, p);
            if (t < 2.6)
            {
                c.Sprite("box", ix, iy, 2);
                c.Label(items[i], ix - 2, iy + 20, Black, Yellow);
            }
        }
        // トラックで配る
        if (t >= 2.6)
        {
            c.Fill(truckX, 100, 60, 22, White);
            c.Rect(truckX, 100, 60, 22, Black);
            c.Fill(truckX + 60, 108, 18, 14, Red);
            c.Rect(truckX + 60, 108, 18, 14, Black);
            c.Fill(truckX + 66, 110, 8, 5, Sky);
            c.Circle(truckX + 12, 124, 4, Black, true);
            c.Circle(truckX + 66, 124, 4, Black, true);
            c.Text("配布一式", truckX + 6, 106, Navy, FontSize.Small);
        }
        c.Text("build-dist.cmd で dist を作る", 200, 20, Navy, FontSize.Small);
    }

    private static void S4Install(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(10, 18, 364, 126, Black, Silver);
        c.Text("install.cmd", 20, 24, Yellow);
        string[] steps =
        [
            "1. アプリケーションの発行",
            "2. ファイルのコピー (利用者フォルダの Programs\\WorkflowKikan)",
            "3. SQL Server の確認",
            "4. データベースの作成",
            "5. ショートカットの作成",
        ];
        for (var i = 0; i < steps.Length; i++)
        {
            var y = 44 + i * 19;
            var p = P(t, 0.3 + i * 0.7, 0.6);
            c.Text(steps[i], 20, y, p > 0 ? White : Slate, FontSize.Small);
            c.Bar(20, y + 10, 280, 3, p, Green, Slate);
            if (p >= 1) Check(c, 306, y + 1);
            if (i == 2)
            {
                c.Sprite("lock", 248, y - 2, 1);
                c.Text("新規導入時のみ管理者", 140, y, Orange, FontSize.Small);
            }
        }
    }

    private static void S4Db(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Sprite("db", 20, 56, 3);
        c.LabelCenter("SQL Server", 41, 44, Black, Orange);
        for (var i = 0; i < x.Facts.SqlFiles; i++)
        {
            var p = P(t, i * 0.12, 0.4);
            if (p <= 0 || p >= 1) continue;
            FileIcon(c, L(120, 50, p), 30 + (i % 6) * 14, "", White);
        }
        c.Text($"db\\*.sql {x.Facts.SqlFiles} 本", 12, 116, White, FontSize.Small);

        // テーブルを 1 個 = 1 マスで積み上げる
        var tables = x.Facts.Tables;
        var views = x.Facts.Views;
        var shownT = (int)(tables * P(t, 0.8, 2.6));
        const int cols = 20;
        for (var i = 0; i < shownT; i++)
        {
            var cx = 150 + (i % cols) * 11;
            var cy = 36 + (i / cols) * 11;
            c.Fill(cx, cy, 9, 9, i < tables * 0.2 ? Sky : Green);
            c.Rect(cx, cy, 9, 9, Black);
        }
        if (t > 3.4)
        {
            for (var i = 0; i < views; i++)
            {
                var cx = 150 + ((tables + i) % cols) * 11;
                var cy = 36 + ((tables + i) / cols) * 11;
                c.Fill(cx, cy, 9, 9, Yellow);
                c.Rect(cx, cy, 9, 9, Black);
            }
        }
        c.Text($"テーブル {shownT} / {tables}", 150, 22, White, FontSize.Small);
        if (t > 3.4) c.Label($"ビュー {views}", 300, 22, Black, Yellow);
    }

    private static void S4Demo(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        Block(c, 10, 30, 96, 22, "DemoDataService", Lavender, Black);
        string[] calls = ["ExpenseService.Save", "ExpenseService.Submit", "Approve / Journalize", "PaymentService …"];
        for (var i = 0; i < calls.Length; i++)
        {
            var y = 62 + i * 18;
            var lit = Loop(t, 3.2) > i * 0.8;
            Block(c, 10, y, 112, 14, calls[i], lit ? Green : Slate, lit ? Black : Silver);
            if (lit) Packet(c, 122, y + 7, 236, 86, P(Loop(t, 3.2), i * 0.8, 0.6), Yellow, 3);
        }
        c.Sprite("db", 240, 64, 3);
        c.Label("申請・承認・仕訳…", 236, 120, Black, Yellow);
        if (t > 2.0)
        {
            Check(c, 130, 22);
            c.Text("入れられた = 業務ロジックが動いた", 142, 22, Green, FontSize.Small);
        }
        Cross(c, 130, 36, 6, Red);
        c.Text("INSERT 文で直接入れる方式は使わない", 142, 36, Silver, FontSize.Small);
    }

    private static void S4Shortcut(PixelCanvas c, double t, ArtContext x)
    {
        // デスクトップ
        Bg(c, Sky);
        c.Dither(0, Top, PixelCanvas.W, AreaH, Navy, 1);
        c.Fill(0, 136, PixelCanvas.W, 10, Navy);
        c.Fill(4, 138, 14, 6, Sky);
        c.Text(DateTime.Now.ToString("HH:mm"), 350, 137, White, FontSize.Small);
        c.Sprite("file", 20, 24, 2);
        c.Text("ドキュメント", 10, 48, White, FontSize.Small);

        var p = P(t, 0.4, 0.4);
        if (p > 0)
        {
            c.Sprite("app", 170, 50, 3);
            c.TextCenter("ワークフロー型", 188, 90, White, FontSize.Small);
            c.TextCenter("基幹システム", 188, 101, White, FontSize.Small);
            if (p < 1 || Blink(t, 1.5))
                for (var i = 0; i < 4; i++)
                {
                    var a = t * 3 + i * Math.PI / 2;
                    c.Sprite("star", 185 + (int)(Math.Cos(a) * 30), 64 + (int)(Math.Sin(a) * 24), 1);
                }
        }
        // マウスカーソルが近づく
        var mp = Ease(P(t, 1.2, 1.4));
        var mx = L(330, 200, mp);
        var my = L(120, 72, mp);
        Cursor(c, mx, my);
    }

    private static void Cursor(PixelCanvas c, int x, int y)
    {
        for (var i = 0; i < 10; i++)
        {
            c.Fill(x, y + i, Math.Min(i + 1, 7), 1, White);
            c.Pixel(x + Math.Min(i + 1, 7), y + i, Black);
        }
        c.Fill(x, y, 1, 11, Black);
        c.Fill(x + 3, y + 10, 2, 3, White);
    }
}
