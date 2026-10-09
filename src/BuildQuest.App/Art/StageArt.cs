using BuildQuest.App.Engine;
using BuildQuest.Core.Facts;
using BuildQuest.Core.Lang;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Art;

/// <summary>アニメーションが参照するもの。</summary>
public sealed record ArtContext(ProjectFacts Facts, byte[] Salt, byte[] Key, IReadOnlyDictionary<string, string> Measured);

/// <summary>
/// ステージの各コマのアニメーション。Scene 名ごとに 1 つの描画関数を持ち、
/// t (そのコマに入ってからの秒数) だけで絵が決まる (= 何度描いても同じ絵になる)。
/// 描いてよい範囲は y = <see cref="Top"/>〜<see cref="Bottom"/> (上は HUD、下は会話窓)。
/// </summary>
public static partial class StageArt
{
    public const int Top = 14;
    public const int Bottom = 146;
    public const int AreaH = Bottom - Top;

    private delegate void Painter(PixelCanvas c, double t, ArtContext x);

    private static readonly Dictionary<string, Painter> Painters = new()
    {
        ["s1_town"] = S1Town,
        ["s1_generate"] = S1Generate,
        ["s1_editor"] = S1Editor,
        ["s1_tree"] = S1Tree,
        ["s1_layers"] = S1Layers,
        ["s1_csproj"] = S1Csproj,
        ["s1_slnx"] = S1Slnx,

        ["s2_terminal"] = S2Terminal,
        ["s2_graph"] = S2Graph,
        ["s2_nuget"] = S2Nuget,
        ["s2_transitive"] = S2Transitive,
        ["s2_assets"] = S2Assets,
        ["s2_incremental"] = S2Incremental,

        ["s3_lexer"] = S3Lexer,
        ["s3_tree"] = S3Tree,
        ["s3_semantic"] = S3Semantic,
        ["s3_error"] = S3Error,
        ["s3_il"] = S3Il,
        ["s3_il2"] = S3Il2,
        ["s3_dll"] = S3Dll,
        ["s3_app"] = S3App,
        ["s3_output"] = S3Output,

        ["s4_publish"] = S4Publish,
        ["s4_dist"] = S4Dist,
        ["s4_install"] = S4Install,
        ["s4_db"] = S4Db,
        ["s4_demo"] = S4Demo,
        ["s4_shortcut"] = S4Shortcut,

        ["s5_click"] = S5Click,
        ["s5_host"] = S5Host,
        ["s5_clr"] = S5Clr,
        ["s5_jit"] = S5Jit,
        ["s5_main"] = S5Main,
        ["s5_ping"] = S5Ping,
        ["s5_loop"] = S5Loop,
        ["s5_shell"] = S5Shell,

        ["s6_form"] = S6Form,
        ["s6_fetch"] = S6Fetch,
        ["s6_pbkdf2"] = S6Pbkdf2,
        ["s6_compare"] = S6Compare,
        ["s6_lock"] = S6Lock,

        ["s7_form"] = S7Form,
        ["s7_validate"] = S7Validate,
        ["s7_route"] = S7Route,
        ["s7_slider"] = S7Slider,
        ["s7_tx"] = S7Tx,
        ["s7_sql"] = S7Sql,
        ["s7_approve"] = S7Approve,

        ["s8_tax"] = S8Tax,
        ["s8_journal"] = S8Journal,
        ["s8_balance"] = S8Balance,
        ["s8_post"] = S8Post,
        ["s8_zengin"] = S8Zengin,
        ["s8_bank"] = S8Bank,
        ["s8_recap"] = S8Recap,
    };

    public static bool Has(string scene) => Painters.ContainsKey(scene);

    public static IEnumerable<string> SceneNames => Painters.Keys;

    public static void Draw(string scene, PixelCanvas c, double t, ArtContext x)
    {
        if (Painters.TryGetValue(scene, out var p)) p(c, t, x);
        else
        {
            Bg(c, Black);
            c.TextCenter($"(未定義の場面 {scene})", 192, 70, Red);
        }
    }

