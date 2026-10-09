using BuildQuest.App.Engine;
using BuildQuest.Core.Lang;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Art;

/// <summary>ステージ 3: 翻訳工場 (Roslyn によるコンパイル)。</summary>
public static partial class StageArt
{
    private const string RoslynRemap = "6e52";
    public const string LexLine = "public const int Iterations = 100_000;";

    /// <summary>PasswordHasher.Verify (expense-accounting-system の実際のコード)。</summary>
    public static readonly string[] VerifySource =
    [
        "public static bool Verify(string password, byte[] expectedHash, byte[] salt)",
        "{",
        "    if (expectedHash is null || salt is null) return false;",
        "    var actual = Derive(password, salt);",
        "    return CryptographicOperations.FixedTimeEquals(actual, expectedHash);",
        "}",
    ];

    private static void S3Lexer(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var lineW = PixelCanvas.Measure(LexLine);
        var lx = 192 - lineW / 2;
        c.Fill(lx - 6, 20, lineW + 12, 20, Black);
        c.Text(LexLine, lx, 24, White);

        var toks = MiniLexer.Significant(LexLine);
        var cur = Math.Min(toks.Count - 1, (int)(t / 0.45));
        // スキャナー (読み取り位置) が文字の上を進む
        var tk = toks[cur];
        var sx = lx + PixelCanvas.Measure(LexLine[..tk.Start]);
        c.Rect(sx - 2, 21, PixelCanvas.Measure(tk.Text) + 4, 18, Yellow);
        c.Fill(sx - 2, 41, PixelCanvas.Measure(tk.Text) + 4, 2, Yellow);

        // 切り出されたトークンが下に並ぶ
        var bx = 16;
        var by = 58;
        for (var i = 0; i <= cur; i++)
        {
            var tok = toks[i];
            var w = Math.Max(PixelCanvas.Measure(tok.Text), PixelCanvas.Measure(MiniLexer.KindName(tok.Kind), FontSize.Small)) + 10;
            if (bx + w > 372)
            {
                bx = 16;
                by += 40;
            }
            var col = TokenColor(tok.Kind);
            var drop = (int)((1 - Ease(P(t, i * 0.45, 0.3))) * 20);
            c.Fill(bx, by - drop, w, 18, Black);
            c.Rect(bx, by - drop, w, 18, col);
            c.TextCenter(tok.Text, bx + w / 2, by + 3 - drop, col);
            c.TextCenter(MiniLexer.KindName(tok.Kind), bx + w / 2, by + 21 - drop, col, FontSize.Small);
            bx += w + 6;
        }
        Robot(c, 340, 104, t, RoslynRemap, 1);
    }

    private static void S3Tree(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        // (表示名, 種類, 親, x, 段)
        (string Text, string Kind, int Parent, int X, int Level)[] nodes =
        [
            ("FieldDeclaration", "フィールド宣言", -1, 192, 0),
            ("public", "修飾子", 0, 60, 1),
            ("const", "修飾子", 0, 130, 1),
            ("VariableDeclaration", "変数宣言", 0, 270, 1),
            ("int", "PredefinedType", 3, 200, 2),
            ("Iterations", "VariableDeclarator", 3, 318, 2),
            ("=", "EqualsValueClause", 5, 318, 3),
            ("100_000", "NumericLiteral", 6, 318, 4),
        ];
        int Y(int level) => 18 + level * 23;
        for (var i = 0; i < nodes.Length; i++)
        {
            var n = nodes[i];
            if (t < i * 0.35) break;
            if (n.Parent >= 0)
            {
                var pa = nodes[n.Parent];
                c.Line(pa.X, Y(pa.Level) + 22, n.X, Y(n.Level) - 1, Silver);
            }
            var col = n.Level == 0 ? Yellow : n.Kind == "修飾子" ? Sky : n.Text == "100_000" ? Pink : White;
            var w = Math.Max(PixelCanvas.Measure(n.Text, FontSize.Small), 30) + 8;
            c.Fill(n.X - w / 2, Y(n.Level), w, 12, Black);
            c.Rect(n.X - w / 2, Y(n.Level), w, 12, col);
            c.TextCenter(n.Text, n.X, Y(n.Level) + 1, col, FontSize.Small);
            c.TextCenter(n.Kind, n.X, Y(n.Level) + 12, Silver, FontSize.Small);
        }
    }

    private static void CodePanel(PixelCanvas c, int x0, int y0, int w, IReadOnlyList<string> lines, int highlight = -1, string title = "PasswordHasher.cs")
    {
        c.AppWindow(x0, y0, w, lines.Count * 10 + 18, title, Sky, Black);
        Code(c, lines, x0 + 6, y0 + 15, lines.Count, 0, int.MaxValue, 0, highlight);
    }

