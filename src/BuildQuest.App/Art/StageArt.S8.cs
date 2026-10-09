using BuildQuest.App.Engine;
using BuildQuest.Core.Sim;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Art;

/// <summary>ステージ 8: お金になる (消費税・仕訳・転記・振込)。</summary>
public static partial class StageArt
{
    public static IReadOnlyList<BusinessSim.JournalLine> DemoJournal =>
        BusinessSim.ReimburseJournal(DemoExpense.Select(e => (e.Account, e.Amount)));

    private static void S8Tax(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("税額 = 税込額 × 10 ÷ 110  (明細ごとに切捨て)", 10, 20, Yellow);
        decimal sum = 0;
        for (var i = 0; i < DemoExpense.Length; i++)
        {
            var e = DemoExpense[i];
            var y = 44 + i * 34;
            var raw = e.Amount * 10m / 110m;
            var tax = BusinessSim.TaxIncluded(e.Amount, 0.10m);
            sum += tax;
            var p = P(t, 0.3 + i * 1.2, 0.3);
            if (p <= 0) continue;
            c.Text(e.Memo, 10, y, Silver, FontSize.Small);
            c.Text($"{e.Amount:N0} × 10 ÷ 110 = {raw:N2}…", 20, y + 12, White);
            if (t > 0.9 + i * 1.2)
            {
                c.Arrow(254, y + 18, 270, y + 18, Yellow);
                c.Label($"{tax:N0} 円", 276, y + 12, Black, raw == tax ? Green : Orange, FontSize.Normal);
                if (raw != tax) c.Text("切捨て", 340, y + 14, Orange, FontSize.Small);
            }
        }
        if (t > 3.0)
        {
            c.Fill(10, 114, 364, 1, Silver);
            c.Text($"消費税の合計 {sum:N0} 円  →  仮払消費税等", 10, 120, Yellow);
        }
    }

    private static void JournalTable(PixelCanvas c, int x0, int y0, double t, double perLine = 0.5)
    {
        var lines = DemoJournal;
        c.Fill(x0, y0, 364, 12, Slate);
        c.TextCenter("借方", x0 + 91, y0 + 1, White, FontSize.Small);
        c.TextCenter("貸方", x0 + 273, y0 + 1, White, FontSize.Small);
        c.Fill(x0 + 182, y0, 1, 80, Silver);
        int dr = 0, cr = 0;
        foreach (var (l, i) in lines.Select((l, i) => (l, i)))
        {
            if (t < 0.3 + i * perLine) break;
            var debit = l.Side == "借方";
            var row = debit ? dr++ : cr++;
            var bx = debit ? x0 + 4 : x0 + 186;
            var y = y0 + 16 + row * 13;
            c.Text(l.Account, bx, y, White, FontSize.Small);
            var amt = l.Amount.ToString("N0");
            c.Text(amt, bx + 174 - PixelCanvas.Measure(amt, FontSize.Small), y, Yellow, FontSize.Small);
        }
    }

    private static void S8Journal(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("仕訳 (立替精算・税抜経理)", 10, 18, Yellow);
        JournalTable(c, 10, 36, t);
        var lines = DemoJournal;
        if (t > 0.3 + lines.Count * 0.5)
        {
            var dr = lines.Where(l => l.Side == "借方").Sum(l => l.Amount);
            var cr = lines.Where(l => l.Side == "貸方").Sum(l => l.Amount);
            c.Fill(10, 118, 364, 1, Silver);
            c.Text($"合計 {dr:N0}", 14, 122, Green);
            c.Text($"合計 {cr:N0}", 196, 122, Green);
            Check(c, 360, 124);
        }
    }