    /*================================================================ 共通の小道具 */

    /// <summary>start 秒から dur 秒かけて 0→1。</summary>
    private static double P(double t, double start, double dur) => Math.Clamp((t - start) / dur, 0, 1);

    private static int L(int a, int b, double p) => a + (int)Math.Round((b - a) * p);

    private static double Ease(double p) => p < 0.5 ? 2 * p * p : 1 - Math.Pow(-2 * p + 2, 2) / 2;

    private static bool Blink(double t, double hz = 2) => (int)(t * hz * 2) % 2 == 0;

    /// <summary>周期 period 秒でくり返す t。</summary>
    private static double Loop(double t, double period) => t % period;

    private static void Bg(PixelCanvas c, int color) => c.Fill(0, Top, PixelCanvas.W, AreaH, color);

    /// <summary>方眼の背景 (工場・設計図の雰囲気)。</summary>
    private static void Grid(PixelCanvas c, int bg, int line, int step = 12)
    {
        Bg(c, bg);
        for (var x = 0; x < PixelCanvas.W; x += step) c.Fill(x, Top, 1, AreaH, line);
        for (var y = Top; y < Bottom; y += step) c.Fill(0, y, PixelCanvas.W, 1, line);
    }

    /// <summary>上下にゆれる (歩き・待機のアニメーション)。</summary>
    private static int Bob(double t, double speed = 3) => (int)(Math.Sin(t * speed * Math.PI) * 1.5);

    private static void Hero(PixelCanvas c, int x, int y, double t, bool walking = false, bool flip = false) =>
        c.Sprite(walking && (int)(t * 6) % 2 == 1 ? "hero2" : "hero", x, y + (walking ? 0 : Bob(t, 1)), 2, flip);

    private static void Hakase(PixelCanvas c, int x, int y, double t, bool flip = false) =>
        c.Sprite("hakase", x, y + Bob(t, 0.8), 2, flip);

    /// <summary>ロボット (色違いで MSBuild / Roslyn / CLR / JIT / AI を描き分ける)。</summary>
    private static void Robot(PixelCanvas c, int x, int y, double t, string? remap = null, int scale = 2) =>
        c.Sprite("robot", x, y + Bob(t, 1.2), scale, false, remap);

    /// <summary>歯車。t で向きを変えて回っているように見せる。</summary>
    private static void Gear(PixelCanvas c, int x, int y, double t, int scale = 2, string? remap = null) =>
        c.Sprite("gear", x, y, scale, (int)(t * 6) % 2 == 1, remap);

    /// <summary>線に沿って動く光の粒 (データが流れている表現)。</summary>
    private static void Packet(PixelCanvas c, int x0, int y0, int x1, int y1, double p, int color, int size = 4)
    {
        var x = L(x0, x1, p);
        var y = L(y0, y1, p);
        c.Fill(x - size / 2, y - size / 2, size, size, color);
        c.Rect(x - size / 2 - 1, y - size / 2 - 1, size + 2, size + 2, Black);
    }

    /// <summary>チェックマーク。</summary>
    private static void Check(PixelCanvas c, int x, int y, int color = Green)
    {
        c.Line(x, y + 3, x + 2, y + 5, color);
        c.Line(x + 2, y + 5, x + 7, y, color);
        c.Line(x, y + 4, x + 2, y + 6, color);
        c.Line(x + 2, y + 6, x + 7, y + 1, color);
    }

    private static void Cross(PixelCanvas c, int x, int y, int size = 7, int color = Red)
    {
        c.Line(x, y, x + size, y + size, color);
        c.Line(x + 1, y, x + size + 1, y + size, color);
        c.Line(x + size, y, x, y + size, color);
        c.Line(x + size + 1, y, x + 1, y + size, color);
    }

