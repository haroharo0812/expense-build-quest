using BuildQuest.App.Engine;
using BuildQuest.Core.Content;
using BuildQuest.Core.Game;
using static BuildQuest.Core.Pixel.Palette;

namespace BuildQuest.App.Scenes;

/// <summary>ステージを選ぶワールドマップ。ソースの森 → 工場 → 動作の町 へと道が続く。</summary>
public sealed class MapScene : Scene
{
    public static readonly (int X, int Y)[] Nodes =
    [
        (36, 118), (84, 84), (132, 114), (180, 80), (226, 112), (268, 78), (312, 108), (352, 66),
    ];

    private int _selected;
    private int _from;
    private double _walk = 1;

    public MapScene(Game game, int? select = null) : base(game)
    {
        var firstOpen = StageCatalog.All.FirstOrDefault(s => !game.Progress.Of(s.No).Cleared)?.No ?? 8;
        _selected = Math.Clamp((select ?? firstOpen) - 1, 0, Nodes.Length - 1);
        _from = _selected;
    }

    public int Selected => _selected + 1;

    public override void Update(double dt)
    {
        base.Update(dt);
        _walk = Math.Min(1, _walk + dt * 3.5);
    }

    public override void Draw(PixelCanvas c)
    {
        var p = Game.Progress;
        c.Clear(Navy);
        // 3 つの地方: ソース生成 (森) / ビルド (工場) / 動作 (町)
        c.Fill(0, 14, 62, 136, Forest);
        c.Fill(62, 14, 152, 136, Brown);
        c.Dither(62, 14, 152, 136, Slate, 2);
        c.Fill(214, 14, 170, 136, Navy);
        c.Dither(214, 14, 170, 136, Sky, 1);
        foreach (var (x, y) in new[] { (4, 24), (22, 40), (6, 70), (40, 30) }) c.Sprite("tree", x, y, 1);
        c.Sprite("gear", 110, 30, 2, (int)(Time * 3) % 2 == 0, "56");
        c.Sprite("gear", 150, 120, 2, (int)(Time * 3) % 2 == 1, "59");
        c.Sprite("box", 196, 28, 1);
        c.Sprite("house", 236, 24, 1);
        c.Sprite("db", 300, 20, 1);
        c.Sprite("bank", 356, 116, 1);
        c.Text("ソース生成", 4, 136, Green, FontSize.Small);
        c.Text("ビルド", 120, 136, Orange, FontSize.Small);
        c.Text("動作", 300, 136, Sky, FontSize.Small);

        // 道
        for (var i = 0; i + 1 < Nodes.Length; i++)
            c.Line(Nodes[i].X, Nodes[i].Y, Nodes[i + 1].X, Nodes[i + 1].Y, Peach, 3, (int)(Time * 6));

        foreach (var s in StageCatalog.All)
        {
            var (x, y) = Nodes[s.No - 1];
            var rec = p.Of(s.No);
            if (!p.IsUnlocked(s.No))
            {
                c.Circle(x, y, 7, Slate, true);
                c.Sprite("lock", x - 4, y - 5, 1, false, "a6965");
                continue;
            }
            c.Circle(x, y, 8, Black, true);
            c.Circle(x, y, 7, rec.Cleared ? Yellow : Ui.PhaseColor(s.Phase), true);
            c.TextCenter(s.No.ToString(), x + 1, y - 5, Black);
            if (rec.Cleared) Ui.Stars(c, x - 13, y + 10, GameProgress.Stars(rec.BestCorrect, s.Quiz.Count));
        }

        // 主人公
        var a = Nodes[_from];
        var b = Nodes[_selected];
        var hx = a.X + (int)((b.X - a.X) * _walk);
        var hy = a.Y + (int)((b.Y - a.Y) * _walk);
        c.Sprite(_walk < 1 && (int)(Time * 8) % 2 == 0 ? "hero2" : "hero", hx - 10, hy - 34 + (int)(Math.Sin(Time * 4) * 1.5), 2, b.X < a.X);

        var st = StageCatalog.Get(Selected);
        var r = p.Of(Selected);
        Ui.Hud(c, "ワールドマップ", $"総得点 {p.TotalScore:N0}  クリア {p.ClearedCount}/{StageCatalog.All.Count}");

        c.Window(4, 150, 376, 64, Navy, Ui.PhaseColor(st.Phase));
        c.Label(PhaseText.Name(st.Phase), 14, 157, Black, Ui.PhaseColor(st.Phase));
        c.Text($"STAGE {st.No}  {st.Title}", 66, 156, Yellow);
        c.Text(PixelCanvas.Ellipsis(st.Goal, 350, FontSize.Normal), 14, 174, White);
        if (!p.IsUnlocked(st.No))
            c.Text("前のステージをクリアすると進めます", 14, 194, Slate, FontSize.Small);
        else
        {
            c.Text(r.Cleared ? $"最高点 {r.BestScore}" : "Enter で出発", 14, 194, r.Cleared ? Green : Silver, FontSize.Small);
            if (r.Cleared) Ui.Stars(c, 90, 194, GameProgress.Stars(r.BestCorrect, st.Quiz.Count));
            c.Text($"{st.Beats.Count} コマ ＋ クイズ {st.Quiz.Count} 問", 200, 194, Silver, FontSize.Small);
        }
        c.Text("G:用語ずかん  Esc:タイトル", 92, 2, Slate, FontSize.Small);
    }

    private void Move(int delta)
    {
        var next = Math.Clamp(_selected + delta, 0, Nodes.Length - 1);
        if (next == _selected) return;
        _from = _selected;
        _selected = next;
        _walk = 0;
        Game.Sfx.Play(Sound.Select);
    }

    private void Enter()
    {
        if (!Game.Progress.IsUnlocked(Selected))
        {
            Game.Sfx.Play(Sound.Wrong);
            return;
        }
        Game.Sfx.Play(Sound.Confirm);
        Game.Go(new StageScene(Game, StageCatalog.Get(Selected)));
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Right:
            case Keys.Down:
                Move(1);
                break;
            case Keys.Left:
            case Keys.Up:
                Move(-1);
                break;
            case Keys.Enter:
            case Keys.Space:
            case Keys.Z:
                Enter();
                break;
            case Keys.G:
                Game.Go(new GlossaryScene(Game, () => new MapScene(Game, Selected)));
                break;
            case Keys.Escape:
                Game.Go(new TitleScene(Game));
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        for (var i = 0; i < Nodes.Length; i++)
        {
            var (nx, ny) = Nodes[i];
            if (Math.Abs(nx - x) <= 10 && Math.Abs(ny - y) <= 10)
            {
                if (i == _selected) Enter();
                else
                {
                    _from = _selected;
                    _selected = i;
                    _walk = 0;
                    Game.Sfx.Play(Sound.Select);
                }
                return;
            }
        }
        if (y >= 150) Enter();
    }
}