    private static void S3Semantic(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var cur = Math.Min(4, (int)(t / 0.8));
        int[] lineOf = [0, 2, 3, 4, 4];
        CodePanel(c, 6, 17, 372, VerifySource, lineOf[cur]);
        string[] checks =
        [
            "password : string / expectedHash, salt : byte[]",
            "expectedHash is null || salt is null  → bool",
            "Derive(string, byte[]) → byte[]   actual : byte[]",
            "FixedTimeEquals(ReadOnlySpan<byte>, ReadOnlySpan<byte>) → bool",
            "戻り値 bool = 宣言した型 bool",
        ];
        for (var i = 0; i <= cur; i++)
        {
            var y = 97 + i * 9;
            c.Text(checks[i], 22, y, i == cur ? White : Silver, FontSize.Small);
            if (t > i * 0.8 + 0.5) Check(c, 10, y + 1);
        }
        // 虫めがね
        var my = 32 + lineOf[cur] * 10;
        c.Circle(360, my, 6, Yellow);
        c.Line(364, my + 4, 370, my + 10, Yellow);
    }

    private static void S3Error(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        string[] bad = ["// もしこう書いたら…", "string s = 1;"];
        CodePanel(c, 6, 17, 220, bad, -1, "Example.cs");
        // 赤い波線
        var ux = 12 + PixelCanvas.Measure("string s = ", FontSize.Small);
        for (var i = 0; i < 8; i++) c.Pixel(ux + i, 46 + (i % 2), Red);

        c.AppWindow(6, 66, 372, 36, "エラー一覧", Red, Black);
        if (t > 0.6)
        {
            Cross(c, 12, 84, 5);
            c.Text("CS0029  型 'int' を 'string' に暗黙的に変換できません。", 24, 83, White, FontSize.Small);
        }
        if (t > 1.2)
        {
            c.Text("ビルドに失敗しました。  1 エラー", 12, 110, Red);
            Block(c, 250, 22, 110, 30, "Core.dll", Slate, Silver);
            Cross(c, 296, 28, 18);
            c.Text("作られない", 276, 56, Red, FontSize.Small);
        }
        if (t > 1.8) c.Text("エラーを直すまで、先へは進めない", 12, 128, Yellow, FontSize.Small);
    }

    private static void S3Il(PixelCanvas c, double t, ArtContext x) => IlScene(c, t, x, false);

    private static void S3Il2(PixelCanvas c, double t, ArtContext x) => IlScene(c, t, x, true);

    private static void IlScene(PixelCanvas c, double t, ArtContext x, bool spotlight)
    {
        Bg(c, Navy);
        CodePanel(c, 6, 17, 372, VerifySource[3..5], -1, "C#: PasswordHasher.Verify (抜粋)");

        // ベルトコンベヤー
        var beltY = 57;
        c.Fill(6, beltY, 372, 6, Slate);
        for (var i = 0; i < 40; i++) c.Fill(6 + ((i * 10 + (int)(t * 30)) % 372), beltY + 2, 4, 2, Black);
        Robot(c, 350, 50, t, RoslynRemap, 1);
        Gear(c, 330, 54, t, 1, "5e");

        var il = x.Facts.SampleIl;
        c.AppWindow(6, 66, 372, 80, x.Facts.IlIsLive ? "IL (ビルド済み Core.dll から逆アセンブル)" : "IL (控え)", Lavender, Black);
        var maxLines = spotlight ? 5 : 6;
        var shown = spotlight ? il.Count : Math.Min(il.Count, (int)(t / 0.25) + 1);
        var first = spotlight
            ? Math.Clamp(il.ToList().FindIndex(l => l.Contains("op_Implicit")) - 1, 0, Math.Max(0, il.Count - maxLines))
            : Math.Max(0, shown - maxLines);
        for (var i = 0; i < maxLines && first + i < shown; i++)
        {
            var ln = il[first + i];
            var y = 81 + i * 10;
            var hot = spotlight && ln.Contains("op_Implicit");
            if (hot && Blink(t, 1.5)) c.Fill(9, y - 1, 366, 10, Plum);
            var colon = ln.IndexOf(':');
            if (colon > 0)
            {
                c.Text(ln[..(colon + 1)], 12, y, Slate, FontSize.Small);
                var rest = ln[(colon + 1)..].TrimStart();
                var sp = rest.IndexOf(' ');
                var op = sp > 0 ? rest[..sp] : rest;
                c.Text(op, 62, y, Sky, FontSize.Small);
                if (sp > 0) c.Text(PixelCanvas.Ellipsis(rest[(sp + 1)..], 250, FontSize.Small), 122, y, hot ? Yellow : White, FontSize.Small);
            }
            else c.Text(ln, 12, y, White, FontSize.Small);
        }
        if (spotlight && t > 0.5) c.Label("byte[] → ReadOnlySpan<byte> (コンパイラが追加)", 110, 133, Black, Yellow);
    }