    /// <summary>フキダシ。</summary>
    private static void Bubble(PixelCanvas c, int x, int y, string text, int tailX, int tailY, FontSize size = FontSize.Small)
    {
        var lines = text.Split('\n');
        var w = lines.Max(l => PixelCanvas.Measure(l, size)) + 8;
        var lh = PixelCanvas.LineHeight(size);
        var h = lines.Length * lh + 6;
        c.Line(tailX, tailY, x + w / 2 - 3, y + h - 1, Black);
        c.Line(tailX + 1, tailY, x + w / 2 + 3, y + h - 1, Black);
        c.Fill(x, y, w, h, White);
        c.Rect(x, y, w, h, Black);
        for (var i = 0; i < lines.Length; i++) c.Text(lines[i], x + 4, y + 3 + i * lh, Black, size);
    }

    /// <summary>ファイルのアイコン + 名前。</summary>
    private static void FileIcon(PixelCanvas c, int x, int y, string name, int fg = White, string? remap = null)
    {
        c.Sprite("file", x, y, 1, false, remap);
        if (name.Length > 0) c.Text(name, x + 12, y + 1, fg, FontSize.Small);
    }

    /// <summary>名前付きの箱 (プロジェクトや DLL)。</summary>
    private static void Block(PixelCanvas c, int x, int y, int w, int h, string text, int bg, int fg = White, int border = Black, FontSize size = FontSize.Small)
    {
        c.Fill(x, y, w, h, bg);
        c.Rect(x, y, w, h, border);
        c.Fill(x + 1, y + h - 2, w - 2, 1, Black);
        c.TextCenter(text, x + w / 2, y + (h - PixelCanvas.LineHeight(size)) / 2 + 1, fg, size);
    }

    public static int TokenColor(TokenKind k) => k switch
    {
        TokenKind.Keyword => Sky,
        TokenKind.Identifier => White,
        TokenKind.Number => Pink,
        TokenKind.String => Orange,
        TokenKind.Comment => Green,
        TokenKind.Punctuation => Silver,
        _ => White,
    };

    /// <summary>
    /// 色付きのコードを描く (10px)。visibleChars 文字まで表示し、それ以降は描かない
    /// (タイプ中の表現)。戻り値は最後に描いた文字の位置 (カーソル用)。
    /// </summary>
    private static (int X, int Y) Code(PixelCanvas c, IReadOnlyList<string> lines, int x, int y, int maxLines,
        int firstLine = 0, int visibleChars = int.MaxValue, int lineNoWidth = 0, int highlight = -1)
    {
        var shown = 0;
        var cursor = (x, y);
        for (var i = 0; i < maxLines && firstLine + i < lines.Count; i++)
        {
            var ln = firstLine + i;
            var yy = y + i * 10;
            if (ln == highlight) c.Fill(x - 2, yy - 1, 380 - x, 10, Plum);
            if (lineNoWidth > 0) c.Text((ln + 1).ToString().PadLeft(3), x, yy, Slate, FontSize.Small);
            var xx = x + lineNoWidth;
            foreach (var tok in MiniLexer.Tokenize(lines[ln]))
            {
                var text = tok.Text;
                if (shown >= visibleChars) return cursor;
                if (shown + text.Length > visibleChars) text = text[..(visibleChars - shown)];
                c.Text(text, xx, yy, TokenColor(tok.Kind), FontSize.Small);
                xx += PixelCanvas.Measure(text, FontSize.Small);
                shown += text.Length;
                cursor = (xx, yy);
            }
            shown++; // 改行
            cursor = (x + lineNoWidth, yy + 10);
        }
        return cursor;
    }

    private static int CountChars(IReadOnlyList<string> lines, int upto) =>
        lines.Take(upto).Sum(l => l.Length + 1);

    /// <summary>16 進のバイト列 (区切りなし) を n バイト分。</summary>
    private static string HexBytes(byte[] b, int from, int count) =>
        string.Join(" ", b.Skip(from).Take(count).Select(v => v.ToString("X2")));
}
