using System.Security.Cryptography;
using System.Text;
using BuildQuest.Core.Content;
using BuildQuest.Core.Facts;
using BuildQuest.Core.Game;
using BuildQuest.Core.Lang;
using BuildQuest.Core.Pixel;
using BuildQuest.Core.Sim;

namespace BuildQuest.Tests;

/// <summary>台本 (ステージ・クイズ・用語) の整合。</summary>
public static class CatalogTests
{
    [Test]
    public static void ステージは1から8まで連番()
    {
        Assert.Equal(8, StageCatalog.All.Count);
        for (var i = 0; i < 8; i++) Assert.Equal(i + 1, StageCatalog.All[i].No);
    }

    [Test]
    public static void フェーズはソース生成からビルドを経て動作へ進む()
    {
        var phases = StageCatalog.All.Select(s => (int)s.Phase).ToList();
        for (var i = 1; i < phases.Count; i++) Assert.True(phases[i] >= phases[i - 1], $"STAGE {i + 1} のフェーズが戻っています");
        Assert.Equal(Phase.Source, StageCatalog.Get(1).Phase);
        Assert.Equal(Phase.Run, StageCatalog.Get(8).Phase);
    }

    [Test]
    public static void 各ステージに5コマ以上とクイズ3問と用語がある()
    {
        foreach (var s in StageCatalog.All)
        {
            Assert.True(s.Beats.Count >= 5, $"STAGE {s.No} のコマが少ない");
            Assert.Equal(3, s.Quiz.Count);
            Assert.True(s.Terms.Count >= 3, $"STAGE {s.No} の用語が少ない");
            Assert.True(s.Terms.All(t => t.Stage == s.No), $"STAGE {s.No} の用語のステージ番号が違う");
        }
    }

    [Test]
    public static void クイズの正解番号が範囲内で選択肢は重複しない()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(q.Answer >= 0 && q.Answer < q.Choices.Length, q.Question);
            Assert.Equal(q.Choices.Length, q.Choices.Distinct().Count());
            Assert.True(q.Explanation.Length > 10, q.Question);
        }
    }

    [Test]
    public static void 用語は重複しない()
    {
        var words = StageCatalog.All.SelectMany(s => s.Terms).Select(t => t.Word).ToList();
        Assert.Equal(words.Count, words.Distinct().Count());
    }

    [Test]
    public static void 台詞の差し込みはすべて解決される()
    {
        var extra = new Dictionary<string, string> { ["pbkdf2ms"] = "20" };
        foreach (var facts in new[] { ProjectFacts.Snapshot, ProjectScanner.LoadOrSnapshot() })
            foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            {
                var text = facts.Fill(b.Text, extra);
                Assert.False(text.Contains('{') || text.Contains('}'), $"未解決の差し込み: {text}");
            }
    }

    [Test]
    public static void 台詞の話し手は決まった顔ぶれ()
    {
        string[] speakers = ["ハカセ", "MSBuild", "Roslyn", "CLR", "JIT", "SQL Server"];
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            Assert.True(speakers.Contains(b.Speaker), $"知らない話し手: {b.Speaker}");
    }
}

public static class FactsTests
{
    [Test]
    public static void 控えに7プロジェクトと実データがそろっている()
    {
        var f = ProjectFacts.Snapshot;
        Assert.False(f.IsLive);
        Assert.Equal(7, f.Projects.Count);
        Assert.True(f.TotalFiles > 300);
        Assert.True(f.TotalLines > 100_000);
        Assert.True(f.Tables > 100);
        Assert.True(f.SampleSource.Any(l => l.Contains("Iterations = 100_000")));
        Assert.True(f.SampleIl.Any(l => l.Contains("FixedTimeEquals")));
        Assert.True(f.PackageClosure.Contains("Microsoft.Data.SqlClient/7.0.2"));
        Assert.True(f.AppOutputFiles.Contains("ExpenseAccounting.App.exe"));
    }

    [Test]
    public static void ビルド順は参照される側が先()
    {
        var order = ProjectFacts.Snapshot.BuildOrder().Select(p => p.Name).ToList();
        Assert.Equal("ExpenseAccounting.Core", order[0]);
        foreach (var p in ProjectFacts.Snapshot.Projects)
            foreach (var r in p.References)
                Assert.True(order.IndexOf(r) < order.IndexOf(p.Name), $"{r} が {p.Name} より後");
    }