    private static void S8Balance(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var lines = DemoJournal;
        var drFull = lines.Where(l => l.Side == "借方").Sum(l => l.Amount);
        var cr = lines.Where(l => l.Side == "貸方").Sum(l => l.Amount);
        var tax = lines.Where(l => l.Account.Contains("消費税")).Sum(l => l.Amount);
        var addTax = P(t, 1.8, 0.6);
        var dr = drFull - tax + tax * (decimal)addTax;

        // てんびん: 差額に応じて傾く
        var diff = (double)(cr - dr) / 10_000.0;
        var tilt = (int)Math.Round(Math.Clamp(diff * 6, -14, 14));
        var cx = 192;
        c.Fill(cx - 2, 60, 5, 64, Brown);
        c.Fill(cx - 24, 122, 50, 6, Brown);
        c.Line(cx - 90, 60 - tilt, cx + 90, 60 + tilt, Yellow);
        c.Line(cx - 90, 61 - tilt, cx + 90, 61 + tilt, Yellow);
        c.Circle(cx, 60, 3, Orange, true);
        Pan(c, cx - 90, 60 - tilt, "借方", dr);
        Pan(c, cx + 90, 60 + tilt, "貸方", cr);

        if (addTax <= 0)
        {
            c.Label($"差額 {cr - dr:N0} 円 → 登録できない", 116, 20, White, Red);
        }
        else if (addTax < 1)
        {
            c.Label("仮払消費税等 を借方へ", 130, 20, Black, Yellow);
        }
        else
        {
            c.Label("釣り合った → 登録 OK", 130, 20, Black, Green);
        }

        static void Pan(PixelCanvas c, int x, int y, string side, decimal amount)
        {
            c.Line(x - 20, y + 30, x, y, Silver);
            c.Line(x + 20, y + 30, x, y, Silver);
            c.Fill(x - 26, y + 30, 52, 5, Silver);
            c.Sprite("coin", x - 10, y + 22, 1);
            c.Sprite("coin", x + 2, y + 22, 1);
            c.TextCenter(side, x, y + 38, White, FontSize.Small);
            c.TextCenter(amount.ToString("N0"), x, y + 50, Yellow, FontSize.Small);
        }
    }

    private static void S8Post(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        Block(c, 10, 22, 70, 22, "仕訳", Yellow, Black, Black, FontSize.Normal);
        string[] books = ["旅費交通費", "仮払消費税等", "未払金"];
        for (var i = 0; i < books.Length; i++)
        {
            var bx = 110;
            var by = 20 + i * 26;
            c.Fill(bx, by, 80, 20, i == 2 ? Plum : Forest);
            c.Rect(bx, by, 80, 20, Black);
            c.Fill(bx + 2, by + 2, 4, 16, Brown);
            c.Text(books[i], bx + 10, by + 5, White, FontSize.Small);
            var p = P(Loop(t, 4), i * 0.4, 0.8);
            if (p > 0 && p < 1) Packet(c, 80, 33, bx, by + 10, p, Yellow, 3);
        }
        c.Text("総勘定元帳", 112, 100, Silver, FontSize.Small);
        c.Text("(転記)", 112, 110, Silver, FontSize.Small);

        string[] chain = ["月次締め", "試算表", "財務諸表", "決算確定"];
        for (var i = 0; i < chain.Length; i++)
        {
            var y = 22 + i * 26;
            var lit = t > 1.2 + i * 0.6;
            Block(c, 240, y, 110, 20, chain[i], lit ? Sky : Slate, lit ? Black : Silver, Black, FontSize.Normal);
            if (i < chain.Length - 1) c.Arrow(295, y + 20, 295, y + 25, lit ? Yellow : Slate);
        }
        c.Arrow(192, 50, 236, 32, White, 2, -(int)(t * 10));
    }

