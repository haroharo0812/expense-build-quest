using System.Security.Cryptography;
using System.Text;

namespace BuildQuest.Core.Sim;

/// <summary>承認ルートマスタ (m_approval_rule) の経費精算分。db\02_master_seed.sql と同じ値。</summary>
public sealed record ApprovalRule(string RuleName, decimal Min, decimal Max, int StepNo, string StepName, string ApproverType);

/// <summary>
/// 動いている基幹システムの中で起きることを、画面に出せる大きさで再現する。
/// 値と式は expense-accounting-system の実装 (ApprovalRouteBuilder / TaxCalculator /
/// ExpenseJournalService / ZenginWriter / PasswordHasher / AuthService) に合わせてある。
/// </summary>
public static class BusinessSim
{
    public static readonly IReadOnlyList<ApprovalRule> ExpenseRules =
    [
        new("少額 (5万円未満)", 0m, 49_999.99m, 1, "部門長承認", "DEPT_MANAGER"),
        new("少額 (5万円未満)", 0m, 49_999.99m, 2, "経理確認", "ROLE"),
        new("中額 (5万〜30万円未満)", 50_000m, 299_999.99m, 1, "部門長承認", "DEPT_MANAGER"),
        new("中額 (5万〜30万円未満)", 50_000m, 299_999.99m, 2, "経理確認", "ROLE"),
        new("中額 (5万〜30万円未満)", 50_000m, 299_999.99m, 3, "役員承認", "ROLE"),
        new("高額 (30万円以上)", 300_000m, 999_999_999.99m, 1, "部門長承認", "DEPT_MANAGER"),
        new("高額 (30万円以上)", 300_000m, 999_999_999.99m, 2, "経理確認", "ROLE"),
        new("高額 (30万円以上)", 300_000m, 999_999_999.99m, 3, "経理部長承認", "USER"),
        new("高額 (30万円以上)", 300_000m, 999_999_999.99m, 4, "役員承認", "ROLE"),
    ];

    /// <summary>ApprovalRouteBuilder と同じ絞り込み: MinAmount ≦ 金額 ≦ MaxAmount を StepNo 順に。</summary>
    public static IReadOnlyList<ApprovalRule> Route(decimal amount) =>
        ExpenseRules.Where(r => amount >= r.Min && amount <= r.Max).OrderBy(r => r.StepNo).ToList();

    /// <summary>TaxCalculator と同じ: 税額 = 税込額 × 税率 ÷ (1 + 税率) を明細単位で切捨て。</summary>
    public static decimal TaxIncluded(decimal amount, decimal rate) =>
        Math.Floor(amount * rate / (1 + rate));

    /// <summary>インボイスが無い仕入れの経過措置: 控除できない部分は費用に算入する。</summary>
    public static (decimal Deductible, decimal NonDeductible) SplitDeduction(decimal tax, decimal transitionRate)
    {
        var deductible = Math.Floor(tax * transitionRate);
        return (deductible, tax - deductible);
    }

    public sealed record JournalLine(string Side, string Account, decimal Amount);

    /// <summary>立替精算 (REIMBURSE) の仕訳: 借) 費用 + 仮払消費税等 / 貸) 未払金 (従業員)。</summary>
    public static IReadOnlyList<JournalLine> ReimburseJournal(IEnumerable<(string Account, decimal Amount)> lines, decimal rate = 0.10m)
    {
        var result = new List<JournalLine>();
        decimal taxTotal = 0, total = 0;
        foreach (var (account, amount) in lines)
        {
            var tax = TaxIncluded(amount, rate);
            result.Add(new("借方", account, amount - tax));
            taxTotal += tax;
            total += amount;
        }
        if (taxTotal > 0) result.Add(new("借方", "仮払消費税等", taxTotal));
        result.Add(new("貸方", "未払金 (従業員)", total));
        return result;
    }

    public static bool IsBalanced(IEnumerable<JournalLine> lines)
    {
        var list = lines.ToList();
        return list.Where(l => l.Side == "借方").Sum(l => l.Amount) == list.Where(l => l.Side == "貸方").Sum(l => l.Amount);
    }

