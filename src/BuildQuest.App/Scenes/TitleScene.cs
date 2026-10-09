using BuildQuest.App.Art;
using BuildQuest.App.Engine;
using BuildQuest.Core.Lang;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Scenes;

/// <summary>タイトル画面。</summary>
public sealed class TitleScene : Scene
{
    private static readonly string[] Items = ["ぼうけんを はじめる", "用語ずかん", "本物のビルドを見る", "おわる"];
    private int _cursor;

    public TitleScene(Game game) : base(game)
    {
    }

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Black);
        // 背景: ソースコードのトークンが流れ落ちる
        var lines = StageArt.VerifySource.Concat(StageArt.MainSource).ToList();
        for (var col = 0; col < 12; col++)
        {
            var ln = lines[col % lines.Count];
            var toks = MiniLexer.Significant(ln);
            var y = (int)((Time * (10 + col % 4 * 4) + col * 37) % 260) - 40;
            for (var i = 0; i < toks.Count && i < 6; i++)
                c.Text(toks[i].Text.Length > 12 ? toks[i].Text[..12] : toks[i].Text, 4 + col * 32, y - i * 11, i == 0 ? Forest : Navy, FontSize.Small);
        }

        c.Fill(0, 186, PixelCanvas.W, 30, Forest);
        c.Dither(0, 186, PixelCanvas.W, 4, Green, 2);

        var tw = PixelCanvas.Measure("ビルドクエスト") * 3;
        var bob = (int)(Math.Sin(Time * 2) * 2);
        c.BigText("ビルドクエスト", (PixelCanvas.W - tw) / 2, 14 + bob, Yellow, 3, Plum);
        c.TextCenter("～ ソースコードが動くまで ～", 192, 62, White, FontSize.Normal, true);

        c.Sprite("hero", 40, 132, 4);
        c.Sprite("hakase", 300, 124, 4, true);

        c.Window(118, 90, 148, 72, Navy, White);
        for (var i = 0; i < Items.Length; i++)
        {
            var y = 98 + i * 15;
            c.Text(Items[i], 140, y, i == _cursor ? Yellow : White);
            if (i == _cursor) Ui.Pointer(c, 128, y + 2, Time);
        }

        var f = Game.Facts;
        var src = f.IsLive
            ? $"題材: expense-accounting-system (実フォルダ {f.Projects.Count} プロジェクト / {f.TotalFiles:N0} ファイル)"
            : "題材: expense-accounting-system (同梱の控え)";
        c.TextCenter(src, 192, 192, White, FontSize.Small, true);
        c.TextCenter($"F1 操作説明   M 音 {(Game.Progress.Muted ? "OFF" : "ON")}   総得点 {Game.Progress.TotalScore:N0}", 192, 204, Silver, FontSize.Small, true);
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Up:
                _cursor = (_cursor + Items.Length - 1) % Items.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                _cursor = (_cursor + 1) % Items.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Enter:
            case Keys.Space:
            case Keys.Z:
                Choose();
                break;
            case Keys.Escape:
                Game.Exit();
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        for (var i = 0; i < Items.Length; i++)
        {
            var iy = 98 + i * 15;
            if (x >= 124 && x <= 262 && y >= iy - 2 && y < iy + 13)
            {
                _cursor = i;
                Choose();
                return;
            }
        }
    }

    private void Choose()
    {
        Game.Sfx.Play(Sound.Confirm);
        switch (_cursor)
        {
            case 0:
                Game.Go(new MapScene(Game));
                break;
            case 1:
                Game.Go(new GlossaryScene(Game, () => new TitleScene(Game)));
                break;
            case 2:
                Game.Go(new RealBuildScene(Game));
                break;
            default:
                Game.Exit();
                break;
        }
    }
}
