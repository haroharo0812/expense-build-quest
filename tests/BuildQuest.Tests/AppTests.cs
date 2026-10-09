using BuildQuest.App;
using BuildQuest.App.Art;
using BuildQuest.App.Engine;
using BuildQuest.App.Scenes;
using BuildQuest.Core.Content;
using BuildQuest.Core.Facts;
using BuildQuest.Core.Game;

namespace BuildQuest.Tests;

/// <summary>テスト用のゲーム (音なし・保存なし)。</summary>
internal static class TestGame
{
    public static Game Create(GameProgress? progress = null) =>
        new(ProjectFacts.Snapshot, progress ?? new GameProgress(), Path.Combine(Path.GetTempPath(), "bq_never_saved.json"), headless: true);

    public static GameProgress AllCleared()
    {
        var p = new GameProgress();
        foreach (var s in StageCatalog.All) p.Record(s.No, 300, 2);
        return p;
    }
}

public static class TextLayoutTests
{
    [Test]
    public static void 文字幅は全角と半角で倍違う()
    {
        Assert.Equal(18, PixelCanvas.Measure("ABC"));
        Assert.Equal(24, PixelCanvas.Measure("あい"));
        Assert.Equal(15, PixelCanvas.Measure("ABC", FontSize.Small));
        Assert.Equal(6, PixelCanvas.Measure("ｱ"));
        Assert.True(PixelCanvas.IsHalfWidth('ﾟ'));
        Assert.False(PixelCanvas.IsHalfWidth('漢'));
    }

    [Test]
    public static void 句読点は行頭に来ない()
    {
        var lines = PixelCanvas.Wrap("あいうえおかきくけこ。さしす", 120);
        Assert.True(lines.All(l => !l.StartsWith('。')), string.Join("/", lines));
    }

    [Test]
    public static void 開き括弧は行末に残さない()
    {
        var lines = PixelCanvas.Wrap("あいうえおかきくけ（こさし）", 120);
        Assert.True(lines.All(l => !l.EndsWith('（')), string.Join("/", lines));
    }

    [Test]
    public static void 英単語は途中で切らない()
    {
        var lines = PixelCanvas.Wrap("あいうえお ExpenseAccounting", 120);
        Assert.True(lines.Any(l => l.Contains("ExpenseAccounting")), string.Join("/", lines));
    }

    [Test]
    public static void 長すぎる単語は文字で切る()
    {
        var lines = PixelCanvas.Wrap(new string('x', 50), 60);
        Assert.Equal(5, lines.Count);
        Assert.True(lines.All(l => PixelCanvas.Measure(l) <= 60));
    }

    [Test]
    public static void 省略記号で幅に収める()
    {
        var s = PixelCanvas.Ellipsis("Microsoft.Extensions.DependencyInjection.Abstractions", 100, FontSize.Small);
        Assert.True(s.EndsWith('…'));
        Assert.True(PixelCanvas.Measure(s, FontSize.Small) <= 100);
        Assert.Equal("abc", PixelCanvas.Ellipsis("abc", 100, FontSize.Small));
    }

    [Test]
    public static void すべての台詞が会話窓3行に収まる()
    {
        using var game = TestGame.Create();
        foreach (var s in StageCatalog.All)
            foreach (var b in s.Beats)
            {
                var text = game.Facts.Fill(b.Text, game.Measured);
                var n = PixelCanvas.Wrap(text, Ui.DialogTextWidth).Count;
                Assert.True(n <= Ui.DialogMaxLines, $"STAGE {s.No} {b.Scene}: {n} 行 「{text}」");
            }
    }

    [Test]
    public static void 実フォルダの数字でも台詞が3行に収まる()
    {
        var f = ProjectScanner.LoadOrSnapshot();
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
        {
            var text = f.Fill(b.Text, new Dictionary<string, string> { ["pbkdf2ms"] = "1,234" });
            Assert.True(PixelCanvas.Wrap(text, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, text);
        }
    }

    [Test]
    public static void クイズの文が枠に収まる()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(PixelCanvas.Wrap(q.Question, 320).Count <= 2, q.Question);
            Assert.True(q.Choices.All(c => PixelCanvas.Measure(c) <= 300), q.Question);
            Assert.True(PixelCanvas.Wrap("せいかい!  " + q.Explanation, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, q.Explanation);
        }
    }