    /// <summary>適格請求書発行事業者の登録番号: T + 13 桁の数字。</summary>
    public static bool IsValidInvoiceRegNo(string? no)
    {
        if (string.IsNullOrWhiteSpace(no)) return false;
        var s = no.Trim();
        return s.Length == 14 && (s[0] == 'T' || s[0] == 't') && s.Skip(1).All(char.IsAsciiDigit);
    }

    /// <summary>AuthService: 5 回失敗で 15 分ロック。</summary>
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    public static DateTime? LockUntil(int failedCount, DateTime now) =>
        failedCount >= MaxFailedAttempts ? now.Add(LockDuration) : null;

    /// <summary>PasswordHasher と同じ条件 (PBKDF2-HMAC-SHA256 / 16 バイトのソルト / 32 バイト)。</summary>
    public const int Pbkdf2Iterations = 100_000;

    public static byte[] DeriveKey(string password, byte[] salt, int iterations = Pbkdf2Iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, 32);

    /// <summary>このPCで 10 万回の PBKDF2 に何ミリ秒かかるかを実測する。</summary>
    public static (byte[] Key, double Milliseconds) MeasurePbkdf2(string password, byte[] salt)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var key = DeriveKey(password, salt);
        sw.Stop();
        return (key, sw.Elapsed.TotalMilliseconds);
    }

    public static string Hex(IEnumerable<byte> bytes) => string.Concat(bytes.Select(b => b.ToString("X2")));

    /// <summary>データレコード (2) の項目と桁数。ZenginWriter.BuildData と同じ並び (合計 120)。</summary>
    public static readonly IReadOnlyList<(string Name, int Length)> ZenginDataFields =
    [
        ("データ区分", 1), ("被仕向銀行番号", 4), ("被仕向銀行名", 15), ("被仕向支店番号", 3), ("被仕向支店名", 15),
        ("手形交換所番号", 4), ("預金種目", 1), ("口座番号", 7), ("受取人名", 30), ("振込金額", 10), ("新規コード", 1),
        ("顧客コード1", 10), ("顧客コード2", 10), ("振込指定区分", 1), ("識別表示", 1), ("ダミー", 7),
    ];

    /// <summary>データレコードで、桁 (0 始まり) がどの項目かを返す。</summary>
    public static string ZenginFieldAt(int column)
    {
        var pos = 0;
        foreach (var (name, len) in ZenginDataFields)
        {
            if (column < pos + len) return name;
            pos += len;
        }
        return "";
    }

    /// <summary>
    /// 全銀協 総合振込の 1 ファイル分 (1=ヘッダー / 2=データ / 8=トレーラー / 9=エンド)。
    /// 項目の並びと桁数は ZenginWriter と同じ。カナは半角 (濁点も 1 桁) で組む。
    /// </summary>
    public static IReadOnlyList<string> ZenginSample(int count, decimal total)
    {
        static string Fit(string s) => s.Length >= 120 ? s[..120] : s.PadRight(120);
        static string Num(string v, int len) => v.PadLeft(len, '0')[^len..];
        static string Kana(string v, int len) => v.Length >= len ? v[..len] : v.PadRight(len);
        var amount = ((long)total).ToString();
        return
        [
            Fit("1" + "21" + "0" + Num("123456789", 10) + Kana("ｻﾝﾌﾟﾙｸｳﾁﾖｳｾﾂﾋﾞ(ｶ", 40) + "1031"
                + Num("9999", 4) + Kana("ｻﾝﾌﾟﾙｷﾞﾝｺｳ", 15) + Num("1", 3) + Kana("ﾎﾝﾃﾝ", 15) + "1" + Num("1234567", 7) + new string(' ', 17)),
            Fit("2" + Num("9998", 4) + Kana("ﾃｽﾄｷﾞﾝｺｳ", 15) + Num("123", 3) + Kana("ｼﾝｼﾞﾕｸ", 15) + new string(' ', 4) + "1"
                + Num("7654321", 7) + Kana("ﾔﾏﾀﾞ ﾀﾛｳ", 30) + Num(amount, 10) + "0" + Kana("", 10) + Kana("", 10) + "7" + " " + new string(' ', 7)),
            Fit("8" + Num(count.ToString(), 6) + Num(amount, 12) + new string(' ', 101)),
            Fit("9" + new string(' ', 119)),
        ];
    }
}