    private static void S8Zengin(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var recs = BusinessSim.ZenginSample(1, DemoTotal);
        string[] kinds = ["ヘッダー", "データ", "トレーラー", "エンド"];
        int[] colors = [Sky, Green, Orange, Lavender];
        const int view = 64;
        var maxOff = 120 - view;
        var tri = (t * 10) % (maxOff * 2);
        var off = (int)(tri < maxOff ? tri : maxOff * 2 - tri);

        c.Text("総合振込ファイル (1 行 120 バイト固定 × 4 種類 / Shift_JIS)", 8, 18, Yellow, FontSize.Small);
        const int x0 = 58;
        for (var i = 0; i < view; i++)
        {
            var col = off + i + 1;
            var px = x0 + i * 5;
            c.Fill(px + 2, 40, 1, col % 10 == 0 ? 4 : 2, Silver);
            if (col % 10 == 0) c.Text(col.ToString(), px - 4, 31, Silver, FontSize.Small);
        }
        for (var r = 0; r < recs.Count; r++)
        {
            var y = 48 + r * 16;
            c.Label(kinds[r], 6, y, Black, colors[r]);
            c.Fill(x0 - 2, y - 2, view * 5 + 4, 13, Black);
            for (var i = 0; i < view; i++)
            {
                var colIndex = off + i;
                var ch = recs[r][colIndex];
                if (r == 1)
                {
                    var field = BusinessSim.ZenginFieldAt(colIndex);
                    if (field == "振込金額") c.Fill(x0 + i * 5, y - 1, 5, 11, Plum);
                    else if (field == "受取人名") c.Fill(x0 + i * 5, y - 1, 5, 11, Forest);
                }
                if (ch != ' ') c.Text(ch.ToString(), x0 + i * 5, y, colIndex == 0 ? colors[r] : White, FontSize.Small);
            }
        }
        c.Fill(x0 - 2, 112, 8, 8, Forest);
        c.Text("受取人名", x0 + 8, 112, Silver, FontSize.Small);
        c.Fill(x0 + 60, 112, 8, 8, Plum);
        c.Text("振込金額", x0 + 70, 112, Silver, FontSize.Small);
        c.Text($"{off + 1}〜{off + view} 桁目を表示 (左右に流れる)", 190, 112, Silver, FontSize.Small);
        c.Text("1 桁目 = データ区分 (1/2/8/9)", 190, 124, Silver, FontSize.Small);
    }
    private static void S8Bank(PixelCanvas c, double t, ArtContext x)
    {
        Town(c, t);
        c.Sprite("pc", 20, 80, 2);
        c.Sprite("bank", 160, 60, 4);
        c.LabelCenter("銀行", 192, 46, Black, Yellow);
        Hero(c, 320, 96, t);
        c.LabelCenter("山田さん", 330, 128, Black, White);

        var k = Loop(t, 5);
        if (k < 1.6) FileIcon(c, L(52, 156, P(k, 0, 1.6)), 82 - (int)(Math.Sin(P(k, 0, 1.6) * Math.PI) * 20), "", White);
        else if (k < 3.6)
            for (var i = 0; i < 4; i++)
            {
                var p = P(k, 1.6 + i * 0.2, 1.2);
                if (p > 0 && p < 1) c.Sprite("coin", L(226, 318, p), 90 - (int)(Math.Sin(p * Math.PI) * 24), 1);
            }
        else c.Label($"+{DemoTotal:N0} 円 振込", 290, 70, Black, Green);
    }

    private static void S8Recap(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        // 夜空と花火
        for (var i = 0; i < 40; i++) c.Pixel((i * 97) % 384, Top + (i * 53) % 60, (i + (int)(t * 4)) % 5 == 0 ? Yellow : Silver);
        for (var f = 0; f < 3; f++)
        {
            var k = Loop(t + f * 0.9, 2.7) / 2.7;
            var fx = 70 + f * 120;
            var fy = 40;
            var r = (int)(k * 22);
            if (k < 0.8)
                for (var a = 0; a < 12; a++)
                {
                    var ang = a * Math.PI / 6;
                    c.Fill(fx + (int)(Math.Cos(ang) * r), fy + (int)(Math.Sin(ang) * r), 2, 2, new[] { Pink, Yellow, Sky }[f]);
                }
        }

        (string Icon, string Label, string? Remap)[] steps =
        [
            ("file", "ソース", null),
            ("gear", "ビルド", "56"),
            ("box", "発行", null),
            ("app", "起動", null),
            ("lock", "ログイン", null),
            ("person", "承認", null),
            ("coin", "仕訳", null),
            ("bank", "支払", null),
        ];
        var y = 88;
        c.Fill(10, y + 22, 364, 3, Peach);
        for (var i = 0; i < steps.Length; i++)
        {
            var sx = 16 + i * 46;
            var (w, h) = PixelCanvas.SpriteSize(steps[i].Icon);
            var lit = t > i * 0.4;
            c.Sprite(steps[i].Icon, sx + (16 - w) / 2, y + 18 - h, 1, false, lit ? steps[i].Remap : "05152535455565768595a5b5c5d5e5f5");
            c.TextCenter(steps[i].Label, sx + 8, y + 28, lit ? White : Slate, FontSize.Small);
        }
        var hx = L(4, 16 + 7 * 46, Ease(P(t, 0, 3.2)));
        Hero(c, hx, y - 34, t, t < 3.2);
        if (t > 3.4) c.LabelCenter("全行程クリア!", 192, 22, Black, Yellow, FontSize.Normal);
    }
}
