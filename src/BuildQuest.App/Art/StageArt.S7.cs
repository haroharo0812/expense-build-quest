using BuildQuest.App.Engine;
using BuildQuest.Core.Sim;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Art;

/// <summary>ステージ 7: 申請の旅 (ワークフロー)。</summary>
public static partial class StageArt
{
    public static readonly (string Account, string Memo, decimal Amount)[] DemoExpense =
    [
        ("旅費交通費", "新幹線 東京→新大阪 往復", 28_600m),
        ("旅費交通費", "ホテル 1 泊", 12_000m),
    ];

    public static decimal DemoTotal => DemoExpense.Sum(e => e.Amount);

    private static void ExpenseForm(PixelCanvas c, int x0, int y0, double t, int lines)
    {
        c.AppWindow(x0, y0, 300, 104, "経費精算 - 新規作成", Sky, White);
        c.Fill(x0 + 4, y0 + 16, 292, 11, Silver);
        c.Text("科目", x0 + 8, y0 + 17, Black, FontSize.Small);
        c.Text("内容", x0 + 70, y0 + 17, Black, FontSize.Small);
        c.Text("金額 (税込)", x0 + 220, y0 + 17, Black, FontSize.Small);
        for (var i = 0; i < DemoExpense.Length && i < lines; i++)
        {
            var y = y0 + 32 + i * 14;
            c.Text(DemoExpense[i].Account, x0 + 8, y, Navy, FontSize.Small);
            c.Text(DemoExpense[i].Memo, x0 + 70, y, Black, FontSize.Small);
            var s = DemoExpense[i].Amount.ToString("N0");
            c.Text(s, x0 + 286 - PixelCanvas.Measure(s, FontSize.Small), y, Black, FontSize.Small);
            c.Fill(x0 + 4, y + 11, 292, 1, Silver);
        }
        if (lines >= DemoExpense.Length)
        {
            c.Text("合計", x0 + 180, y0 + 82, Black);
            var tot = DemoTotal.ToString("N0") + " 円";
            c.Text(tot, x0 + 290 - PixelCanvas.Measure(tot), y0 + 82, Red);
        }
    }

    private static void S7Form(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        ExpenseForm(c, 10, 20, t, (int)(t / 0.8));
        if (t > 1.8)
        {
            c.Window(318, 40, 60, 50, Black, Yellow);
            c.TextCenter("Recalc", 348, 46, Yellow, FontSize.Small);
            c.TextCenter("ulate()", 348, 56, Yellow, FontSize.Small);
            Gear(c, 340, 68, t, 1, "5a");
        }
    }

    private static void S7Validate(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        c.Text("Submit → Validate(req)", 10, 20, Yellow);
        string[] checks = ["件名がある", "明細が 1 件以上", "費目が使える", "金額が 1 円以上", "発生日が未来でない", "登録番号の形 (警告)"];
        for (var i = 0; i < checks.Length; i++)
        {
            var y = 38 + i * 15;
            c.Text(checks[i], 24, y, White, FontSize.Small);
            if (t > 0.3 + i * 0.3) Check(c, 10, y + 1);
        }
        // T + 13 桁を 1 文字ずつ数える
        const string reg = "T1234567890123";
        var ok = BusinessSim.IsValidInvoiceRegNo(reg);
        var n = (int)(P(t, 2.2, 1.4) * reg.Length);
        for (var i = 0; i < reg.Length; i++)
        {
            var cx = 160 + i * 15;
            var done = i < n;
            c.Fill(cx, 104, 13, 14, done ? (i == 0 ? Orange : Green) : Slate);
            c.Rect(cx, 104, 13, 14, Black);
            c.TextCenter(reg[i].ToString(), cx + 7, 105, Black);
            if (done && i > 0) c.TextCenter(i.ToString(), cx + 7, 120, Silver, FontSize.Small);
        }
        if (n >= reg.Length) c.Label(ok ? "T ＋ 13 桁 → OK" : "形が違う", 160, 134, Black, ok ? Green : Red);
        c.Text("登録番号", 160, 92, White, FontSize.Small);
    }