    [Test]
    public static void 循環参照があっても全プロジェクトを返す()
    {
        var f = new ProjectFacts
        {
            SourceRoot = "", IsLive = false,
            Projects = [new("A.X", "src", "Library", "", 1, 1, [], ["B.Y"]), new("B.Y", "src", "Library", "", 1, 1, [], ["A.X"])],
            Tables = 0, Views = 0, SqlFiles = 0, SampleSource = [], SampleIl = [], IlIsLive = false,
            AssetsPreview = [], PackageClosure = [], AppOutputFiles = [],
        };
        Assert.Equal(2, f.BuildOrder().Count);
    }

    [Test]
    public static void 短い名前と差し込み値()
    {
        var f = ProjectFacts.Snapshot;
        Assert.Equal("Core", f.Find("core")!.ShortName);
        Assert.Equal("Web.Tests", f.Find("Web.Tests")!.ShortName);
        var p = f.Placeholders();
        Assert.Equal(f.Projects.Count.ToString(), p["projects"]);
        Assert.Equal(f.PackageClosure.Count.ToString(), p["closure"]);
        Assert.Equal("ソース 7 個", f.Fill("ソース {projects} 個"));
    }

    [Test]
    public static void 実フォルダがあれば読み取れる()
    {
        var root = ProjectScanner.Locate();
        if (root is null)
        {
            Console.WriteLine("       (題材フォルダなし: 省略)");
            return;
        }
        var f = ProjectScanner.Scan(root);
        Assert.True(f.IsLive);
        Assert.Equal(7, f.Projects.Count);
        Assert.Equal("WinExe", f.Find("App")!.OutputType);
        Assert.Equal("Exe", f.Find("Web")!.OutputType);
        Assert.True(f.Find("Core")!.Packages.Any(p => p.StartsWith("Microsoft.Data.SqlClient")));
        Assert.True(f.SampleSource.Last().Trim() == "}", "サンプルは Create メソッドの閉じ括弧まで");
        Assert.True(f.Tables >= 100);
    }

    [Test]
    public static void 実DLLのILに暗黙変換が含まれる()
    {
        var f = ProjectScanner.LoadOrSnapshot();
        Assert.True(f.SampleIl.Count(l => l.Contains("ReadOnlySpan<byte>::op_Implicit")) == 2);
        Assert.True(f.SampleIl.Last().EndsWith("ret"));
    }

    [Test]
    public static void 題材が無い場所では控えを返す()
    {
        var dir = Directory.CreateTempSubdirectory("bq_").FullName;
        Assert.False(ProjectScanner.IsRoot(dir));
        Assert.False(ProjectScanner.LoadOrSnapshot(dir).IsLive);
        Directory.Delete(dir, true);
    }

    [Test]
    public static void 控えのCSharp書き出し()
    {
        Assert.Equal("\"a\\\\b\\\"c\\n\"", SnapshotWriter.Q("a\\b\"c\n"));
        var cs = SnapshotWriter.ToCSharp(ProjectFacts.Snapshot, new DateOnly(2026, 10, 9));
        Assert.True(cs.Contains("internal static class SnapshotData"));
        Assert.True(cs.Contains("2026-10-09"));
        Assert.True(cs.Contains("public const int Tables = " + ProjectFacts.Snapshot.Tables + ";"));
    }

    [Test]
    public static void assetsの利用者名を伏せる()
    {
        var dir = Directory.CreateTempSubdirectory("bq_").FullName;
        var path = Path.Combine(dir, "project.assets.json");
        var user = Environment.UserName;
        File.WriteAllText(path, "{\n  \"packageFolders\": { \"C:\\\\Users\\\\" + user + "\\\\.nuget\\\\packages\\\\\": {} },\n  \"libraries\": { \"A/1.0\": { \"type\": \"package\" }, \"B/1.0\": { \"type\": \"project\" } }\n}");
        var (preview, closure) = ProjectScanner.ReadAssets(path);
        Assert.False(preview.Any(l => l.Contains("\\\\" + user + "\\\\")), "利用者名が残っている");
        Assert.True(preview.Any(l => l.Contains("<you>")));
        Assert.Equal(1, closure.Count);
        Assert.Equal("A/1.0", closure[0]);
        Directory.Delete(dir, true);
    }
}

