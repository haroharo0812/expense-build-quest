using BuildQuest.App.Engine;
using BuildQuest.Core.Sim;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Art;

/// <summary>ステージ 6: 門番の試練 (パスワード認証)。</summary>
public static partial class StageArt
{
    private static void LoginForm(PixelCanvas c, int x0, int y0, double t, bool pressed)
    {
        c.AppWindow(x0, y0, 180, 104, "ログイン - ワークフロー型基幹システム", Sky, Silver);
        c.Text("ログインID", x0 + 10, y0 + 22, Black, FontSize.Small);
        c.Fill(x0 + 70, y0 + 20, 100, 13, White);
        c.Rect(x0 + 70, y0 + 20, 100, 13, Slate);
        const string id = "yamada";
        c.Text(id[..(int)(id.Length * P(t, 0.2, 0.8))], x0 + 73, y0 + 22, Black, FontSize.Small);

        c.Text("パスワード", x0 + 10, y0 + 44, Black, FontSize.Small);
        c.Fill(x0 + 70, y0 + 42, 100, 13, White);
        c.Rect(x0 + 70, y0 + 42, 100, 13, Slate);
        var n = (int)(10 * P(t, 1.1, 1.0));
        for (var i = 0; i < n; i++) c.Circle(x0 + 76 + i * 8, y0 + 48, 2, Black, true);

        var bx = x0 + 60;
        var by = y0 + 70;
        c.Fill(bx + (pressed ? 1 : 0), by + (pressed ? 1 : 0), 60, 16, pressed ? Slate : White);
        c.Rect(bx, by, 60, 16, Black);
        c.TextCenter("ログイン", bx + 30 + (pressed ? 1 : 0), by + 3 + (pressed ? 1 : 0), Black, FontSize.Small);
    }

    private static void S6Form(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var pressed = t > 2.4 && t < 2.7;
        LoginForm(c, 10, 22, t, pressed);
        if (t > 2.4) Cursor(c, 104, 102);
        if (t > 2.7)
        {
            var off = (int)(t * 10);
            c.Arrow(194, 100, 236, 100, Yellow, 2, -off);
            c.Label("Click イベント", 236, 74, Black, Yellow);
            Block(c, 240, 88, 136, 24, "AuthService.Login(id, pw)", Green, Black);
            c.Text("パスワードは画面とメモリの中だけ", 200, 124, Silver, FontSize.Small);
        }
    }

    private static void S6Fetch(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Sprite("db", 14, 40, 3);
        c.LabelCenter("m_user", 35, 30, Black, Orange);
        var p = Ease(P(t, 0.3, 0.8));
        var wx = L(40, 70, p);
        c.Window(wx, 34, 300, 82, Black, Orange);
        if (p >= 1)
        {
            c.Text("LoginId", wx + 10, 42, Silver, FontSize.Small);
            c.Text("yamada", wx + 80, 42, White, FontSize.Small);
            c.Text("Salt (16B)", wx + 10, 56, Silver, FontSize.Small);
            c.Text(HexBytes(x.Salt, 0, 16).Replace(" ", ""), wx + 80, 56, Yellow, FontSize.Small);
            c.Text("Hash (32B)", wx + 10, 70, Silver, FontSize.Small);
            c.Text(HexBytes(x.Key, 0, 16).Replace(" ", ""), wx + 80, 70, Green, FontSize.Small);
            c.Text(HexBytes(x.Key, 16, 16).Replace(" ", ""), wx + 80, 80, Green, FontSize.Small);
            c.Text("FailedLoginCount", wx + 10, 94, Silver, FontSize.Small);
            c.Text("0", wx + 100, 94, White, FontSize.Small);
        }
        if (t > 1.4)
        {
            c.Text("パスワード", 120, 124, Silver);
            c.Line(116, 130, 186, 130, Red);
            c.Line(116, 131, 186, 131, Red);
            c.Text("は保存しない", 190, 124, Red);
        }
    }