    /// <summary>承認ルートマスタを金額帯ごとにまとめた表。該当する帯を光らせる。</summary>
    private static void RulesTable(PixelCanvas c, int x0, int y0, decimal amount, double reveal)
    {
        c.Fill(x0, y0, 360, 11, Slate);
        c.Text("金額帯 (m_approval_rule)", x0 + 4, y0 + 1, White, FontSize.Small);
        c.Text("StepNo 順の承認者", x0 + 150, y0 + 1, White, FontSize.Small);
        var groups = BusinessSim.ExpenseRules.GroupBy(r => r.RuleName).ToList();
        for (var i = 0; i < groups.Count; i++)
        {
            var g = groups[i].OrderBy(r => r.StepNo).ToList();
            var y = y0 + 14 + i * 13;
            var lit = reveal > 0 && amount >= g[0].Min && amount <= g[0].Max;
            if (lit) c.Fill(x0, y - 2, 360, 12, Forest);
            var col = lit ? White : reveal > 0 ? Slate : Silver;
            c.Text(g[0].RuleName, x0 + 4, y, col, FontSize.Small);
            c.Text(string.Join(" → ", g.Select(r => r.StepName.Replace("承認", "").Replace("確認", ""))), x0 + 150, y, col, FontSize.Small);
        }
    }
    private static void ApproverChain(PixelCanvas c, int y, decimal amount, double t)
    {
        var route = BusinessSim.Route(amount);
        c.Sprite("hero", 10, y, 1);
        c.Text("申請者", 4, y + 16, White, FontSize.Small);
        for (var i = 0; i < route.Count; i++)
        {
            var px = 70 + i * 78;
            c.Arrow(px - 40 + (i == 0 ? -10 : 0), y + 7, px - 4, y + 7, Silver);
            c.Sprite("person", px, y + 2, 1, false, route[i].ApproverType switch
            {
                "DEPT_MANAGER" => null,
                "USER" => "18",
                _ => route[i].StepName.Contains("経理") ? "13" : "12",
            });
            c.Text(route[i].StepName, px - 8, y + 16, Yellow, FontSize.Small);
        }
    }

    private static void S7Route(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Label("WHERE @Amount >= MinAmount AND @Amount <= MaxAmount ORDER BY StepNo", 8, 18, Green, Black);
        c.Label($"@Amount = {DemoTotal:N0}", 8, 31, Black, Yellow);
        RulesTable(c, 12, 46, DemoTotal, P(t, 0.8, 0.1));
        if (t > 1.6) ApproverChain(c, 106, DemoTotal, t);
    }

    private static void S7Slider(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        decimal[] amounts = [40_600m, 120_000m, 350_000m];
        var idx = (int)(t / 2.2) % amounts.Length;
        var amount = amounts[idx];
        // スライダー (0〜50 万円)
        c.Text("金額", 8, 20, White, FontSize.Small);
        c.Fill(40, 24, 300, 3, Slate);
        foreach (var mark in new[] { 50_000m, 300_000m })
        {
            var mx = 40 + (int)(300 * (double)(mark / 500_000m));
            c.Fill(mx, 20, 1, 10, Orange);
            c.Text($"{mark / 10_000m:0}万", mx - 8, 31, Orange, FontSize.Small);
        }
        var kx = 40 + (int)(300 * (double)(Math.Min(amount, 500_000m) / 500_000m));
        c.Fill(kx - 3, 19, 7, 13, Yellow);
        c.Rect(kx - 3, 19, 7, 13, Black);
        c.Label($"{amount:N0} 円", 300, 42, Black, Yellow);
        RulesTable(c, 12, 52, amount, 1);
        ApproverChain(c, 106, amount, t);
    }

    private static void S7Tx(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black, 16);
        var k = Loop(t, 8);
        var fail = k >= 4;
        var kk = fail ? k - 4 : k;
        string[] ops =
        [
            "DELETE / INSERT  t_approval_task  (2 段)",
            "UPDATE  t_expense_request  (申請中)",
            "INSERT  承認履歴 (提出)",
            "INSERT  監査ログ (EXPENSE_SUBMITTED)",
        ];
        c.Window(10, 20, 270, 118, Black, fail ? Red : Green);
        c.Text("BEGIN TRANSACTION", 18, 26, Yellow, FontSize.Small);
        var shown = (int)(kk / 0.6);
        var failAt = 2;
        for (var i = 0; i < ops.Length && i < shown; i++)
        {
            var y = 42 + i * 16;
            if (fail && i == failAt)
            {
                c.Text(ops[i], 24, y, Red, FontSize.Small);
                Cross(c, 12, y, 6);
                break;
            }
            var gone = fail && kk > failAt * 0.6 + 1.0;
            c.Text(ops[i], 24, y, gone ? Slate : White, FontSize.Small);
            if (gone) c.Line(22, y + 4, 24 + PixelCanvas.Measure(ops[i], FontSize.Small), y + 4, Red);
            else Check(c, 10, y);
        }
        if (!fail && kk > ops.Length * 0.6 + 0.2) c.Label("COMMIT → 全部まとめて確定", 18, 120, Black, Green);
        if (fail && kk > failAt * 0.6 + 1.0) c.Label("ROLLBACK → 全部なかったことに", 18, 120, Black, Red);