    [Test]
    public static void 用語の説明が図鑑の枠に収まる()
    {
        foreach (var t in StageCatalog.All.SelectMany(s => s.Terms))
        {
            var wl = PixelCanvas.Wrap(t.Word, 184).Count;
            Assert.True(wl <= 2, t.Word);
            Assert.True(PixelCanvas.Wrap(t.Description, 184).Count <= 9 - wl, t.Word);
        }
    }

    [Test]
    public static void ステージ名とゴールがマップの枠に収まる()
    {
        foreach (var s in StageCatalog.All)
        {
            Assert.True(PixelCanvas.Measure(s.Goal) <= 350, s.Goal);
            Assert.True(PixelCanvas.Measure($"STAGE {s.No}  {s.Title}") <= 300, s.Title);
        }
    }
}

public static class ArtTests
{
    [Test]
    public static void 台本の場面はすべて描画関数がある()
    {
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            Assert.True(StageArt.Has(b.Scene), $"描画関数がない: {b.Scene}");
    }

    [Test]
    public static void 描画関数はすべて台本で使われている()
    {
        var used = StageCatalog.All.SelectMany(s => s.Beats).Select(b => b.Scene).ToHashSet();
        foreach (var name in StageArt.SceneNames) Assert.True(used.Contains(name), $"使われていない場面: {name}");
    }

    [Test]
    public static void すべての場面をいろいろな時刻で描いても例外にならず絵が出る()
    {
        using var game = TestGame.Create();
        using var c = new PixelCanvas();
        var ctx = new ArtContext(game.Facts, game.DemoSalt, game.DemoKey, game.Measured);
        foreach (var name in StageArt.SceneNames)
            foreach (var t in new[] { 0.0, 0.33, 1.7, 3.3, 6.1, 13.9 })
            {
                c.Clear(0);
                StageArt.Draw(name, c, t, ctx);
                var colors = new HashSet<int>();
                for (var y = StageArt.Top; y < StageArt.Bottom; y += 7)
                    for (var x = 0; x < PixelCanvas.W; x += 7)
                        colors.Add(c.Buffer.GetPixel(x, y).ToArgb());
                Assert.True(colors.Count >= 3, $"{name} t={t} がほぼ無地");
            }
    }

    [Test]
    public static void 実フォルダの事実でも描ける()
    {
        var facts = ProjectScanner.LoadOrSnapshot();
        using var c = new PixelCanvas();
        var ctx = new ArtContext(facts, new byte[16], new byte[32], new Dictionary<string, string>());
        foreach (var name in StageArt.SceneNames) StageArt.Draw(name, c, 4.0, ctx);
    }

    [Test]
    public static void 場面は会話窓の領域に描かない()
    {
        using var game = TestGame.Create();
        using var c = new PixelCanvas();
        var ctx = new ArtContext(game.Facts, game.DemoSalt, game.DemoKey, game.Measured);
        foreach (var name in StageArt.SceneNames)
            foreach (var t in new[] { 1.0, 4.5 })
            {
                c.Clear(0);
                StageArt.Draw(name, c, t, ctx);
                for (var y = StageArt.Bottom + 4; y < PixelCanvas.H; y += 3)
                    for (var x = 0; x < PixelCanvas.W; x += 3)
                        Assert.Equal(System.Drawing.Color.Black.ToArgb(), c.Buffer.GetPixel(x, y).ToArgb(), $"{name} t={t} が ({x},{y}) に描いている");
            }
    }

    [Test]
    public static void デモの経費は合計40600円()
    {
        Assert.Equal(40_600m, StageArt.DemoTotal);
        Assert.Equal(4, StageArt.DemoJournal.Count);
    }

    [Test]
    public static void ビルドログはビルド順に出力行を並べる()
    {
        var log = StageArt.BuildLog(ProjectFacts.Snapshot);
        var outputs = log.Where(l => l.Text.Contains(" -> ")).Select(l => l.Text).ToList();
        Assert.Equal(ProjectFacts.Snapshot.Projects.Count, outputs.Count);
        Assert.True(outputs[0].Contains("ExpenseAccounting.Core"));
        Assert.Equal("ビルドに成功しました。", log[^3].Text);
    }
}

public static class SceneTests
{
    [Test]
    public static void 台詞は1回目で全文表示し2回目で次のコマへ()
    {
        using var game = TestGame.Create();
        var s = new StageScene(game, StageCatalog.Get(1));
        game.Go(s, fade: false);
        s.Update(0.05);
        Assert.False(s.TextDone);
        s.Next();
        Assert.True(s.TextDone);
        Assert.Equal(0, s.BeatIndex);
        s.Next();
        Assert.Equal(1, s.BeatIndex);
        s.Prev();
        Assert.Equal(0, s.BeatIndex);
    }

