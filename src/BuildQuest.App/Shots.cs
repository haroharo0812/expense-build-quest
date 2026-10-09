using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using BuildQuest.App.Engine;
using BuildQuest.App.Scenes;
using BuildQuest.Core.Content;
using BuildQuest.Core.Facts;
using BuildQuest.Core.Game;

namespace BuildQuest.App;

/// <summary>
/// 画面を自動で描いて PNG に保存する (--shots &lt;フォルダ&gt;)。窓は開かない。
/// 全ステージの全コマ + タイトル・マップ・クイズ・結果・図鑑・本物のビルド。
/// </summary>
public static class Shots
{
    public static void SaveScaled(Bitmap src, string path, int scale)
    {
        using var big = new Bitmap(src.Width * scale, src.Height * scale, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(big))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(src, 0, 0, big.Width, big.Height);
        }
        big.Save(path, ImageFormat.Png);
    }

    /// <summary>戻り値は保存した枚数。</summary>
    public static int Run(string dir, ProjectFacts facts, int scale = 2)
    {
        Directory.CreateDirectory(dir);
        var progress = new GameProgress();
        // 途中まで進めた状態のマップも撮る
        progress.Record(1, 450, 3);
        progress.Record(2, 350, 2);
        progress.Record(3, 300, 2);
        using var game = new Game(facts, progress, Path.Combine(dir, "progress.json"), headless: true);
        using var canvas = new PixelCanvas();
        var n = 0;

        void Shot(string name, Scene scene, double time = 1.0)
        {
            scene.Time = time;
            game.Go(scene, fade: false);
            game.Draw(canvas);
            SaveScaled(canvas.Buffer, Path.Combine(dir, name + ".png"), scale);
            n++;
        }

        Shot("00_title", new TitleScene(game));
        Shot("01_map", new MapScene(game, 4), 0.5);

        foreach (var stage in StageCatalog.All)
        {
            for (var b = 0; b < stage.Beats.Count; b++)
            {
                var s = new StageScene(game, stage, b) { ArtTime = 4.5 };
                s.CompleteText();
                Shot($"s{stage.No}_{b + 1:00}_{stage.Beats[b].Scene}", s, 4.5);
            }
        }

        var quiz = new QuizScene(game, StageCatalog.Get(3));
        Shot("90_quiz", quiz, 0.4);
        quiz.Choose((quiz.CorrectShownIndex + 1) % 3);
        Shot("91_quiz_wrong", quiz, 0.6);
        quiz.Choose(quiz.CorrectShownIndex);
        quiz.Update(3);
        Shot("92_quiz_correct", quiz, 1.0);

        Shot("93_result", new ResultScene(game, StageCatalog.Get(3), [1, 1, 2]), 3.0);
        var glossary = new GlossaryScene(game, () => new TitleScene(game));
        glossary.Select(8);
        Shot("94_glossary", glossary);
        glossary.Select(30);
        Shot("95_glossary_locked", glossary);
        Shot("96_realbuild", new RealBuildScene(game));
        return n;
    }
}