        c.Sprite("db", 310, 50, 3);
        c.TextCenter(fail ? "変化なし" : "確定", 331, 104, fail ? Silver : Green, FontSize.Small);
        c.Text(fail ? "失敗した場合" : "成功した場合", 290, 24, fail ? Red : Green, FontSize.Small);
    }

    private static void S7Sql(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        // 悪い例
        c.Window(6, 20, 184, 88, Black, Red);
        c.Text("文字列をつなぐ (使わない)", 14, 26, Red, FontSize.Small);
        c.Text("sql = \"... WHERE Name = '\"", 14, 42, Silver, FontSize.Small);
        c.Text("    + input + \"'\";", 14, 52, Silver, FontSize.Small);
        c.Text("input = x'; DROP TABLE m_user;--", 14, 70, Orange, FontSize.Small);
        if (Blink(t, 1.5)) c.Text("→ 命令として実行されてしまう", 14, 86, Red, FontSize.Small);
        Cross(c, 170, 24, 8);

        // 良い例
        c.Window(194, 20, 184, 88, Black, Green);
        c.Text("パラメータで渡す (本システム)", 202, 26, Green, FontSize.Small);
        c.Text("... AND @Amount >= MinAmount", 202, 42, Silver, FontSize.Small);
        c.Text("(\"@Amount\", amount)", 202, 52, Silver, FontSize.Small);
        c.Text("値は値のまま DB に届く", 202, 86, Green, FontSize.Small);
        Check(c, 364, 26);

        // 値が別の箱で運ばれる
        var p = Loop(t, 2.5) / 2.5;
        var bx = L(204, 300, p);
        c.Sprite("box", bx, 64, 1);
        c.Text("@Amount = 40600", bx - 4, 75, Yellow, FontSize.Small);
        c.Text("Database.CreateCommand: cmd.Parameters.AddWithValue(name, value)", 6, 120, Silver, FontSize.Small);
    }

    private static void S7Approve(PixelCanvas c, double t, ArtContext x)
    {
        Town(c, t);
        var route = BusinessSim.Route(DemoTotal);
        int[] desks = [24, 140, 226];
        string[] names = ["申請者", route[0].StepName, route.Count > 1 ? route[1].StepName : ""];
        for (var i = 0; i < desks.Length; i++)
        {
            c.Fill(desks[i], 112, 50, 6, Brown);
            c.Fill(desks[i] + 4, 118, 3, 8, Brown);
            c.Fill(desks[i] + 43, 118, 3, 8, Brown);
            if (i == 0) Hero(c, desks[i] + 14, 84, t);
            else c.Sprite("person", desks[i] + 18, 88, 2, false, i == 2 ? "13" : null);
            c.LabelCenter(names[i], desks[i] + 25, 130, Black, White);
        }
        // 書類が机を渡っていく
        var k = Loop(t, 6);
        var leg = Math.Min(2, (int)(k / 2));
        var p = P(k - leg * 2, 0, 1.2);
        var fx = leg < 2 ? L(desks[leg] + 20, desks[leg + 1] + 20, Ease(p)) : desks[2] + 20;
        c.Sprite("file", fx, 100 - (int)(Math.Sin(p * Math.PI) * 16), 1);
        for (var i = 1; i <= 2; i++)
            if (k > i * 2 + 0.2 && (leg >= i || k > 4.2)) c.Sprite("stamp", desks[i] + 30, 102, 1);
        if (k > 5) c.LabelCenter("承認済み", 192, 40, Black, Green, FontSize.Normal);
    }
}