public static class IlReaderTests
{
    [Test]
    public static void 命令とオペランドを読める()
    {
        // ldarg.0 / ldc.i4 100000 / ldc.i4.s -1 / brfalse.s +1 / nop / ceq / ret
        byte[] il = [0x02, 0x20, 0xA0, 0x86, 0x01, 0x00, 0x1F, 0xFF, 0x2C, 0x01, 0x00, 0xFE, 0x01, 0x2A];
        var lines = IlReader.Decode(il, null);
        Assert.Equal("IL_0000: ldarg.0", lines[0]);
        Assert.Equal("IL_0001: ldc.i4 100000", lines[1]);
        Assert.Equal("IL_0006: ldc.i4.s -1", lines[2]);
        Assert.Equal("IL_0008: brfalse.s IL_000b", lines[3]);
        Assert.Equal("IL_000a: nop", lines[4]);
        Assert.Equal("IL_000b: ceq", lines[5]);
        Assert.Equal("IL_000d: ret", lines[6]);
    }

    [Test]
    public static void 自分自身のDLLからメソッドを逆アセンブルできる()
    {
        var dll = typeof(BusinessSim).Assembly.Location;
        var lines = IlReader.Disassemble(dll, "BuildQuest.Core.Sim.BusinessSim", "TaxIncluded");
        Assert.True(lines.Any(l => l.Contains("Math::Floor")), string.Join(" | ", lines));
        Assert.True(lines.Last().EndsWith("ret"));
    }

    [Test]
    public static void 無いメソッドは例外()
    {
        var dll = typeof(BusinessSim).Assembly.Location;
        Assert.Throws<InvalidOperationException>(() => IlReader.Disassemble(dll, "BuildQuest.Core.Sim.BusinessSim", "NoSuchMethod"));
    }
}

public static class LexerTests
{
    [Test]
    public static void 定数宣言をトークンに切る()
    {
        var toks = MiniLexer.Significant("public const int Iterations = 100_000;");
        Assert.Equal("public|const|int|Iterations|=|100_000|;", string.Join("|", toks.Select(t => t.Text)));
        Assert.Equal(TokenKind.Keyword, toks[0].Kind);
        Assert.Equal(TokenKind.Keyword, toks[2].Kind);
        Assert.Equal(TokenKind.Identifier, toks[3].Kind);
        Assert.Equal(TokenKind.Punctuation, toks[4].Kind);
        Assert.Equal(TokenKind.Number, toks[5].Kind);
    }

    [Test]
    public static void 文字列とコメントと複合記号()
    {
        var toks = MiniLexer.Significant("x => \"a\\\"b\" // メモ");
        Assert.Equal(TokenKind.Identifier, toks[0].Kind);
        Assert.Equal("=>", toks[1].Text);
        Assert.Equal(TokenKind.String, toks[2].Kind);
        Assert.Equal("\"a\\\"b\"", toks[2].Text);
        Assert.Equal(TokenKind.Comment, toks[3].Kind);
    }

    [Test]
    public static void 空白を含めると元の文字列に戻る()
    {
        const string line = "    if (expectedHash is null || salt is null) return false;";
        Assert.Equal(line, string.Concat(MiniLexer.Tokenize(line).Select(t => t.Text)));
    }

    [Test]
    public static void 補間文字列も文字列扱い()
    {
        var toks = MiniLexer.Significant("$\"{a}円\";");
        Assert.Equal(TokenKind.String, toks[0].Kind);
        Assert.Equal(";", toks[1].Text);
    }
}

public static class BusinessSimTests
{
    [Test]
    public static void 承認ルート_5万円未満は部門長と経理()
    {
        var r = BusinessSim.Route(40_600m);
        Assert.Equal("部門長承認,経理確認", string.Join(",", r.Select(x => x.StepName)));
        Assert.Equal(2, BusinessSim.Route(49_999.99m).Count);
    }

    [Test]
    public static void 承認ルート_5万円以上は役員が加わる()
    {
        Assert.Equal("部門長承認,経理確認,役員承認", string.Join(",", BusinessSim.Route(50_000m).Select(x => x.StepName)));
        Assert.Equal(3, BusinessSim.Route(299_999.99m).Count);
    }