    private static void S3Dll(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        (string Text, int Color, int Sx, int Sy)[] parts =
        [
            ("IL (命令)", Sky, 20, 24),
            ("メタデータ (型・メソッドの一覧)", Lavender, 20, 64),
            ("マニフェスト (名前・版・参照)", Orange, 20, 104),
        ];
        var boxX = 250;
        var boxY = 50;
        for (var i = 0; i < parts.Length; i++)
        {
            var (text, col, sx, sy) = parts[i];
            var p = Ease(P(t, 0.4 + i * 0.6, 0.8));
            var px = L(sx, boxX + 10, p);
            var py = L(sy, boxY + 14 + i * 4, p);
            if (p < 1) c.Label(text, px, py, Black, col);
            else c.Fill(boxX + 8 + i * 30, boxY + 30, 26, 6, col);
        }
        var closed = P(t, 2.4, 0.4);
        c.Fill(boxX, boxY, 120, 50, Brown);
        c.Rect(boxX, boxY, 120, 50, Black);
        c.Fill(boxX - 4, boxY - 8 + (int)(closed * 8) - (closed < 1 ? 8 : 0), 128, 8, Orange);
        c.Rect(boxX - 4, boxY - 8 + (int)(closed * 8) - (closed < 1 ? 8 : 0), 128, 8, Black);
        Gear(c, boxX + 52, boxY + 8, t, 2, "5a");
        if (closed >= 1)
        {
            c.LabelCenter("ExpenseAccounting.Core.dll", boxX + 60, boxY + 56, Black, Yellow);
            if (Blink(t, 2)) c.Sprite("star", boxX + 112, boxY - 14, 1);
            c.TextCenter($"{x.Facts.Find("Core")?.Files ?? 0} 個の .cs → DLL 1 個", boxX + 60, boxY + 72, White, FontSize.Small);
        }
    }

    private static void S3App(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        Block(c, 8, 40, 90, 24, "Core.dll", Green, Black);
        var appFiles = x.Facts.Find("App")?.Files ?? 0;
        for (var i = 0; i < 5; i++) c.Sprite("file", 30 + i * 4, 92 - i * 3, 1);
        c.Text($"App の .cs ×{appFiles}", 8, 108, White, FontSize.Small);

        Robot(c, 150, 52, t, RoslynRemap, 2);
        c.LabelCenter("Roslyn", 162, 40, Black, Pink);
        var off = (int)(t * 10);
        c.Arrow(98, 52, 144, 66, Yellow, 2, -off);
        c.Label("参照", 106, 44, Black, Yellow);
        c.Arrow(70, 96, 144, 80, White, 2, -off);
        Packet(c, 98, 52, 144, 66, Loop(t, 1.2) / 1.2, Yellow, 3);

        var p1 = P(t, 1.2, 0.5);
        var p2 = P(t, 2.0, 0.5);
        c.Arrow(182, 70, 230, 50, White, 2, -off);
        c.Arrow(182, 74, 230, 104, White, 2, -off);
        if (p1 > 0) Block(c, 234, 38, L(10, 140, Ease(p1)), 24, p1 >= 1 ? "ExpenseAccounting.App.dll" : "", Sky, Black);
        if (p2 > 0)
        {
            c.Sprite("app", 216, 92, 2);
            if (p2 >= 1)
            {
                c.Text("ExpenseAccounting.App.exe", 246, 96, Yellow, FontSize.Small);
                c.Text("(アプリホスト)", 246, 108, Silver, FontSize.Small);
            }
        }
    }

    private static void S3Output(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Slate);
        c.AppWindow(6, 17, 372, 128, "src\\ExpenseAccounting.App\\bin\\Debug\\net10.0-windows", Sky, White);
        var files = x.Facts.AppOutputFiles
            .OrderBy(f => f.StartsWith("ExpenseAccounting") ? 0 : 1)
            .ThenBy(f => f.EndsWith(".exe") ? 0 : f.EndsWith(".dll") ? 1 : 2)
            .ThenBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();
        const int perCol = 9;
        var shown = Math.Min(files.Count, (int)(t / 0.1) + 1);
        var slots = files.Count > perCol * 2 ? perCol * 2 - 1 : perCol * 2;
        for (var i = 0; i < shown && i < slots; i++)
        {
            var f = files[i];
            var col = i / perCol;
            var row = i % perCol;
            var fx = 12 + col * 184;
            var fy = 32 + row * 10;
            var mine = f.StartsWith("ExpenseAccounting");
            if (f.EndsWith(".exe")) c.Fill(fx, fy + 1, 7, 7, Sky);
            else if (f.EndsWith(".dll")) c.Fill(fx, fy + 1, 7, 7, mine ? Green : Orange);
            else c.Fill(fx, fy + 1, 7, 7, Silver);
            c.Text(PixelCanvas.Ellipsis(f, 170, FontSize.Small), fx + 10, fy, mine ? Navy : Slate, FontSize.Small);
        }
        if (files.Count > slots && shown > slots)
            c.Text($"…ほか {files.Count - slots} 個", 206, 32 + (perCol - 1) * 10, Slate, FontSize.Small);
        c.Fill(8, 124, 368, 1, Silver);
        c.Fill(200, 128, 7, 6, Green);
        c.Text("自作", 210, 127, Navy, FontSize.Small);
        c.Fill(250, 128, 7, 6, Orange);
        c.Text("NuGet から", 260, 127, Navy, FontSize.Small);
    }
}