    [Test]
    public static void 同じ場面が続くとアニメーションの時間を引き継ぐ()
    {
        using var game = TestGame.Create();
        var s = new StageScene(game, StageCatalog.Get(1));   // 1 コマ目と 2 コマ目はどちらも s1_town
        game.Go(s, fade: false);
        s.Update(2.0);
        s.CompleteText();
        s.Next();
        Assert.True(s.ArtTime >= 2.0, "時間がリセットされた");
        s.CompleteText();
        s.Next();   // s1_generate へ
        Assert.True(s.ArtTime < 0.01, "場面が変わったのに時間が続いている");
    }

    [Test]
    public static void 最後のコマの次はクイズ()
    {
        using var game = TestGame.Create();
        var st = StageCatalog.Get(2);
        var s = new StageScene(game, st, st.Beats.Count - 1);
        game.Go(s, fade: false);
        s.CompleteText();
        s.Next();
        Assert.True(game.Current is QuizScene);
    }

    [Test]
    public static void 自動再生で進む()
    {
        using var game = TestGame.Create();
        var s = new StageScene(game, StageCatalog.Get(3));
        game.Go(s, fade: false);
        s.Key(Keys.A);
        Assert.True(s.Auto);
        for (var i = 0; i < 100; i++) s.Update(0.1);
        Assert.True(s.BeatIndex >= 1);
    }

    [Test]
    public static void クイズは間違えても選び直せて結果に記録される()
    {
        using var game = TestGame.Create();
        var st = StageCatalog.Get(1);
        var q = new QuizScene(game, st);
        game.Go(q, fade: false);
        for (var i = 0; i < st.Quiz.Count; i++)
        {
            if (i == 0) q.Choose((q.CorrectShownIndex + 1) % 3);
            Assert.False(q.Answered);
            q.Choose(q.CorrectShownIndex);
            Assert.True(q.Answered);
            q.NextQuestion();
        }
        Assert.True(game.Current is ResultScene);
        Assert.Equal(50 + 150 + 150, ((ResultScene)game.Current).Score);
        Assert.True(game.Progress.Of(1).Cleared);
        Assert.Equal(2, game.Progress.Of(1).BestCorrect);
    }

    [Test]
    public static void 同じ選択肢を2回選んでも数えない()
    {
        using var game = TestGame.Create();
        var q = new QuizScene(game, StageCatalog.Get(4));
        game.Go(q, fade: false);
        var wrong = (q.CorrectShownIndex + 1) % 3;
        q.Choose(wrong);
        q.Choose(wrong);
        q.Choose(q.CorrectShownIndex);
        Assert.Equal(2, q.Tries[0]);
    }

    [Test]
    public static void 正解の位置は問題によって変わる()
    {
        using var game = TestGame.Create();
        var positions = new HashSet<int>();
        foreach (var st in StageCatalog.All)
        {
            var q = new QuizScene(game, st);
            positions.Add(q.CorrectShownIndex);
        }
        Assert.True(positions.Count >= 2, "正解がいつも同じ位置");
    }

    [Test]
    public static void 鍵のかかったステージには入れない()
    {
        using var game = TestGame.Create();
        var m = new MapScene(game, 3);
        game.Go(m, fade: false);
        m.Key(Keys.Enter);
        Assert.True(game.Current is MapScene);
        m.Key(Keys.Left);
        m.Key(Keys.Left);
        m.Key(Keys.Enter);
        Assert.True(game.Current is StageScene);
    }

    [Test]
    public static void マップは未クリアの最初のステージを選ぶ()
    {
        var p = new GameProgress();
        p.Record(1, 100, 1);
        p.Record(2, 100, 1);
        using var game = TestGame.Create(p);
        Assert.Equal(3, new MapScene(game).Selected);
        using var all = TestGame.Create(TestGame.AllCleared());
        Assert.Equal(8, new MapScene(all).Selected);
    }

    [Test]
    public static void タイトルのメニューから各画面へ()
    {
        using var game = TestGame.Create();
        var t = new TitleScene(game);
        game.Go(t, fade: false);
        t.Key(Keys.Down);
        t.Key(Keys.Enter);
        Assert.True(game.Current is GlossaryScene);
        game.Current.Key(Keys.Escape);
        Assert.True(game.Current is TitleScene);
        game.Current.Key(Keys.Enter);
        Assert.True(game.Current is MapScene);
    }