    [Test]
    public static void 承認ルート_30万円以上は経理部長も加わる()
    {
        var r = BusinessSim.Route(300_000m);
        Assert.Equal(4, r.Count);
        Assert.Equal("経理部長承認", r[2].StepName);
        Assert.Equal("USER", r[2].ApproverType);
    }

    [Test]
    public static void 承認ルートは金額帯の切れ目がない()
    {
        foreach (var amount in new[] { 0m, 1m, 49_999.99m, 50_000m, 123_456m, 299_999.99m, 300_000m, 10_000_000m })
            Assert.True(BusinessSim.Route(amount).Count >= 2, $"{amount} のルートがない");
    }

    [Test]
    public static void 消費税は税込から割り戻して切捨て()
    {
        Assert.Equal(2_600m, BusinessSim.TaxIncluded(28_600m, 0.10m));
        Assert.Equal(1_090m, BusinessSim.TaxIncluded(12_000m, 0.10m));
        Assert.Equal(180m, BusinessSim.TaxIncluded(1_980m, 0.10m));
        Assert.Equal(74m, BusinessSim.TaxIncluded(1_000m, 0.08m));
    }

    [Test]
    public static void 経過措置の控除割合()
    {
        Assert.Equal((800m, 200m), BusinessSim.SplitDeduction(1_000m, 0.8m));
        Assert.Equal((0m, 1_000m), BusinessSim.SplitDeduction(1_000m, 0m));
    }

    [Test]
    public static void 立替精算の仕訳は貸借一致()
    {
        var j = BusinessSim.ReimburseJournal([("旅費交通費", 28_600m), ("旅費交通費", 12_000m)]);
        Assert.True(BusinessSim.IsBalanced(j));
        Assert.Equal(3_690m, j.Single(l => l.Account == "仮払消費税等").Amount);
        Assert.Equal(40_600m, j.Single(l => l.Side == "貸方").Amount);
        Assert.Equal(36_910m, j.Where(l => l.Account == "旅費交通費").Sum(l => l.Amount));
    }

    [Test]
    public static void 貸借が合わない仕訳を見分ける()
    {
        Assert.False(BusinessSim.IsBalanced([new("借方", "A", 100m), new("貸方", "B", 99m)]));
    }

    [Test]
    public static void インボイス登録番号の形()
    {
        Assert.True(BusinessSim.IsValidInvoiceRegNo("T1234567890123"));
        Assert.True(BusinessSim.IsValidInvoiceRegNo(" t1234567890123 "));
        Assert.False(BusinessSim.IsValidInvoiceRegNo("T123456789012"));
        Assert.False(BusinessSim.IsValidInvoiceRegNo("X1234567890123"));
        Assert.False(BusinessSim.IsValidInvoiceRegNo("T12345678901２3"));
        Assert.False(BusinessSim.IsValidInvoiceRegNo(null));
    }

    [Test]
    public static void 五回失敗で十五分ロック()
    {
        var now = new DateTime(2026, 10, 9, 9, 0, 0);
        Assert.Null(BusinessSim.LockUntil(4, now));
        Assert.Equal(now.AddMinutes(15), BusinessSim.LockUntil(5, now));
    }

    [Test]
    public static void PBKDF2は標準ライブラリと同じ結果で32バイト()
    {
        var salt = new byte[16];
        var k1 = BusinessSim.DeriveKey("pass", salt, 1000);
        var k2 = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes("pass"), salt, 1000, HashAlgorithmName.SHA256, 32);
        Assert.Equal(32, k1.Length);
        Assert.True(k1.SequenceEqual(k2));
        Assert.False(k1.SequenceEqual(BusinessSim.DeriveKey("Pass", salt, 1000)));
        Assert.Equal("0AFF", BusinessSim.Hex([0x0A, 0xFF]));
    }

    [Test]
    public static void 全銀ファイルは120桁で種別は1_2_8_9()
    {
        var recs = BusinessSim.ZenginSample(1, 40_600m);
        Assert.Equal(4, recs.Count);
        Assert.Equal("1289", string.Concat(recs.Select(r => r[0])));
        Assert.True(recs.All(r => r.Length == 120));
    }

    [Test]
    public static void 全銀ファイルはShiftJISでも120バイト()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var sjis = Encoding.GetEncoding(932);
        foreach (var r in BusinessSim.ZenginSample(1, 40_600m))
            Assert.Equal(120, sjis.GetByteCount(r));
    }

    [Test]
    public static void 全銀データレコードの項目位置()
    {
        Assert.Equal(120, BusinessSim.ZenginDataFields.Sum(f => f.Length));
        var data = BusinessSim.ZenginSample(1, 40_600m)[1];
        var start = BusinessSim.ZenginDataFields.TakeWhile(f => f.Name != "振込金額").Sum(f => f.Length);
        Assert.Equal("0000040600", data.Substring(start, 10));
        Assert.Equal("振込金額", BusinessSim.ZenginFieldAt(start));
        Assert.Equal("データ区分", BusinessSim.ZenginFieldAt(0));
        Assert.Equal('7', data[start + 10 + 1 + 10 + 10]);
        var trailer = BusinessSim.ZenginSample(3, 123_456m)[2];
        Assert.Equal("8000003000000123456", trailer[..19]);
    }
}