    private static void S6Pbkdf2(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Label("パスワード ●●●●●●●●●●", 10, 24, Black, White);
        c.Label("ソルト " + HexBytes(x.Salt, 0, 4) + " …", 10, 40, Black, Yellow);
        var off = (int)(t * 10);
        c.Arrow(130, 30, 150, 60, White, 2, -off);
        c.Arrow(110, 46, 150, 64, White, 2, -off);

        // ミキサー
        c.Fill(152, 50, 80, 50, Slate);
        c.Rect(152, 50, 80, 50, Black);
        c.TextCenter("HMAC-SHA256", 192, 54, White, FontSize.Small);
        Gear(c, 166, 70, t * 3, 2, "56");
        Gear(c, 196, 72, t * 3 + 0.1, 2, "59");

        var p = P(t, 0.2, 2.6);
        var count = (int)(BusinessSim.Pbkdf2Iterations * Math.Pow(p, 1.6));
        c.Fill(152, 104, 80, 14, Black);
        c.TextCenter($"{count:N0} 回", 192, 106, Yellow);
        c.Bar(152, 120, 80, 3, p, Yellow);

        if (p >= 1)
        {
            c.Arrow(234, 76, 250, 76, Green);
            c.Window(252, 50, 126, 54, Black, Green);
            c.Text("できた鍵 (32B)", 258, 56, Green, FontSize.Small);
            for (var r = 0; r < 4; r++) c.Text(HexBytes(x.Key, r * 8, 8).Replace(" ", ""), 258, 68 + r * 9, White, FontSize.Small);
            c.Label($"このPCで {x.Measured.GetValueOrDefault("pbkdf2ms", "?")} ミリ秒", 254, 112, Black, Yellow);
        }
    }

    private static void S6Compare(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var wrong = (byte[])x.Key.Clone();
        wrong[0] ^= 0x5A;
        wrong[7] ^= 0x11;
        var cursor = (int)(Loop(t, 5.5) / 0.1);
        Row(c, 20, "正しいパスワードで計算", x.Key, x.Key, cursor);
        Row(c, 76, "まちがったパスワードで計算", wrong, x.Key, cursor);
        c.Text("CryptographicOperations.FixedTimeEquals", 150, 133, Silver, FontSize.Small);

        // 32 個のマス: 上 = 入力から計算した鍵、下 = 保存済みのハッシュ
        static void Row(PixelCanvas c, int y, string title, byte[] a, byte[] b, int cursor)
        {
            c.Text(title, 10, y, White, FontSize.Small);
            var at = Math.Min(cursor, 31);
            c.Text($"{at + 1,2} バイト目  {a[at]:X2} と {b[at]:X2}", 200, y, a[at] == b[at] ? Green : Red, FontSize.Small);
            for (var i = 0; i < 32; i++)
            {
                var cx = 10 + i * 11;
                var done = i < cursor;
                var same = a[i] == b[i];
                c.Fill(cx, y + 13, 9, 9, !done ? Slate : same ? Green : Red);
                c.Fill(cx, y + 24, 9, 9, !done ? Slate : Sky);
            }
            if (cursor < 32) c.Rect(10 + cursor * 11 - 1, y + 12, 11, 22, Yellow);
            else
            {
                var ok = a.SequenceEqual(b);
                c.Label(ok ? "全部一致 → ログイン成功" : "不一致 (それでも 32 バイト全部比べた)", 10, y + 38, Black, ok ? Green : Red);
            }
        }
    }
    private static void S6Lock(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("失敗回数", 10, 22, White, FontSize.Small);
        var k = Loop(t, 8);
        var fails = Math.Min(BusinessSim.MaxFailedAttempts, (int)(k / 0.6));
        for (var i = 0; i < BusinessSim.MaxFailedAttempts; i++)
        {
            c.Rect(60 + i * 20, 20, 16, 16, Silver);
            if (i < fails) Cross(c, 64 + i * 20, 24, 7);
        }
        if (fails >= BusinessSim.MaxFailedAttempts)
        {
            c.Sprite("lock", 40, 50, 4);
            var remain = TimeSpan.FromMinutes(15) - TimeSpan.FromSeconds((k - 3.0) * 60);
            if (remain < TimeSpan.Zero) remain = TimeSpan.Zero;
            c.Window(90, 54, 120, 36, Black, Red);
            c.Text("ロック中", 98, 60, Red, FontSize.Small);
            c.Text($"あと {remain:mm\\:ss}", 98, 72, White);
            c.Text("(早送り表示)", 98, 94, Slate, FontSize.Small);
        }
        // 右: 成功すれば 0 に戻る
        c.Window(230, 22, 148, 104, Black, Green);
        c.Text("成功したら", 238, 30, Green, FontSize.Small);
        c.Text("FailedLoginCount = 0", 238, 44, White, FontSize.Small);
        c.Text("LockedUntil = NULL", 238, 56, White, FontSize.Small);
        c.Sprite("house", 268, 72, 2, false, "8b");
        if (Blink(t, 1)) c.Fill(282, 92, 6, 8, Yellow);
        c.Text("メイン画面へ", 262, 104 + 8, Green, FontSize.Small);
    }
}