    [Test]
    public static void 終了を選ぶと終了要求が出る()
    {
        using var game = TestGame.Create();
        var exited = false;
        game.ExitRequested += () => exited = true;
        var t = new TitleScene(game);
        game.Go(t, fade: false);
        t.Key(Keys.Up);
        t.Key(Keys.Enter);
        Assert.True(exited);
    }

    [Test]
    public static void 図鑑はクリアしたステージだけ読める()
    {
        using var game = TestGame.Create();
        var g = new GlossaryScene(game, () => new TitleScene(game));
        g.Select(-5);
        g.Select(999);
        using var c = new PixelCanvas();
        g.Draw(c);
        game.Progress.Record(8, 100, 1);
        g.Draw(c);
    }

    [Test]
    public static void フェードは暗転してから切り替わる()
    {
        using var game = new Game(ProjectFacts.Snapshot, new GameProgress(), Path.Combine(Path.GetTempPath(), "bq_x.json"));
        game.Sfx.Muted = true;
        var next = new MapScene(game);
        game.Go(next);
        Assert.True(game.Fading);
        Assert.True(game.Current is TitleScene);
        for (var i = 0; i < 10; i++) game.Update(0.05);
        Assert.True(game.Current == next);
        for (var i = 0; i < 10; i++) game.Update(0.05);
        Assert.False(game.Fading);
    }

    [Test]
    public static void 本物のビルド画面は起動前でも描ける()
    {
        using var game = TestGame.Create();
        var r = new RealBuildScene(game);
        using var c = new PixelCanvas();
        r.Draw(c);
        Assert.True(r.ProjectPath is null || File.Exists(r.ProjectPath));
    }

    [Test]
    public static void 本物のビルドが成功しできたDLLのILを読める()
    {
        using var game = TestGame.Create();
        var r = new RealBuildScene(game);
        if (r.ProjectPath is null)
        {
            Console.WriteLine("       (題材フォルダなし: 省略)");
            return;
        }
        r.Start();
        var limit = DateTime.Now.AddMinutes(4);
        while ((r.Running || !r.Log.Any()) && DateTime.Now < limit)
        {
            Thread.Sleep(200);
            r.Update(0.2);
        }
        Assert.True(r.Succeeded, string.Join("\n", r.Log.TakeLast(8)));
        Assert.True(r.Log.Any(l => l.Contains("ExpenseAccounting.Core -> ")), "出力 DLL の行がない");
        Assert.True(r.Log.Any(l => l.Contains("ビルドに成功しました") || l.Contains("Build succeeded")), "成功の行が文字化けしている: " + string.Join(" / ", r.Log.TakeLast(4)));
        Assert.True(r.Il.Any(l => l.Contains("FixedTimeEquals")));
        Assert.False(r.Log.Any(l => l.Contains(Path.Combine("expense-accounting-system", "src", "ExpenseAccounting.Core", "bin"))), "題材フォルダに出力している");
    }

    [Test]
    public static void PBKDF2の所要時間を測って台詞に入れる()
    {
        using var game = TestGame.Create();
        Assert.True(int.Parse(game.Measured["pbkdf2ms"].Replace(",", "")) >= 1);
        Assert.Equal(32, game.DemoKey.Length);
        var text = game.Facts.Fill(StageCatalog.Get(6).Beats.First(b => b.Text.Contains("{pbkdf2ms}")).Text, game.Measured);
        Assert.True(text.Contains(game.Measured["pbkdf2ms"] + " ミリ秒"));
    }
}

public static class ShotTests
{
    [Test]
    public static void 効果音はWAVとして組み立てる()
    {
        var wav = Sfx.Wave([(440, 0.01)]);
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
        Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(wav, 8, 4));
        Assert.Equal(44 + 220, wav.Length);
    }

    [Test]
    public static void 自動撮影で全画面を保存する()
    {
        var dir = Path.Combine(Path.GetTempPath(), "bq_shots_" + Guid.NewGuid().ToString("N")[..8]);
        var n = Shots.Run(dir, ProjectFacts.Snapshot, 1);
        var beats = StageCatalog.All.Sum(s => s.Beats.Count);
        Assert.Equal(2 + beats + 7, n);
        Assert.Equal(n, Directory.GetFiles(dir, "*.png").Length);
        using (var img = System.Drawing.Image.FromFile(Directory.GetFiles(dir, "*.png")[0]))
            Assert.Equal(PixelCanvas.W, img.Width);
        Directory.Delete(dir, true);
    }
}