public static class ProgressTests
{
    [Test]
    public static void 採点は一発正解ほど高い()
    {
        Assert.Equal(450, GameProgress.Score([1, 1, 1]));
        Assert.Equal(150 + 50 + 0, GameProgress.Score([1, 2, 3]));
        Assert.Equal(0, GameProgress.Score([]));
    }

    [Test]
    public static void 星の数()
    {
        Assert.Equal(3, GameProgress.Stars(3, 3));
        Assert.Equal(2, GameProgress.Stars(2, 3));
        Assert.Equal(1, GameProgress.Stars(1, 3));
        Assert.Equal(0, GameProgress.Stars(0, 3));
    }

    [Test]
    public static void 前のステージをクリアすると開く()
    {
        var p = new GameProgress();
        Assert.True(p.IsUnlocked(1));
        Assert.False(p.IsUnlocked(2));
        p.Record(1, 300, 2);
        Assert.True(p.IsUnlocked(2));
        Assert.False(p.IsUnlocked(3));
    }

    [Test]
    public static void 最高点は下がらない()
    {
        var p = new GameProgress();
        p.Record(1, 450, 3);
        p.Record(1, 100, 1);
        Assert.Equal(450, p.Of(1).BestScore);
        Assert.Equal(3, p.Of(1).BestCorrect);
        Assert.Equal(450, p.TotalScore);
        Assert.Equal(1, p.ClearedCount);
    }

    [Test]
    public static void 保存して読み戻せる()
    {
        var dir = Directory.CreateTempSubdirectory("bq_").FullName;
        var path = Path.Combine(dir, "sub", "progress.json");
        var p = new GameProgress { Muted = true, TextSpeed = 70 };
        p.Record(2, 350, 2);
        p.Save(path);
        var q = GameProgress.Load(path);
        Assert.True(q.Muted);
        Assert.Equal(70, q.TextSpeed);
        Assert.Equal(350, q.Of(2).BestScore);
        Directory.Delete(dir, true);
    }

    [Test]
    public static void 壊れた保存データは最初から()
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, "{ これは JSON ではない");
        var p = GameProgress.Load(path);
        Assert.Equal(0, p.TotalScore);
        File.Delete(path);
        Assert.Equal(0, GameProgress.Load(path + ".none").ClearedCount);
    }
}

public static class SpriteTests
{
    [Test]
    public static void すべてのドット絵が読める()
    {
        Assert.True(SpriteBank.All.Count >= 18);
        foreach (var s in SpriteBank.All.Values)
        {
            Assert.True(s.Width > 0 && s.Height > 0, s.Name);
            Assert.True(s.Pixels.Any(p => p >= 0), $"{s.Name} が全部透明");
            Assert.True(s.Pixels.All(p => p is >= -1 and < 16), s.Name);
        }
    }

    [Test]
    public static void 行の長さがそろわないと例外()
    {
        Assert.Throws<ArgumentException>(() => new Sprite("bad", ["12", "123"]));
        Assert.Throws<ArgumentException>(() => new Sprite("empty", []));
    }

    [Test]
    public static void パレット番号の読み方()
    {
        Assert.Equal(0, Palette.IndexOf('0'));
        Assert.Equal(10, Palette.IndexOf('a'));
        Assert.Equal(15, Palette.IndexOf('F'));
        Assert.Equal(-1, Palette.IndexOf('.'));
        Assert.Equal(16, Palette.Argb.Length);
    }
}
