using BuildQuest.App.Engine;
using BuildQuest.Core.Facts;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Art;

/// <summary>ステージ 2: 材料あつめ (MSBuild と restore)。</summary>
public static partial class StageArt
{
    /// <summary>端末の窓に、1 行ずつ出力が流れる様子。</summary>
    private static void Terminal(PixelCanvas c, int x0, int y0, int w, int h, string title, IReadOnlyList<(string Text, int Color)> lines, double t,
        double perLine = 0.35, double typeFirst = 1.2)
    {
        c.AppWindow(x0, y0, w, h, title, Slate, Black);
        var maxLines = (h - 16) / 10;
        var shown = new List<(string, int)>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (i == 0)
            {
                var n = (int)(lines[0].Text.Length * P(t, 0, typeFirst));
                shown.Add((lines[0].Text[..n], lines[0].Color));
                if (n < lines[0].Text.Length) break;
                continue;
            }
            if (t < typeFirst + i * perLine) break;
            shown.Add(lines[i]);
        }
        var first = Math.Max(0, shown.Count - maxLines);
        for (var i = first; i < shown.Count; i++)
        {
            var (text, col) = shown[i];
            c.Text(PixelCanvas.Ellipsis(text, w - 10, FontSize.Small), x0 + 5, y0 + 15 + (i - first) * 10, col, FontSize.Small);
        }
        if (Blink(t, 2))
        {
            var ly = y0 + 15 + Math.Min(shown.Count - first, maxLines - 1) * 10;
            c.Fill(x0 + 5, ly, 5, 9, Silver);
        }
    }

    public static List<(string Text, int Color)> BuildLog(ProjectFacts f)
    {
        var lines = new List<(string, int)>
        {
            ("> dotnet build ExpenseAccounting.slnx", White),
            ("  復元対象のプロジェクトを決定しています...", Silver),
        };
        foreach (var p in f.Projects) lines.Add(($"  {p.Name}.csproj を復元しました。", Silver));
        foreach (var p in f.BuildOrder())
        {
            var ext = p.IsTest || p.OutputType == "Library" ? "dll" : "dll";
            lines.Add(($"  {p.Name} -> ...\\bin\\Debug\\net10.0-windows\\{p.Name}.{ext}", Green));
        }
        lines.Add(("", White));
        lines.Add(("ビルドに成功しました。", Yellow));
        lines.Add(("    0 個の警告", Silver));
        lines.Add(("    0 エラー", Silver));
        return lines;
    }

    private static void S2Terminal(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Terminal(c, 6, 17, 300, 128, "ターミナル", BuildLog(x.Facts), t);
        Robot(c, 318, 70, t);
        c.LabelCenter("MSBuild", 330, 58, Black, Silver);
        if ((int)(t * 4) % 2 == 0) Gear(c, 348, 116, t, 1);
    }

    /// <summary>依存グラフ上の位置 (参照されない深さで段を分ける)。</summary>
    private static Dictionary<string, (int X, int Y)> GraphLayout(ProjectFacts f)
    {
        var depth = new Dictionary<string, int>();
        foreach (var p in f.BuildOrder())
            depth[p.Name] = p.References.Where(depth.ContainsKey).Select(r => depth[r] + 1).DefaultIfEmpty(0).Max();

        var result = new Dictionary<string, (int, int)>();
        foreach (var g in depth.GroupBy(kv => kv.Value))
        {
            var names = g.Select(kv => kv.Key).ToList();
            var y = 118 - g.Key * 40;
            for (var i = 0; i < names.Count; i++)
            {
                const int left = 80, right = 320;
                var x = names.Count == 1 ? (left + right) / 2 : left + i * (right - left) / (names.Count - 1);
                result[names[i]] = (x, y);
            }
        }
        return result;
    }

    private static void S2Graph(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        Robot(c, 8, 62, t);
        c.LabelCenter("MSBuild", 20, 50, Black, Silver);

        var pos = GraphLayout(x.Facts);
        var order = x.Facts.BuildOrder().ToList();
        var off = (int)(t * 8);
        // 矢印: 頼る側 → 頼られる側
        foreach (var p in x.Facts.Projects)
            foreach (var r in p.References.Where(pos.ContainsKey))
            {
                var (ax, ay) = pos[p.Name];
                var (bx, by) = pos[r];
                c.Arrow(ax + 25, ay + 16, bx + 25, by - 1, Silver, 2, -off);
            }

        for (var i = 0; i < order.Count; i++)
        {
            var p = order[i];
            var (px, py) = pos[p.Name];
            var lit = t > 1.0 + i * 0.45;
            Block(c, px, py, 50, 16, p.ShortName, lit ? Green : Slate, lit ? Black : Silver);
            if (lit)
            {
                c.Circle(px + 50, py, 5, Yellow, true);
                c.TextCenter((i + 1).ToString(), px + 50, py - 5, Black, FontSize.Small);
            }
        }
        if (t > 1.0 + order.Count * 0.45)
            c.Label("① から順にビルド (頼られる側が先)", 92, 22, Black, Yellow);
    }

    private static void S2Nuget(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Sky);
        c.Fill(0, 110, PixelCanvas.W, 36, Navy);
        c.Dither(0, 104, PixelCanvas.W, 6, Navy, 2);
        for (var i = 0; i < 16; i++) c.Fill((int)((i * 37 + t * 20) % 400) - 10, 136 + (i * 5) % 8, 6, 1, Sky);

        c.Sprite("cloud", 10, 20, 3);
        c.TextCenter("nuget.org", 34, 36, Navy, FontSize.Small);

        // 倉庫 (利用者フォルダの .nuget\packages)
        c.Sprite("house", 288, 58, 3, false, "84");
        c.LabelCenter(".nuget\\packages", 309, 46, White, Brown);

        var pkgs = x.Facts.DirectPackages.Where(p => p.StartsWith("Microsoft.Data") || p.StartsWith("Microsoft.Identity")).ToList();
        if (pkgs.Count == 0) pkgs = ["Microsoft.Data.SqlClient", "Microsoft.Identity.Client"];
        for (var i = 0; i < pkgs.Count; i++)
        {
            var p = P(t, 0.5 + i * 1.2, 1.4);
            if (p <= 0) continue;
            var bx = L(60, 296 + i * 14, p);
            var by = L(46, 84 - i * 10, p) - (int)(Math.Sin(p * Math.PI) * 30);
            c.Sprite("box", bx, by, 2);
            if (p < 1) c.Label(pkgs[i], bx - 10, by - 12, Black, Yellow);
            else c.Text(pkgs[i], 120, 112 + i * 12, Yellow, FontSize.Small);
        }
        if (t > 3.2)
        {
            Block(c, 12, 114, 92, 22, "Core が使う", Green, Black);
            c.Arrow(104, 124, 116, 124, Yellow);
        }
    }

    private static void S2Transitive(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        string[] direct = ["Microsoft.Data.SqlClient", "Microsoft.Identity.Client"];
        var closure = x.Facts.PackageClosure.Select(s => s.Split('/')[0]).ToList();
        var deps = closure.Where(n => !direct.Contains(n)).ToList();

        Block(c, 8, 20, 60, 18, "Core", Green, Black);
        for (var i = 0; i < direct.Length; i++)
        {
            var y = 50 + i * 40;
            c.Line(38, 38, 38, y + 4, White);
            c.Line(38, y + 4, 44, y + 4, White);
            c.Sprite("box", 46, y - 2, 2);
            c.Text(direct[i].Replace("Microsoft.", "Microsoft.\n").Split('\n')[0], 8, y + 18, Yellow, FontSize.Small);
            c.Text(direct[i]["Microsoft.".Length..], 8, y + 28, Yellow, FontSize.Small);
        }

        // 芋づる式に増える依存パッケージ (右側に 2 列で並べる)
        for (var i = 0; i < deps.Count && i < 22; i++)
        {
            var appear = P(t, 0.6 + i * 0.12, 0.3);
            if (appear <= 0) continue;
            var px = 156 + (i % 2) * 114;
            var py = 20 + i / 2 * 10;
            var fromIdentity = deps[i].Contains("Identity") || deps[i].Contains("Jwt");
            if (appear < 1) c.Line(72, fromIdentity ? 94 : 54, px - 4, py + 4, Orange);
            c.Fill(px - 6, py + 2, 4, 4, fromIdentity ? Lavender : Orange);
            var shortName = deps[i].StartsWith("Microsoft.") ? deps[i]["Microsoft.".Length..] : deps[i];
            c.Text(PixelCanvas.Ellipsis(shortName, 108, FontSize.Small), px, py, appear >= 1 ? Silver : White, FontSize.Small);
        }
        var count = 2 + (int)Math.Round(deps.Count * P(t, 0.6, deps.Count * 0.12 + 0.3));
        c.Label($"そろったパッケージ {Math.Min(closure.Count, count)} 個 (Microsoft. は省略)", 156, 132, Black, Yellow);
    }
    private static void S2Assets(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Slate);
        var lines = x.Facts.AssetsPreview;
        c.AppWindow(6, 17, 250, 128, "obj\\project.assets.json", Orange, Black);
        const int maxLines = 11;
        var scroll = (int)(Loop(t, Math.Max(1, lines.Count - maxLines) * 0.35 + 1.5) / 0.35);
        var first = Math.Clamp(scroll, 0, Math.Max(0, lines.Count - maxLines));
        for (var i = 0; i < maxLines && first + i < lines.Count; i++)
        {
            var ln = lines[first + i];
            var col = ln.Contains("\"type\"") ? Yellow : ln.TrimStart().StartsWith("\"Microsoft") || ln.TrimStart().StartsWith("\"System") ? Green : Silver;
            c.Text(PixelCanvas.Ellipsis(ln, 240, FontSize.Small), 11, 32 + i * 10, col, FontSize.Small);
        }

        // 倉庫: 2 回目からは手元から
        c.Sprite("house", 278, 60, 3, false, "84");
        for (var i = 0; i < 4; i++) c.Sprite("box", 270 + (i % 2) * 26, 108 + (i / 2) * 10 - 6, 2);
        c.LabelCenter("倉庫にあれば", 318, 30, Black, Yellow);
        c.LabelCenter("取り寄せない", 318, 42, Black, Yellow);
    }

    private static void S2Incremental(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        FileIcon(c, 10, 20, "MainForm.cs (App) を編集した", Yellow);
        if (Blink(t, 3)) c.Sprite("star", 4, 16, 1);

        c.Fill(8, 38, 368, 12, Slate);
        string[] head = ["プロジェクト", "ソース更新", "DLL 更新", "判定"];
        int[] cx = [12, 112, 192, 272];
        for (var i = 0; i < head.Length; i++) c.Text(head[i], cx[i], 40, White, FontSize.Small);

        var src = x.Facts.BuildOrder().Where(p => !p.IsTest).ToList();
        for (var i = 0; i < src.Count; i++)
        {
            var y = 54 + i * 16;
            var p = src[i];
            var edited = p.ShortName == "App";
            c.Text(p.ShortName, cx[0], y, White, FontSize.Small);
            c.Text(edited ? "10:42" : "09:10", cx[1], y, edited ? Yellow : Silver, FontSize.Small);
            c.Text("09:15", cx[2], y, Silver, FontSize.Small);
            var judge = P(t, 0.8 + i * 0.5, 0.2);
            if (judge >= 1)
            {
                if (edited) c.Label("ビルドする", cx[3], y, Black, Orange);
                else c.Label("スキップ", cx[3], y, Black, Green);
            }
            else if (judge > 0) c.Fill(cx[1] - 4, y - 1, 170, 10, Lavender);
        }
        if (t > 0.8 + src.Count * 0.5) c.Label("ソースが DLL より新しい時だけ作り直す", 160, 132, Black, Yellow);
    }
}
